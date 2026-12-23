using System.IO;
using ViceSharp.Abstractions;
using ViceSharp.Core.Capture;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

public sealed class CaptureServiceHost : ICaptureService
{
    private readonly EmulatorRuntimeRegistry _registry;
    private readonly AudioRecorderFactory _createAudioRecorder;
    private readonly AppExceptionBoundary _exceptionReporter;

    /// <summary>Creates the capture service with the standard audio encoders.</summary>
    public CaptureServiceHost(EmulatorRuntimeRegistry registry)
        : this(registry, CreateAudioRecorder, AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-12-18: binds audio creation and diagnostics independently for TEST-APP-EXCEPTION-002/secondary-failure.</summary>
    internal CaptureServiceHost(EmulatorRuntimeRegistry registry, AudioRecorderFactory createAudioRecorder,
        AppExceptionBoundary exceptionReporter)
    {
        ArgumentNullException.ThrowIfNull(registry);
        _registry = registry;
        _createAudioRecorder = createAudioRecorder;
        _exceptionReporter = exceptionReporter;
    }

    /// <summary>Acquires the recorder and its backing stream before the service attempts ownership transfer.</summary>
    internal delegate IAudioRecorder? AudioRecorderFactory(StartCaptureRequest request, string format, out Stream? stream);

    // Formats this host can actually encode today. Screenshot (png/bmp) + WAV sound +
    // numbered-BMP video sequence are all wired end-to-end. Container/codec video
    // drivers (ffmpeg/zmbv) advertise additional entries here as they land.
    // The emulated SID drives a single mono channel at the host sample rate; the
    // sound recorders are configured to match it.
    private const int SidSampleRate = 44100;
    private const int SidChannels = 1;

    private static readonly IReadOnlyList<string> SupportedAudioFormats = ["wav", "flac", "mp3"];
    private static readonly IReadOnlyList<CaptureVideoFormatDto> SupportedVideoFormats =
    [
        // A directory of numbered 24-bit BMP frames (frame_NNNNNN.bmp). No external
        // tooling required; the lossless raw frames can be muxed by ffmpeg offline.
        new CaptureVideoFormatDto("bmpseq", "bmp-sequence", ["bmp"], [], RequiresFfmpeg: false),
    ];

    public ValueTask<GetCaptureCapabilitiesResponse> GetCaptureCapabilitiesAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out _))
            return ValueTask.FromResult(new GetCaptureCapabilitiesResponse(
                HostProtocolMapper.MissingSessionStatus(request.SessionId),
                [], [], []));

        return ValueTask.FromResult(new GetCaptureCapabilitiesResponse(
            RpcStatus.Ok(),
            FrameCapture.ScreenshotFormats,
            AudioFormats(),
            BuildVideoFormats()));
    }

    // flac and mp3 need ffmpeg. A missing VICESHARP_FFMPEG override is
    // authoritative even when ffmpeg remains on PATH.
    private static IReadOnlyList<string> AudioFormats()
        => FfmpegLocator.IsUsable ? SupportedAudioFormats : ["wav"];

    // The bmpseq sequence is always available; the muxed ffmpeg containers are
    // advertised only when ffmpeg is usable.
    private static IReadOnlyList<CaptureVideoFormatDto> BuildVideoFormats()
    {
        if (!FfmpegLocator.IsUsable)
            return SupportedVideoFormats;

        var formats = new List<CaptureVideoFormatDto>(SupportedVideoFormats);
        foreach (var f in FfmpegVideoFormats.All)
            formats.Add(new CaptureVideoFormatDto(
                f.Id, f.Container, [f.VideoCodec], [f.AudioCodec],
                RequiresFfmpeg: true,
                SupportsMicrophone: true));
        return formats;
    }

    public ValueTask<ListCapturesResponse> ListCapturesAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out var session))
            return ValueTask.FromResult(new ListCapturesResponse(
                HostProtocolMapper.MissingSessionStatus(request.SessionId), []));

        lock (session.SyncRoot)
        {
            if (session.IsFaultDetached)
                return ValueTask.FromResult(new ListCapturesResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), []));

            var captures = new List<CaptureSessionDto>(session.CaptureSessions.Values);
            return ValueTask.FromResult(new ListCapturesResponse(RpcStatus.Ok(), captures));
        }
    }

    public ValueTask<StartCaptureResponse> StartCaptureAsync(
        StartCaptureRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out var session))
            return ValueTask.FromResult(new StartCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

        if (string.IsNullOrWhiteSpace(request.TargetPath))
            return ValueTask.FromResult(new StartCaptureResponse(RpcStatus.InvalidArgument("TargetPath is required."), null));

        var format = (request.Format ?? string.Empty).Trim().ToLowerInvariant();
        if (format.Length == 0)
        {
            var kindName = request.Kind switch
            {
                CaptureKind.Video => "video",
                CaptureKind.Audio => "audio",
                _ => "image"
            };
            if (MediaCapture.TryGetExplicitDefault(kindName, out var configured))
                format = configured.Trim().ToLowerInvariant();
        }
        var captureId = $"capture-{Guid.NewGuid():N}";

        var response = request.Kind switch
        {
            CaptureKind.Video => StartVideoCapture(session, request, format, captureId),
            CaptureKind.Audio => StartAudioCapture(session, request, format, captureId),
            // Screenshot (and any future one-shot kinds) keep the lightweight
            // metadata handle; the actual encode happens via CaptureFrame.
            _ => StartMetadataCapture(session, request, captureId),
        };
        return ValueTask.FromResult(response);
    }

    /// <summary>Factor muxed recording and nested startup cleanup without changing lock, launch, disposal or exception boundaries.</summary>
    /// <param name="session">The target runtime session.</param>
    /// <param name="request">The original host request.</param>
    /// <param name="format">The already normalized format id.</param>
    /// <param name="captureId">The existing capture id.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: FR-MED-004/ac-04. Factor muxed recording and nested startup cleanup without changing lock, launch, disposal or exception boundaries.</remarks>
    private StartCaptureResponse StartVideoCapture(
        EmulatorRuntimeSession session, StartCaptureRequest request, string format, string captureId)
    {
        // Reject early if a video capture is already active (the atomic backstop for
        // the concurrent-start race is in BeginVideoCapture).
        if (session.IsVideoCaptureActive)
            return new StartCaptureResponse(
                RpcStatus.FailedPrecondition("A video capture is already active for this session."), null);

        // FR-MED-002: numbered-BMP sequence (no external tooling). TargetPath is a directory.
        if (format is "" or "bmp" or "bmpseq")
        {
            if (WantsMicrophone(request))
                return new StartCaptureResponse(
                    RpcStatus.InvalidArgument("Microphone narration is only supported for ffmpeg video formats: mp4, mkv, or avi."),
                    null);

            FrameSequenceCapture sink;
            try
            {
                sink = new FrameSequenceCapture(request.TargetPath, ParseFrameMode(request.Options));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return new StartCaptureResponse(RpcStatus.InvalidArgument($"Could not start capture: {ex.Message}"), null);
            }

            return RegisterVideo(session, request, captureId, sink, audioTrack: null, registry: _registry);
        }

        // FR-MED-004: muxed video+audio via external ffmpeg (mp4/mkv/avi).
        if (FfmpegVideoFormats.TryGet(format, out var videoFormat))
            return StartFfmpegVideoCapture(session, request, format, captureId, videoFormat);

        return new StartCaptureResponse(
            RpcStatus.InvalidArgument($"Unsupported video format '{request.Format}'. Use bmpseq, mp4, mkv, avi, or gif."), null);
    }

    /// <summary>Prepare and register muxed capture with the existing lock and error boundaries.</summary>
    /// <param name="session">The target session.</param>
    /// <param name="request">The original capture request.</param>
    /// <param name="format">The normalized format id.</param>
    /// <param name="captureId">The already allocated capture id.</param>
    /// <param name="videoFormat">The format resolved by the original catalog lookup.</param>
    /// <returns>The existing status and capture metadata, or the original structured failure.</returns>
    /// <remarks>2026-12-12: FR-MED-004/ac-04. Launch outside the session lock and supervise audio after ownership transfers.</remarks>
    private StartCaptureResponse StartFfmpegVideoCapture(EmulatorRuntimeSession session, StartCaptureRequest request, string format, string captureId, FfmpegVideoFormat videoFormat)
    {
        var ffmpegPath = FfmpegLocator.Locate();
        if (ffmpegPath is null)
            return new StartCaptureResponse(RpcStatus.Unavailable("ffmpeg was not found on PATH (or VICESHARP_FFMPEG). Install ffmpeg to record muxed video."), null);
        int width, height;
        double frameRate;
        bool includeAudio;
        var microphoneInput = ResolveMicrophoneInput(request);
        lock (session.SyncRoot)
        {
            if (!_registry.IsCurrent(session))
                return new StartCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);
            if (session.SnapshotMutationRejection is { } rejection)
                return new StartCaptureResponse(rejection, null);

            if (session.Machine.Devices.GetByRole(DeviceRole.VideoChip) is not IVideoChip videoChip)
                return new StartCaptureResponse(RpcStatus.Unavailable("The session has no video chip."), null);
            width = videoChip.FrameWidth;
            height = videoChip.FrameHeight;
            frameRate = (session.Architecture as IProfiledArchitectureDescriptor)?.MachineProfile.RefreshRateHz ?? 50.0;
            // GIF has no audio stream. ffmpeg exits -22 if one is mapped.
            includeAudio = session.AudioCaptureTap is not null && !string.Equals(format, "gif", StringComparison.OrdinalIgnoreCase);
        }

        // Muxed video needs the audio tap; reject if it is already in use (a WAV
        // recording, or another muxed capture) before launching ffmpeg.
        if (includeAudio && session.AudioCaptureTap is { IsRecording: true })
            return new StartCaptureResponse(RpcStatus.FailedPrecondition("Audio is already being recorded for this session."), null);
        FfmpegVideoRecorder recorder;
        try
        {
            // Launch ffmpeg + wait for the socket connect OUTSIDE the session lock
            // so a slow/failed start never stalls other RPCs on the session.
            recorder = new FfmpegVideoRecorder(ffmpegPath, videoFormat, width, height, frameRate, request.TargetPath, includeAudio, SidSampleRate, SidChannels, microphoneInput);
            StartRecorder(recorder);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new StartCaptureResponse(RpcStatus.InvalidArgument($"Could not start ffmpeg video capture: {ex.Message}"), null);
        }

        return RegisterFfmpegVideo(session, request, captureId, recorder, includeAudio, registry: _registry);
    }

    /// <summary>Start the recorder and dispose it if startup fails, before rethrowing.</summary>
    /// <param name="recorder">The constructed recorder whose ownership is not yet registered.</param>
    /// <remarks>2026-12-12: FR-MED-004/ac-04. Mechanical analyzer maintenance; preserve statement, callback, exception and state order.</remarks>
    private static void StartRecorder(FfmpegVideoRecorder recorder)
    {
        try
        {
            recorder.StartForRegistration();
        }
        catch
        {
            // Release the ffmpeg process + sockets if Start failed partway
            // (the caller must not leak a half-started recorder).
            recorder.Dispose();
            throw;
        }
    }

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume binds audio accept to its originating capture.</summary>
    internal static StartCaptureResponse RegisterFfmpegVideo(
        EmulatorRuntimeSession session, StartCaptureRequest request, string captureId,
        FfmpegVideoRecorder recorder, bool includeAudio, AppExceptionBoundary? reporter = null,
        EmulatorRuntimeRegistry? registry = null)
    {
        var response = RegisterVideo(session, request, captureId, recorder, includeAudio ? recorder : null, registry);
        if (response.Capture is not null && includeAudio)
        {
            recorder.SuperviseAudioAccept(reporter ?? AppExceptionBoundary.Process, () =>
            {
                lock (session.SyncRoot)
                {
                    session.DetachVideoCapture(captureId);
                    if (session.CaptureSessions.TryGetValue(captureId, out var capture))
                        session.CaptureSessions[captureId] = capture with { IsActive = false };
                }
            });
        }

        return response;
    }

    /// <summary>
    /// Registers an already-started sink. Disposes rejected sinks outside the session lock.
    /// 2026-11-27: TR-APP-EXCEPTION-002/isolate-before-resume rejects a sink
    /// when the session detached during allocation.
    /// </summary>
    private static StartCaptureResponse RegisterVideo(
        EmulatorRuntimeSession session, StartCaptureRequest request, string captureId,
        IVideoCaptureSink sink, IAudioRecorder? audioTrack, EmulatorRuntimeRegistry? registry)
    {
        StartCaptureResponse? response = null;

        void Commit()
        {
            if (session.SnapshotMutationRejection is { } rejection)
            {
                response = new StartCaptureResponse(rejection, null);
                return;
            }

            session.BeginVideoCapture(captureId, sink, audioTrack);
            response = RegisterCapture(session, request, captureId);
        }

        try
        {
            lock (session.SyncRoot)
            {
                if (!session.IsFaultDetached)
                {
                    if (registry is null)
                        Commit();
                    else
                        _ = registry.RunIfCurrent(session, Commit);
                }
            }
        }
        catch (InvalidOperationException ex)
        {
            response = new StartCaptureResponse(RpcStatus.FailedPrecondition(ex.Message), null);
        }

        if (response?.Capture is null)
            sink.Dispose();
        return response ?? new StartCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);
    }

    /// <summary>
    /// Creates and transfers an audio recorder to a live session.
    /// 2026-11-27: TR-APP-EXCEPTION-002/isolate-before-resume releases the
    /// unowned recorder if detachment wins the registration race.
    /// 2026-12-18: TEST-APP-EXCEPTION-002/secondary-failure observes both untransferred resources at the capture service entry.
    /// </summary>
    private StartCaptureResponse StartAudioCapture(
        EmulatorRuntimeSession session, StartCaptureRequest request, string format, string captureId)
    {
        if (GetAudioCaptureRejection(session, request, format) is { } rejection)
            return new StartCaptureResponse(rejection, null);

        Stream? stream = null;
        IAudioRecorder? recorder = null;
        var transferred = false;
        try
        {
            recorder = _createAudioRecorder(request, format, out stream);
            if (recorder is null || stream is null)
                return new StartCaptureResponse(
                    RpcStatus.InvalidArgument($"Unsupported audio format '{request.Format}'. ffmpeg was not found for flac or mp3."), null);
            lock (session.SyncRoot)
            {
                if (!session.IsFaultDetached)
                {
                    session.BeginAudioCapture(captureId, recorder, stream);
                    transferred = true;
                    return RegisterCapture(session, request, captureId);
                }
            }
            return new StartCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);
        }
        catch (InvalidOperationException ex)
        {
            return new StartCaptureResponse(RpcStatus.FailedPrecondition(ex.Message), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new StartCaptureResponse(RpcStatus.InvalidArgument($"Could not start capture: {ex.Message}"), null);
        }
        finally
        {
            if (!transferred)
                ReleaseFailedAudioStart(_exceptionReporter, recorder, stream);
        }
    }

    /// <summary>TR-APP-EXCEPTION-002/secondary-faults keeps a partially acquired stream with the caller.</summary>
    private static IAudioRecorder? CreateAudioRecorder(StartCaptureRequest request, string format, out Stream? stream)
    {
        stream = null;
        var directory = Path.GetDirectoryName(request.TargetPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (string.Equals(format, "flac", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(format, "mp3", StringComparison.OrdinalIgnoreCase))
        {
            var ffmpeg = FfmpegLocator.Locate();
            if (ffmpeg is null)
                return null;
            stream = new MemoryStream();
            string? bitrate = null;
            request.Options?.TryGetValue("audioBitrate", out bitrate);
            return new FfmpegAudioRecorder(request.TargetPath, format, SidSampleRate, SidChannels, ffmpeg, bitrate);
        }

        stream = new FileStream(request.TargetPath, FileMode.Create, FileAccess.Write);
        return new WavAudioRecorder(stream, SidSampleRate, SidChannels);
    }

    /// <summary>
    /// 2026-12-18: TR-APP-EXCEPTION-002/secondary-faults releases both unregistered resources
    /// and reports cleanup faults without replacing the startup result.
    /// </summary>
    internal static void ReleaseFailedAudioStart(AppExceptionBoundary reporter, IDisposable? recorder, IDisposable? stream)
    {
        Release(recorder);
        Release(stream);

        void Release(IDisposable? resource)
        {
            try
            {
                resource?.Dispose();
            }
            catch (Exception fault)
            {
                reporter.ReportSecondary("capture-audio-start", "rollback-failed", fault);
            }
        }
    }

    /// <summary>FR-MED-003. Check the format and live audio tap before allocating an output file.</summary>
    private static RpcStatus? GetAudioCaptureRejection(
        EmulatorRuntimeSession session, StartCaptureRequest request, string format)
    {
        if (!MediaCapture.IsCatalogAudioFormat(format))
            return RpcStatus.InvalidArgument($"Unsupported audio format '{request.Format}'. Use wav, flac, or mp3.");
        if (session.AudioCaptureTap is not { } tap)
            return RpcStatus.Unavailable("This session has no live audio path to record.");
        if (tap.IsRecording)
            return RpcStatus.FailedPrecondition("Audio is already being recorded for this session.");

        return null;
    }

    // BMP-sequence frame selection from the capture options ("frames" = "all" |
    // "unique"). Defaults to writing every frame.
    private static FrameSequenceMode ParseFrameMode(IReadOnlyDictionary<string, string>? options)
    {
        if (options is not null)
        {
            foreach (var kv in options)
            {
                if (kv.Key.Equals("frames", StringComparison.OrdinalIgnoreCase)
                    && kv.Value.Trim().Equals("unique", StringComparison.OrdinalIgnoreCase))
                    return FrameSequenceMode.UniqueFrames;
            }
        }

        return FrameSequenceMode.AllFrames;
    }

    private static bool WantsMicrophone(StartCaptureRequest request)
        => request.CaptureMicrophone
           || !string.IsNullOrWhiteSpace(request.MicrophoneDevice)
           || !string.IsNullOrWhiteSpace(request.MicrophoneInputFormat)
           || TryGetBooleanOption(request.Options, "capture_microphone")
           || TryGetBooleanOption(request.Options, "microphone")
           || TryGetBooleanOption(request.Options, "include_microphone")
           || HasOption(request.Options, "microphone_device")
           || HasOption(request.Options, "microphone_input_format");

    private static FfmpegMicrophoneInput? ResolveMicrophoneInput(StartCaptureRequest request)
    {
        if (!WantsMicrophone(request))
            return null;

        var inputFormat = FirstNonEmpty(
            request.MicrophoneInputFormat,
            GetOption(request.Options, "microphone_input_format"),
            GetOption(request.Options, "microphone_format"));
        var device = FirstNonEmpty(
            request.MicrophoneDevice,
            GetOption(request.Options, "microphone_device"),
            GetOption(request.Options, "microphone"));
        return FfmpegMicrophoneInput.Create(inputFormat, device);
    }

    private static bool TryGetBooleanOption(IReadOnlyDictionary<string, string>? options, string key)
    {
        var value = GetOption(options, key);
        if (value is null)
            return false;

        value = value.Trim();
        return value.Equals("true", StringComparison.OrdinalIgnoreCase)
               || value.Equals("1", StringComparison.OrdinalIgnoreCase)
               || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
               || value.Equals("on", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasOption(IReadOnlyDictionary<string, string>? options, string key)
        => !string.IsNullOrWhiteSpace(GetOption(options, key));

    private static string? GetOption(IReadOnlyDictionary<string, string>? options, string key)
    {
        if (options is null)
            return null;

        foreach (var kv in options)
        {
            if (kv.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        }

        return null;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return null;
    }

    private static StartCaptureResponse StartMetadataCapture(
        EmulatorRuntimeSession session, StartCaptureRequest request, string captureId)
    {
        lock (session.SyncRoot)
        {
            if (session.IsFaultDetached)
                return new StartCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);

            return RegisterCapture(session, request, captureId);
        }
    }

    // Records the active capture handle in the session map. Must be called under session.SyncRoot.
    private static StartCaptureResponse RegisterCapture(
        EmulatorRuntimeSession session, StartCaptureRequest request, string captureId)
    {
        var capture = new CaptureSessionDto(captureId, request.Kind, request.TargetPath, true);
        session.CaptureSessions[capture.CaptureId] = capture;
        return new StartCaptureResponse(RpcStatus.Ok(), capture);
    }

    public ValueTask<StopCaptureResponse> StopCaptureAsync(
        StopCaptureRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out var session))
            return ValueTask.FromResult(new StopCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

        CaptureSessionDto stopped;
        bool wasActive;
        IVideoCaptureSink? video = null;
        lock (session.SyncRoot)
        {
            if (session.IsFaultDetached)
                return ValueTask.FromResult(new StopCaptureResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

            if (!session.CaptureSessions.TryGetValue(request.CaptureId, out var capture))
                return ValueTask.FromResult(new StopCaptureResponse(RpcStatus.NotFound($"Capture '{request.CaptureId}' was not found."), null));

            // Mark inactive immediately under the lock so the capture map is always
            // consistent even if the off-lock finalisation below throws.
            wasActive = capture.IsActive;
            stopped = capture with { IsActive = false };
            session.CaptureSessions[request.CaptureId] = stopped;
            if (wasActive && stopped.Kind == CaptureKind.Video)
                video = session.DetachVideoCapture(request.CaptureId);
        }

        // Finalise the underlying recorder OUTSIDE session.SyncRoot - the writer
        // flush/join and ffmpeg wait can block for seconds and must not stall other
        // RPCs on the session. Only on the active -> inactive transition (a repeat
        // Stop must not tear down a different live capture).
        if (wasActive)
        {
            switch (stopped.Kind)
            {
                case CaptureKind.Video:
                    video?.Dispose();
                    break;
                case CaptureKind.Audio:
                    session.EndAudioCapture();
                    break;
            }
        }

        return ValueTask.FromResult(new StopCaptureResponse(RpcStatus.Ok(), stopped));
    }

    public async ValueTask<CaptureFrameResponse> CaptureFrameAsync(
        CaptureFrameRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out var session))
            return new CaptureFrameResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);

        if (string.IsNullOrWhiteSpace(request.FilePath))
            return new CaptureFrameResponse(RpcStatus.InvalidArgument("FilePath is required."), null);

        var format = (request.Format ?? "").Trim().ToLowerInvariant();
        if (format.Length == 0)
        {
            format = MediaCapture.TryGetExplicitDefault("image", out var configured)
                ? configured.Trim().ToLowerInvariant()
                : "png";
        }
        if (format is "jpg")
            format = "jpeg";
        if (format is not ("png" or "bmp" or "jpeg" or "gif"))
            return new CaptureFrameResponse(
                RpcStatus.InvalidArgument($"Unsupported screenshot format '{request.Format}'. Use png, bmp, jpeg, or gif."),
                null);

        byte[] frame;
        int width;
        int height;
        long cycle;

        lock (session.SyncRoot)
        {
            if (session.IsFaultDetached)
                return new CaptureFrameResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null);

            var videoChip = session.Machine.Devices.GetByRole(DeviceRole.VideoChip) as IVideoChip;
            if (videoChip is null)
                return new CaptureFrameResponse(RpcStatus.Unavailable("The session has no video chip."), null);

            frame = new byte[videoChip.FrameBuffer.Length];
            videoChip.FrameBuffer.CopyTo(frame, 0);
            width = videoChip.FrameWidth;
            height = videoChip.FrameHeight;
            cycle = session.Machine.GetState().Cycle;
        }

        var writtenFormat = await FrameCapture
            .CaptureBgraAsync(frame, width, height, request.FilePath, format, cancellationToken, request.JpegQuality)
            .ConfigureAwait(false);

        return new CaptureFrameResponse(
            RpcStatus.Ok(),
            new CaptureArtifactDto(request.FilePath, writtenFormat, cycle));
    }
}
