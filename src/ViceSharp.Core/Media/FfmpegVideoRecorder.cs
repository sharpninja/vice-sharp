namespace ViceSharp.Core.Media;

using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ViceSharp.Abstractions;

/// <summary>
/// FR-MED-004 (x64sc ffmpeg video parity): record the emulator's video AND audio
/// into a single muxed container (mp4/mkv/avi) by streaming raw frames + PCM to
/// an external <c>ffmpeg</c> process, mirroring VICE's ffmpegexedrv. The recorder
/// opens two loopback TCP servers (video + optional audio), launches ffmpeg as a
/// client of both, then forwards each committed BGRA frame
/// (<see cref="IVideoCaptureSink.CaptureFrame"/>) and each int16 PCM batch
/// (<see cref="IAudioRecorder.WriteSamples"/>, fed by <see cref="CaptureAudioTap"/>)
/// down the respective socket. <see cref="Stop"/> closes both sockets so ffmpeg
/// finalises the file (-shortest) and the process is awaited.
///
/// Both feeds arrive on the single emulation worker thread; <see cref="Stop"/>
/// runs on an RPC thread, so socket access is guarded by <c>_sync</c> and writes
/// after stop are dropped.
/// </summary>
public sealed class FfmpegVideoRecorder : IVideoCaptureSink, IAudioRecorder
{
    private readonly string _ffmpegPath;
    private readonly FfmpegVideoFormat _format;
    private readonly int _width;
    private readonly int _height;
    private readonly double _frameRate;
    private readonly bool _includeAudio;
    private readonly FfmpegMicrophoneInput? _microphoneInput;
    private readonly int _sampleRate;
    private readonly int _channels;
    private readonly string _outputPath;
    private readonly int _expectedFrameBytes;
    private readonly System.Threading.Lock _sync = new();
    // 2026-11-29: TR-APP-EXCEPTION-002/secondary-faults shares the release outcome with the accept supervisor.
    private readonly TaskCompletionSource<CaptureReleaseResult> _stopCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private TcpListener? _videoListener;
    private TcpListener? _audioListener;
    private TcpClient? _videoClient;
    private TcpClient? _audioClient;
    private NetworkStream? _videoStream;
    private NetworkStream? _audioStream;
    private Task<TcpClient>? _audioAccept;
    private CancellationTokenSource? _audioAcceptOwner;
    private CancellationToken _audioAcceptToken;
    private Process? _ffmpeg;
    // Background writers move the actual socket writes OFF the emulation worker
    // thread (the worker only copies + enqueues). Created once each stream connects.
    private BackgroundByteWriter? _videoWriter;
    private BackgroundByteWriter? _audioWriter;
    private readonly StringBuilder _stderr = new();
    private byte[] _audioScratch = [];
    // Audio captured before ffmpeg connects the audio socket is buffered here
    // (bounded) and flushed when the writer comes up, so the start of the audio
    // track is never lost.
    private byte[] _pendingAudio = [];
    private int _pendingAudioLen;
    private int _frameCount;
    private readonly CapturedFrame _capturedFrame = new();
    private bool _started;
    private bool _stopped;
    private bool _faulted;
    private volatile bool _closingRecordingStreams;

    // Bounded queue depth. Video recording must not block the emulation worker: if
    // ffmpeg stops draining the video socket, the queue drops overflow and reports
    // the count so the emulator stays responsive. Emulator audio is different: a
    // dropped PCM batch changes the soundtrack and shortens the audio stream, so it
    // uses a much larger lossless queue and applies back-pressure only if ffmpeg is
    // truly no longer draining.
    private const int VideoQueueCapacity = 32;
    private const int AudioQueueCapacity = 8192;

    /// <summary>FR-CFG-003: palette id stamped onto each accepted frame.</summary>
    public string PaletteId { get; set; } = "vice";

    /// <summary>Metadata for the most recent accepted frame, including <see cref="PaletteId"/>.</summary>
    public CapturedFrame LastCapturedFrame => _capturedFrame;

