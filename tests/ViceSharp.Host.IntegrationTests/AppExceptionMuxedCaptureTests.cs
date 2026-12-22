using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using static ViceSharp.AppExceptionTesting.AppExceptionAssertions;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation with native FFmpeg transport.</summary>
[Trait("Category", "Integration")]
[Trait("Capability", "Ffmpeg")]
public sealed class AppExceptionMuxedCaptureTests
{
    /// <summary>2026-12-18: TEST-APP-EXCEPTION-002/secondary-failure verifies native encoder exit and release of a late accepted client.</summary>
    [Fact]
    public void Video_start_rollback_releases_encoder_listener_and_late_audio_client()
    {
        var ffmpeg = FfmpegLocator.Locate();
        if (ffmpeg is null)
        {
            Assert.Skip("An installed FFmpeg is required for native muxed capture.");
            return;
        }

        var target = Path.Combine(Path.GetTempPath(), $"vice-muxed-start-{Guid.NewGuid():N}.mp4");
        using var recorder = new FfmpegVideoRecorder(ffmpeg, FfmpegVideoFormats.Mp4, 64, 64, 50, target,
            includeAudio: true, sampleRate: 44100, channels: 1);
        var primary = new IOException("audio accept could not start");
        var secondary = new InvalidOperationException("audio cancellation callback failed");
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        SafeSocketHandle? listenerHandle = null;
        var accept = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var audioPeer = new TcpClient();
        TcpClient? accepted = null;
        Process? encoder = null;
        var encoderWasRunning = false;
        try
        {
            var escaped = Assert.Throws<IOException>(() => recorder.StartForRegistration((listener, token) =>
            {
                listenerHandle = listener.Server.SafeHandle;
                accepted = AcceptFixtureAudioPeer(listener, audioPeer);
                token.Register(() => throw secondary);
                return accept.Task;
            }, reporter, beforePublish: process =>
            {
                encoder = Process.GetProcessById(process.Id);
                encoderWasRunning = !encoder.HasExited;
                throw primary;
            }));

            var pending = !accept.Task.IsCompleted;
            var lateClient = Assert.IsType<TcpClient>(accepted);
            var lateClientHandle = lateClient.Client.SafeHandle;
            accept.SetResult(lateClient);
            var lateClientClosed = SpinWait.SpinUntil(() => lateClientHandle.IsClosed, TimeSpan.FromSeconds(5));
            var observation = new VideoStartupRollbackObservation(escaped, encoderWasRunning,
                encoder is { HasExited: true }, listenerHandle is { IsClosed: true }, pending, lateClientClosed);
            AssertVideoStartupRollback(observation, primary, secondary, logger.Calls);
        }
        finally
        {
            accept.TrySetCanceled(TestContext.Current.CancellationToken);
            accepted?.Dispose();
            DisposeFixtureEncoder(encoder);
            if (File.Exists(target))
                File.Delete(target);
        }
    }

    /// <summary>2026-12-18: identifies the accepted native socket independently for TEST-APP-EXCEPTION-002/secondary-failure.</summary>
    private static TcpClient AcceptFixtureAudioPeer(TcpListener listener, TcpClient peer)
    {
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        peer.ConnectAsync(endpoint.Address, endpoint.Port, deadline.Token).AsTask().GetAwaiter().GetResult();
        var accepted = listener.AcceptTcpClientAsync(deadline.Token).AsTask().GetAwaiter().GetResult();
        // FFmpeg can connect first. Either peer produces a real connection on this listener.
        if (Equals(endpoint, accepted.Client.LocalEndPoint))
            return accepted;
        accepted.Dispose();
        throw new InvalidOperationException("The accepted audio socket belongs to another listener.");
    }

    /// <summary>Releases the fixture's process handle and protects against an orphan on test failure.</summary>
    private static void DisposeFixtureEncoder(Process? process)
    {
        if (process is { HasExited: false })
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);
        }
        process?.Dispose();
    }

    /// <summary>
    /// 2026-11-29: TEST-APP-EXCEPTION-002/fault-isolation verifies that a
    /// separate cancellation callback fault cannot prevent native process and listener release.
    /// </summary>
    [Theory]
    [InlineData("semaphore", false, false)]
    [InlineData("vice", false, false)]
    [InlineData("semaphore", true, false)]
    [InlineData("vice", true, false)]
    [InlineData("semaphore", false, true)]
    [InlineData("vice", false, true)]
    [InlineData("semaphore", true, true)]
    [InlineData("vice", true, true)]
    public async Task Audio_accept_failure_releases_active_muxed_capture(
        string strategy, bool unrelatedCancellation, bool failCancelCallback)
    {
        var ffmpeg = FfmpegLocator.Locate();
        if (ffmpeg is null)
        {
            Assert.Skip("An installed FFmpeg is required for native muxed capture.");
            return;
        }

        var (owner, sibling, tap) = CreateSessions();
        var target = Path.Combine(Path.GetTempPath(), $"vice-muxed-fault-{Guid.NewGuid():N}.mp4");
        var request = new StartCaptureRequest(owner.SessionId, CaptureKind.Video, target, "mp4");
        const string captureId = "video";
        var accept = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reported = new TaskCompletionSource<MuxedAudioFailureObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fault = unrelatedCancellation
            ? (Exception)new OperationCanceledException("unrelated accept cancellation", new CancellationToken(true))
            : new IOException("controlled native audio accept failure");
        var cleanupFault = failCancelCallback ? new InvalidOperationException("controlled audio cancellation callback failure") : null;
        var transport = new CaptureTransport(accept, cleanupFault);
        var logger = CreateLogger(owner, tap, captureId, fault, transport, reported);
        var reporter = new AppExceptionBoundary(logger);
        var registry = new EmulatorRuntimeRegistry(reporter);
        registry.Add(owner);
        registry.Add(sibling);
        using var gate = EmulationGateStrategies.CreateGate(strategy);
        using var recorder = new FfmpegVideoRecorder(ffmpeg, FfmpegVideoFormats.Mp4, 64, 64, 50, target,
            includeAudio: true, sampleRate: 44100, channels: 1);
        try
        {
            StartAndRecordFrame(transport, recorder, owner, tap, request, captureId, reporter);

            var siblingStart = sibling.Machine.Clock.TotalCycles;
            accept.SetException(fault);
            gate.Tick(registry, (session, cycles) =>
            {
                session.Machine.Clock.Step(cycles);
                return cycles;
            });
            var observation = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            AssertMuxedAudioFailure(observation with
            {
                HealthySiblingAdvanced = sibling.Machine.Clock.TotalCycles > siblingStart,
            }, fault, logger.Calls, cleanupFault);
            var service = new CaptureServiceHost(registry);
            var stopped = await service.StopCaptureAsync(new StopCaptureRequest(owner.SessionId, captureId),
                TestContext.Current.CancellationToken);
            Assert.False(stopped.Capture?.IsActive);
            Assert.Equal(cleanupFault is null ? 1 : 2, logger.Calls.Count);
        }
        finally
        {
            accept.TrySetCanceled(TestContext.Current.CancellationToken);
            owner.EndVideoCapture();
            transport.ReleaseAndDelete(target);
        }
    }

    private static (EmulatorRuntimeSession Owner, EmulatorRuntimeSession Sibling, CaptureAudioTap Tap) CreateSessions()
    {
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var tap = new CaptureAudioTap();
        var owner = new EmulatorRuntimeSession("capture", architecture, builder.Build(architecture))
        {
            AudioCaptureTap = tap,
        };
        var sibling = new EmulatorRuntimeSession("sibling", architecture, builder.Build(architecture))
        {
            RunState = EmulatorRunState.Running,
            LimiterEnabled = false,
        };
        return (owner, sibling, tap);
    }

    private static RecordingLogger CreateLogger(
        EmulatorRuntimeSession owner, CaptureAudioTap tap, string captureId, Exception fault,
        CaptureTransport transport, TaskCompletionSource<MuxedAudioFailureObservation> reported)
    {
        return new RecordingLogger(onLog: call =>
        {
            if (!ReferenceEquals(call.Exception, fault))
                return;

            lock (owner.SyncRoot)
            {
                var registeredActive = owner.CaptureSessions[captureId].IsActive;
                var videoActive = owner.IsVideoCaptureActive;
                var tapAttached = tap.IsRecording;
                reported.TrySetResult(new MuxedAudioFailureObservation(
                    registeredActive, videoActive, tapAttached,
                    RecorderReleased: transport.IsReleased,
                    HealthySiblingAdvanced: false,
                    StoppedBeforeReport: !registeredActive && !videoActive && !tapAttached));
            }
        });
    }

    private static void StartAndRecordFrame(
        CaptureTransport transport, FfmpegVideoRecorder recorder, EmulatorRuntimeSession owner,
        CaptureAudioTap tap, StartCaptureRequest request, string captureId, AppExceptionBoundary reporter)
    {
        var process = transport.Start(recorder);

        var start = CaptureServiceHost.RegisterFfmpegVideo(owner, request, captureId, recorder, includeAudio: true, reporter);
        Assert.True(start.Capture?.IsActive);
        Assert.True(owner.IsVideoCaptureActive);
        Assert.True(tap.IsRecording);
        Assert.False(process.HasExited);
        Assert.True(transport.ListenerHandle is { IsClosed: false });
        owner.RecordVideoFrameIfActive(new byte[64 * 64 * 4], 64, 64);
        Assert.Equal(1, owner.VideoCaptureFrameCount);
    }

    private sealed class CaptureTransport(
        TaskCompletionSource<TcpClient> accept, InvalidOperationException? cleanupFault)
    {
        private Process? _process;
        private TcpListener? _listener;
        private CancellationTokenRegistration _cancellationRegistration;

        public SafeSocketHandle? ListenerHandle { get; private set; }

        public bool IsReleased => _process is { HasExited: true } && ListenerHandle is { IsClosed: true };

        public Process Start(FfmpegVideoRecorder recorder)
        {
            recorder.StartForRegistration((audioListener, token) =>
            {
                _listener = audioListener;
                ListenerHandle = audioListener.Server.SafeHandle;
                if (cleanupFault is not null)
                    _cancellationRegistration = token.Register(() => throw cleanupFault);
                return accept.Task;
            });
            var ownedProcess = Assert.IsType<Process>(typeof(FfmpegVideoRecorder)
                .GetField("_ffmpeg", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(recorder));
            _process = Process.GetProcessById(ownedProcess.Id);
            return _process;
        }

        public void ReleaseAndDelete(string target)
        {
            _cancellationRegistration.Dispose();
            _listener?.Stop();
            DisposeFixtureEncoder(_process);
            if (File.Exists(target))
                File.Delete(target);
        }
    }
}