    /// <summary>Recording video payloads drop under back-pressure instead of freezing emulation.</summary>
    public const bool VideoWriterDropsWhenFull = true;

    /// <summary>Recording audio payloads are lossless; dropping PCM corrupts the captured track.</summary>
    public const bool AudioWriterDropsWhenFull = false;

    /// <summary>How long to wait for ffmpeg to connect back to each socket.</summary>
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);

    /// <summary>How long to wait for ffmpeg to flush + exit after the sockets close.</summary>
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(30);

    public FfmpegVideoRecorder(
        string ffmpegPath,
        FfmpegVideoFormat format,
        int width,
        int height,
        double frameRate,
        string outputPath,
        bool includeAudio,
        int sampleRate = 44100,
        int channels = 1,
        FfmpegMicrophoneInput? microphoneInput = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ffmpegPath);
        ArgumentNullException.ThrowIfNull(format);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (frameRate <= 0) throw new ArgumentOutOfRangeException(nameof(frameRate));

        _ffmpegPath = ffmpegPath;
        _format = format;
        _width = width;
        _height = height;
        _frameRate = frameRate;
        _outputPath = outputPath;
        _includeAudio = includeAudio;
        _microphoneInput = microphoneInput;
        _sampleRate = sampleRate;
        _channels = channels;
        _expectedFrameBytes = checked(width * height * 4);
    }

    /// <inheritdoc/>
    public int SampleRate => _sampleRate;

    /// <inheritdoc/>
    public int Channels => _channels;

    /// <inheritdoc/>
    public int FrameCount
    {
        get { lock (_sync) { return _frameCount; } }
    }

    /// <summary>Frames dropped by the background video writer under back-pressure (compresses
    /// the clip timeline, since each survivor is tagged at the nominal frame rate).</summary>
    public long DroppedFrameCount => _videoWriter?.DroppedCount ?? 0;

    /// <summary>The container format being written.</summary>
    public FfmpegVideoFormat Format => _format;

    /// <summary>Captured ffmpeg stderr, populated after a fault or stop (diagnostics).</summary>
    public string StandardError
    {
        get
        {
            string err;
            lock (_stderr) { err = _stderr.ToString(); }
            if (_videoWriter?.FaultException is { } vf) err += $"\n[video-writer fault] {vf}";
            if (_audioWriter?.FaultException is { } af) err += $"\n[audio-writer fault] {af}";
            // A non-zero drop count means ffmpeg could not drain the socket fast enough
            // and frames/samples were dropped to keep the emulator live (never frozen).
            if (_videoWriter is { DroppedCount: > 0 } vw) err += $"\n[video-writer dropped] {vw.DroppedCount} frame(s) under back-pressure";
            if (_audioWriter is { DroppedCount: > 0 } aw) err += $"\n[audio-writer dropped] {aw.DroppedCount} batch(es) under back-pressure";
            return err;
        }
    }

    /// <summary>
    /// Launch ffmpeg, wait for the video connection, and supervise the asynchronous audio connection. Throws
    /// <see cref="InvalidOperationException"/> (with captured stderr) when ffmpeg
    /// cannot be started or does not connect within the timeout.
    /// </summary>
    /// <remarks>2026-12-12: FR-MED-004: factor startup while retaining partial-resource cleanup and lock boundaries.</remarks>
    public void Start()
    {
        StartForRegistration();
        SuperviseAudioAccept(AppExceptionBoundary.Process);
    }

    /// <summary>
    /// Starts the recorder before the host registers its capture owner.
    /// 2026-12-18: TR-APP-EXCEPTION-002/secondary-faults retains the startup fault
    /// while independently releasing each partially acquired resource.
    /// TEST-APP-EXCEPTION-002/secondary-failure can observe the acquired encoder immediately before ownership transfer.
    /// </summary>
    internal void StartForRegistration(Func<TcpListener, CancellationToken, Task<TcpClient>>? acceptAudio = null,
        AppExceptionBoundary? reporter = null, Action<Process>? beforePublish = null)
    {
        reporter ??= AppExceptionBoundary.Process;
        ClaimStart();

        TcpListener? videoListener = null;
        TcpListener? audioListener = null;
        Process? ffmpeg = null;
        TcpClient? videoClient = null;
        NetworkStream? videoStream = null;
        Task<TcpClient>? audioAccept = null;
        CancellationTokenSource? audioAcceptOwner = null;

        try
        {
            var ports = PrepareListeners(ref videoListener, ref audioListener);
            ffmpeg = StartFfmpeg(CreateStartInfo(ports.VideoPort, ports.AudioPort));

            // Drain stdout/stderr so a chatty ffmpeg never blocks on a full pipe.
            DrainAsync(ffmpeg.StandardError, capture: true);
            DrainAsync(ffmpeg.StandardOutput, capture: false);

            // The video connection is mandatory and quick (ffmpeg opens input 0
            // during init); block briefly for it so frame writes have a stream.
            videoClient = ConnectVideo(
                token => videoListener.AcceptTcpClientAsync(token).AsTask(),
                ConnectTimeout,
                () => $"ffmpeg did not connect the video stream within {ConnectTimeout.TotalSeconds:F0}s. " +
                    $"ffmpeg stderr: {StandardError}",
                reporter);
            videoStream = videoClient.GetStream();
            videoListener.Stop(); // only one client connects; stop listening now

            // Audio connects asynchronously: ffmpeg may only open the audio input
            // after it has begun reading video, so blocking here could deadlock
            // Start(). WriteSamples promotes the accepted client to a live stream
            // once it connects; any samples before then are dropped (a few ms).
            if (_includeAudio && audioListener is not null)
            {
                audioAcceptOwner = new CancellationTokenSource();
                audioAccept = acceptAudio is null
                    ? audioListener.AcceptTcpClientAsync(audioAcceptOwner.Token).AsTask()
                    : acceptAudio(audioListener, audioAcceptOwner.Token);
            }

            beforePublish?.Invoke(ffmpeg);
            PublishStartResources(videoListener, audioListener, ffmpeg, videoClient, videoStream, audioAccept, audioAcceptOwner);
        }
        catch
        {
            // Any failure after we claimed _started must release every resource we
            // acquired (ffmpeg process + listeners + clients) so nothing leaks;
            // callers are not required to dispose a recorder whose Start threw.
            var rollback = DisposeStartResources(videoStream, videoClient, videoListener, audioListener, audioAccept, audioAcceptOwner, ffmpeg);
            lock (_sync) { _stopped = true; }
            _stopCompleted.TrySetResult(rollback);
            foreach (var failure in rollback.Faults)
                reporter.ReportSecondary("capture-video-start", "rollback-failed", failure);
            throw;
        }
    }

    /// <summary>FR-MED-004. Claim startup before launching the process outside the recorder lock.</summary>
    private void ClaimStart()
    {
        lock (_sync)
        {
            if (_started) throw new InvalidOperationException("Recorder already started.");
            _started = true;
        }
    }

    /// <summary>2026-12-12: FR-MED-004: acquire listeners through caller locals so partial failures retain cleanup ownership.</summary>
    private (int VideoPort, int AudioPort) PrepareListeners(
        [System.Diagnostics.CodeAnalysis.NotNull] ref TcpListener? videoListener, ref TcpListener? audioListener)
    {
        var dir = Path.GetDirectoryName(_outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        videoListener = new TcpListener(IPAddress.Loopback, 0);
        videoListener.Start();
        var videoPort = ((IPEndPoint)videoListener.LocalEndpoint).Port;

        var audioPort = 0;
        if (_includeAudio)
        {
            audioListener = new TcpListener(IPAddress.Loopback, 0);
            audioListener.Start();
            audioPort = ((IPEndPoint)audioListener.LocalEndpoint).Port;
        }

        return (videoPort, audioPort);
    }

    /// <summary>2026-12-12: FR-MED-004: retain FFmpeg process options and argument evaluation order.</summary>
    private ProcessStartInfo CreateStartInfo(int videoPort, int audioPort)
    {
        var argv = FfmpegArgumentBuilder.Build(
            _format, _width, _height, _frameRate,
            videoPort, _includeAudio, audioPort,
            _sampleRate, _channels, _outputPath,
            microphoneInput: _microphoneInput);

        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        foreach (var arg in argv)
            psi.ArgumentList.Add(arg);
        return psi;
    }

    /// <summary>2026-12-12: FR-MED-004: preserve process startup exceptions and their wrapping boundary.</summary>
    private Process StartFfmpeg(ProcessStartInfo psi)
    {
        try
        {
            return Process.Start(psi)
                ?? throw new InvalidOperationException($"Failed to start ffmpeg at '{_ffmpegPath}'.");
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException($"Failed to start ffmpeg at '{_ffmpegPath}': {ex.Message}", ex);
        }
    }

    /// <summary>2026-12-12: FR-MED-004: publish connected resources and create the writer under the original lock.</summary>
    private void PublishStartResources(
        TcpListener videoListener, TcpListener? audioListener, Process ffmpeg,
        TcpClient videoClient, NetworkStream videoStream, Task<TcpClient>? audioAccept,
        CancellationTokenSource? audioAcceptOwner)
    {
        // Publish the connected resources under a short critical section, and
        // start the background video writer (the worker enqueues; this thread
        // performs the socket writes).
        lock (_sync)
        {
            _videoListener = videoListener;
            _audioListener = audioListener;
            _ffmpeg = ffmpeg;
            _videoClient = videoClient;
            _videoStream = videoStream;
            _audioAccept = audioAccept;
            _audioAcceptOwner = audioAcceptOwner;
            _audioAcceptToken = audioAcceptOwner?.Token ?? default;
            _videoWriter = new BackgroundByteWriter(
                (b, n) => WriteRecordingStream(videoStream, b, n), VideoQueueCapacity, "vice-ffmpeg-video",
                dropWhenFull: VideoWriterDropsWhenFull);
        }
    }

    /// <summary>TR-APP-EXCEPTION-002/secondary-faults orders startup rollback without short-circuiting.</summary>
    private static CaptureReleaseResult DisposeStartResources(
        NetworkStream? videoStream, TcpClient? videoClient,
        TcpListener? videoListener, TcpListener? audioListener,
        Task<TcpClient>? audioAccept, CancellationTokenSource? audioAcceptOwner, Process? ffmpeg)
    {
        var faults = new List<Exception>();
        var released = TryReleaseStep(() => videoStream?.Dispose(), faults);
        released &= TryReleaseStep(() => videoClient?.Dispose(), faults);
        released &= TryReleaseStep(() => videoListener?.Stop(), faults);
        TryReleaseStep(() => audioAcceptOwner?.Cancel(), faults);
        released &= TryReleaseStep(() => audioListener?.Stop(), faults);
        released &= TryReleaseStep(() => audioAcceptOwner?.Dispose(), faults);
        released &= TryReleaseStep(() => ObserveAudioAccept(audioAccept), faults);
        released &= ReleaseEncoder(ffmpeg, failedAudioAccept: true, faults);
        return new CaptureReleaseResult(released, faults);
    }

    // Observe a pending audio-accept task so a never-connected audio input does not
    // surface as an unobserved task exception when its listener is stopped.
    private static void ObserveAudioAccept(Task<TcpClient>? pendingAudioAccept)
    {
        if (pendingAudioAccept is null) return;

        _ = pendingAudioAccept.ContinueWith(
            t => { _ = t.Exception; t.Result.Close(); },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
        _ = pendingAudioAccept.ContinueWith(
            t => { _ = t.Exception; },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    /// <summary>
    /// Supervises audio accept once the capture has an owner that can detach it.
    /// </summary>
    internal void SuperviseAudioAccept(AppExceptionBoundary reporter, Action? detachOwner = null)
    {
        if (_audioAccept is { } pendingAudioAccept)
            _ = StopOnUnexpectedAudioAcceptFailureAsync(pendingAudioAccept, reporter, detachOwner);
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-002 isolates an active muxed capture before reporting its accept failure.
    /// </summary>
    private async Task StopOnUnexpectedAudioAcceptFailureAsync(
        Task<TcpClient> pendingAudioAccept, AppExceptionBoundary reporter, Action? detachOwner)
    {
        try
        {
            await pendingAudioAccept.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }
        catch (OperationCanceledException fault) when (
            _audioAcceptToken.IsCancellationRequested && fault.CancellationToken == _audioAcceptToken)
        {
            // Stopping the listener can cancel an in-flight accept on either platform.
        }
        catch (Exception fault)
        {
            lock (_sync) { _faulted = true; }
            var detached = true;
            try
            {
                detachOwner?.Invoke();
            }
            catch (Exception cleanupFault)
            {
                detached = false;
                reporter.ReportSecondary("capture-audio-accept", "detach-failed", cleanupFault);
            }

            TryReleaseRecording(failedAudioAccept: true);
            var release = await _stopCompleted.Task.ConfigureAwait(false);
            foreach (var cleanupFault in release.Faults)
                reporter.ReportSecondary("capture-audio-accept", "cleanup-failed", cleanupFault);

            if (release.Released && detached)
                reporter.ReportStopped("capture-audio-accept", fault);
            else
                reporter.ReportStopUnconfirmed("capture-audio-accept", fault);
        }
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-002/secondary-faults retains ownership of the
    /// accept task and its cancellation source when startup reaches its deadline.
    /// </summary>
    internal static TcpClient ConnectVideo(Func<CancellationToken, Task<TcpClient>> accept,
        TimeSpan timeout, Func<string> timeoutMessage, AppExceptionBoundary reporter)
    {
        var owner = new CancellationTokenSource();
        var retiring = false;
        try
        {
            var pending = accept(owner.Token);
            if (Task.WaitAny([pending], timeout) >= 0)
                return pending.GetAwaiter().GetResult();

            retiring = true;
            _ = RetireVideoAcceptAsync(pending, owner, reporter);
            throw new InvalidOperationException(timeoutMessage());
        }
        finally
        {
            if (!retiring)
                owner.Dispose();
        }
    }

    /// <summary>2026-11-28: observes the abandoned accept and releases any late client off the startup path.</summary>
    internal static async Task RetireVideoAcceptAsync(Task<TcpClient> pending, CancellationTokenSource owner,
        AppExceptionBoundary reporter)
    {
        using (owner)
        {
            var token = owner.Token;
            var cancellation = owner.CancelAsync();
            try
            {
                using var client = await pending.ConfigureAwait(false);
            }
            catch (OperationCanceledException fault) when (token.IsCancellationRequested && fault.CancellationToken == token)
            {
                // The socket accepted cancellation from this startup attempt.
            }
            catch (Exception fault)
            {
                reporter.ReportSecondary("capture-video-accept", "late-connect-failed", fault);
            }

            try
            {
                await cancellation.ConfigureAwait(false);
            }
            catch (Exception fault)
            {
                IReadOnlyList<Exception> failures = fault is AggregateException aggregate ? aggregate.InnerExceptions : [fault];
                foreach (var failure in failures)
                    reporter.ReportSecondary("capture-video-accept", "connect-cancel-failed", failure);
            }
        }
    }

    // Promote the async audio accept to a live stream once ffmpeg has connected,
    // and start its background writer. Must be called under _sync.
    private void EnsureAudioStreamLocked()
    {
        if (_audioStream is not null || _audioAccept is null)
            return;
        if (_audioAccept.IsCompletedSuccessfully)
        {
            _audioClient = _audioAccept.Result;
            _audioStream = _audioClient.GetStream();
            _audioListener?.Stop(); // only one client connects; stop listening now
            var connectedAudioStream = _audioStream;
            _audioWriter = new BackgroundByteWriter(
                (b, n) => WriteRecordingStream(connectedAudioStream, b, n), AudioQueueCapacity, "vice-ffmpeg-audio",
                dropWhenFull: AudioWriterDropsWhenFull);

            // Flush audio captured before the connection completed.
            if (_pendingAudioLen > 0)
            {
                _audioWriter.Enqueue(new ReadOnlySpan<byte>(_pendingAudio, 0, _pendingAudioLen));
                _pendingAudioLen = 0;
            }
        }
    }

    // Buffer pre-connection audio bytes (bounded to ~0.5s) so the start of the
    // track survives the brief window before ffmpeg connects the audio socket.
    // Must be called under _sync.
    private void BufferPendingAudioLocked(ReadOnlySpan<byte> bytes)
    {
        const int MaxPendingBytes = 44100 * 2; // ~0.5s of mono s16
        if (_pendingAudioLen + bytes.Length > MaxPendingBytes)
            return; // audio never connected; stop growing the buffer

        var needed = _pendingAudioLen + bytes.Length;
        if (_pendingAudio.Length < needed)
            Array.Resize(ref _pendingAudio, Math.Max(needed, 8192));

        bytes.CopyTo(_pendingAudio.AsSpan(_pendingAudioLen));
        _pendingAudioLen += bytes.Length;
    }

    private void DrainAsync(StreamReader reader, bool capture)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                string? line;
                while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) is not null)
                {
                    if (capture)
                        lock (_stderr) { _stderr.AppendLine(line); }
                }
            }
            catch
            {
                // Process exited / pipe closed - nothing to drain.
            }
        });
    }

    /// <inheritdoc/>
    public void CaptureFrame(ReadOnlySpan<byte> bgra, int width, int height)
    {
        BackgroundByteWriter writer;
        lock (_sync)
        {
            if (_stopped || _faulted || _videoWriter is null) return;
            if (_videoWriter.Faulted) { _faulted = true; return; }

            // A frame whose size does not match the configured geometry is dropped
            // (and faults the recorder) rather than thrown on the emulation worker's
            // hot path.
            if (bgra.Length != _expectedFrameBytes)
            {
                _faulted = true;
                return;
            }

            writer = _videoWriter;
            _frameCount++;
            _capturedFrame.Width = width;
            _capturedFrame.Height = height;
            _capturedFrame.PaletteId = string.IsNullOrWhiteSpace(PaletteId) ? "vice" : PaletteId;
        }

        // Copy + enqueue happen OUTSIDE _sync: the (rare) lossless back-pressure block
        // when the writer is saturated never holds the operational lock.
        writer.Enqueue(bgra);
    }

    /// <inheritdoc/>
    public void WriteSamples(ReadOnlySpan<short> samples)
    {
        if (samples.IsEmpty) return;

        BackgroundByteWriter writer;
        ReadOnlySpan<byte> bytes;
        lock (_sync)
        {
            if (_stopped || _faulted) return;
            EnsureAudioStreamLocked();
            bytes = ToLittleEndianBytes(samples); // fills the reused scratch (worker thread only)

            if (_audioWriter is null)
            {
                // ffmpeg has not connected audio yet: buffer so the track start is
                // not lost (flushed by EnsureAudioStreamLocked on connect).
                BufferPendingAudioLocked(bytes);
                return;
            }
            if (_audioWriter.Faulted) { _faulted = true; return; }
            writer = _audioWriter;
        }

        writer.Enqueue(bytes);
    }

    private ReadOnlySpan<byte> ToLittleEndianBytes(ReadOnlySpan<short> samples)
    {
        var byteLen = samples.Length * sizeof(short);
        if (_audioScratch.Length < byteLen)
            _audioScratch = new byte[byteLen];

        if (BitConverter.IsLittleEndian)
        {
            MemoryMarshal.AsBytes(samples).CopyTo(_audioScratch);
        }
        else
        {
            for (var i = 0; i < samples.Length; i++)
            {
                _audioScratch[i * 2] = (byte)(samples[i] & 0xFF);
                _audioScratch[i * 2 + 1] = (byte)((samples[i] >> 8) & 0xFF);
            }
        }

        return new ReadOnlySpan<byte>(_audioScratch, 0, byteLen);
    }

    /// <summary>
    /// Close both sockets (signalling end-of-stream to ffmpeg) and wait for ffmpeg
    /// to finalise the container. Idempotent.
    /// 2026-11-29: TR-APP-EXCEPTION-002/secondary-faults. Finish all release
    /// attempts before returning any cleanup failures to the stop caller.
    /// </summary>
    /// <remarks>2026-12-12: FR-MED-004: factor the locked resource snapshot and process wait, retaining shutdown order.</remarks>
    public void Stop()
    {
        var release = TryReleaseRecording(failedAudioAccept: false);
        if (release?.Faults is [var fault])
            ExceptionDispatchInfo.Throw(fault);
        if (release?.Faults.Count > 1)
            throw new AggregateException(release.Faults);
    }

    /// <summary>2026-11-29: Run release once and retain its actual result for the accept supervisor.</summary>
    private CaptureReleaseResult? TryReleaseRecording(bool failedAudioAccept)
    {
        // Latch stopped; if audio was expected but ffmpeg has not connected the
        // audio socket yet (a very short recording can Stop within ffmpeg's startup
        // window), capture the pending accept so we can wait for it below.
        Task<TcpClient>? acceptToAwait;
        lock (_sync)
        {
            if (_stopped) return null;
            _stopped = true;
            acceptToAwait = !failedAudioAccept && _includeAudio && _audioWriter is null ? _audioAccept : null;
        }

        var faults = new List<Exception>();
        var released = TryReleaseStep(() => PromoteLateAudio(acceptToAwait), faults);
        released &= ReleaseRecording(failedAudioAccept, faults);
        var result = new CaptureReleaseResult(released, faults);
        _stopCompleted.TrySetResult(result);
        return result;
    }

    /// <summary>2026-11-29: Offer a late accepted connection time to flush audio before normal stop.</summary>
    private void PromoteLateAudio(Task<TcpClient>? acceptToAwait)
    {
        // Wait briefly for a late audio connection, then promote it and flush the
        // buffered audio - otherwise -shortest would truncate the file to zero.
        if (acceptToAwait is not null)
        {
            try { acceptToAwait.Wait(ConnectTimeout); } catch { /* never connected */ }
            lock (_sync) { EnsureAudioStreamLocked(); }
        }
    }

    /// <summary>2026-11-29: Attempt socket, encoder, and queue release independently.</summary>
    private bool ReleaseRecording(bool failedAudioAccept, List<Exception> faults)
    {
        var (videoWriter, audioWriter, videoStream, audioStream, videoClient, audioClient,
            videoListener, audioListener, ffmpeg, pendingAudioAccept) = CaptureStopResources();

        // 1) Flush every queued frame/sample to the sockets (the background writers
        //    perform the actual writes), then close the sockets so ffmpeg sees EOF
        //    on both inputs and -shortest finalises the muxer. If a join times out
        //    (ffmpeg stopped reading), closing the stream deliberately unblocks the
        //    stuck writer - its pending Write throws and the writer thread exits -
        //    rather than racing it; NetworkStream tolerates a write/dispose overlap.
        if (!failedAudioAccept)
        {
            TryReleaseStep(() => videoWriter?.CompleteAndJoin(ShutdownTimeout), faults);
            TryReleaseStep(() => audioWriter?.CompleteAndJoin(ShutdownTimeout), faults);
        }

        _closingRecordingStreams = true;
        var released = TryReleaseStep(() => videoStream?.Dispose(), faults);
        released &= TryReleaseStep(() => audioStream?.Dispose(), faults);
        released &= TryReleaseStep(() => videoClient?.Close(), faults);
        released &= TryReleaseStep(() => audioClient?.Close(), faults);
        released &= TryReleaseStep(() => videoListener?.Stop(), faults);
        TryReleaseStep(() => _audioAcceptOwner?.Cancel(), faults);
        released &= TryReleaseStep(() => audioListener?.Stop(), faults);
        released &= TryReleaseStep(() => _audioAcceptOwner?.Dispose(), faults);
        released &= TryReleaseStep(() => ObserveAudioAccept(pendingAudioAccept), faults);
        released &= ReleaseEncoder(ffmpeg, failedAudioAccept, faults);
        released &= ReleaseWriter(videoWriter, faults);
        released &= ReleaseWriter(audioWriter, faults);
        return released;
    }

    /// <summary>2026-12-12: FR-MED-004: snapshot shutdown resources in the original field-read order under the operational lock.</summary>
    private (
        BackgroundByteWriter? VideoWriter, BackgroundByteWriter? AudioWriter,
        NetworkStream? VideoStream, NetworkStream? AudioStream,
        TcpClient? VideoClient, TcpClient? AudioClient,
        TcpListener? VideoListener, TcpListener? AudioListener,
        Process? Ffmpeg, Task<TcpClient>? PendingAudioAccept) CaptureStopResources()
    {
        lock (_sync)
        {
            // Only observe the accept task when audio NEVER connected; once it has,
            // the accepted client is _audioClient and is closed below (avoids a
            // double-close race between the observe continuation and EnsureAudioStream).
            return (_videoWriter, _audioWriter, _videoStream, _audioStream,
                _videoClient, _audioClient, _videoListener, _audioListener,
                _ffmpeg, _audioStream is null ? _audioAccept : null);
        }
    }

    /// <summary>2026-11-29: Distinguish an exited worker from a timed-out writer join.</summary>
    private static bool ReleaseWriter(BackgroundByteWriter? writer, List<Exception> faults)
    {
        if (writer is null)
            return true;

        var disposed = TryReleaseStep(writer.Dispose, faults);
        if (!writer.IsWorkerAlive)
            return disposed;

        faults.Add(new TimeoutException("FFmpeg writer exit could not be confirmed."));
        return false;
    }

    /// <summary>2026-11-29: Wait for encoder exit even if requesting termination fails.</summary>
    private static bool ReleaseEncoder(Process? ffmpeg, bool failedAudioAccept, List<Exception> faults)
    {
        if (ffmpeg is null)
            return true;

        var exited = false;
        var timeout = (int)ShutdownTimeout.TotalMilliseconds;
        if (!failedAudioAccept)
            TryReleaseStep(() => exited = ffmpeg.WaitForExit(timeout), faults);
        if (!exited)
        {
            TryReleaseStep(() =>
            {
                try { ffmpeg.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) when (ffmpeg.HasExited) { }
            }, faults);
            TryReleaseStep(() => exited = ffmpeg.WaitForExit(timeout), faults);
        }
        if (!exited)
            faults.Add(new TimeoutException("FFmpeg process exit could not be confirmed."));
        return TryReleaseStep(ffmpeg.Dispose, faults) && exited;
    }

    /// <summary>2026-11-29: Keep each original fault and allow the next release step to run.</summary>
    private static bool TryReleaseStep(Action release, List<Exception> faults)
    {
        try
        {
            release();
            return true;
        }
        catch (AggregateException fault)
        {
            faults.AddRange(fault.Flatten().InnerExceptions);
        }
        catch (Exception fault)
        {
            faults.Add(fault);
        }
        return false;
    }

    /// <summary>2026-11-29: Release status and ordered cleanup faults for the recorder owner.</summary>
    private sealed record CaptureReleaseResult(bool Released, IReadOnlyList<Exception> Faults);

    private void WriteRecordingStream(NetworkStream stream, byte[] buffer, int length)
    {
        if (_closingRecordingStreams)
            return;

        try
        {
            stream.Write(buffer, 0, length);
        }
        catch (ObjectDisposedException) when (_closingRecordingStreams)
        {
            // The recorder closed the socket to unblock this write.
        }
        catch (IOException fault) when (_closingRecordingStreams && fault.InnerException is SocketException
            { SocketErrorCode: SocketError.OperationAborted or SocketError.Interrupted or SocketError.Shutdown })
        {
            // Closing the socket can also interrupt a write already in the OS.
        }
    }

    /// <inheritdoc/>
    public void Dispose() => Stop();
}
