namespace ViceSharp.TestHarness;

using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

/// <summary>
/// Direct (in-process, no gRPC) unit tests for the
/// <see cref="CaptureServiceHost"/> RPC surface
/// (<see cref="ICaptureService.StartCaptureAsync"/> /
/// <see cref="ICaptureService.StopCaptureAsync"/> /
/// <see cref="ICaptureService.CaptureFrameAsync"/>) against a minimal
/// in-memory architecture. Complements the chip-layer frame-capture
/// coverage (#94, RUNTIME-CAPTURE-001 / RUNTIME-CAPTURE-002) by
/// exercising the host-RPC layer that wraps it: session resolution,
/// status mapping, argument validation, and cancellation contracts.
/// Uses <see cref="MinimalHostArchitectureDescriptor"/> so the tests
/// do not require C64 ROM assets on disk and can run in any worktree.
/// </summary>
/// <remarks>2026-12-13: Global rule 4.3 classification repair. Keep isolated missing-session, cancellation, validation and metadata-handle cases with relative opaque fixture paths. Existing member requirement context, assertions and case identities are retained; no product AC change.</remarks>
public sealed class CaptureServiceHostTests
{
    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls StartCapture with a session id that the
    /// host runtime registry does not know about.
    /// Acceptance: The RPC returns the standard missing-session NotFound
    /// status (carrying the unknown session id) and no capture payload.
    /// </summary>
    [Fact]
    public async Task StartCaptureAsync_MissingSession_ReturnsMissingSessionStatus()
    {
        var registry = new EmulatorRuntimeRegistry();
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.StartCaptureAsync(
            new StartCaptureRequest("does-not-exist", CaptureKind.Screenshot, "out.bmp"),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.NotFound, response.Status.Code);
        Assert.Contains("does-not-exist", response.Status.Message);
        Assert.Null(response.Capture);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls StopCapture with a session id that the
    /// host runtime registry does not know about.
    /// Acceptance: The RPC returns the standard missing-session NotFound
    /// status and no capture payload, without consulting any session's
    /// capture map.
    /// </summary>
    [Fact]
    public async Task StopCaptureAsync_MissingSession_ReturnsMissingSessionStatus()
    {
        var registry = new EmulatorRuntimeRegistry();
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.StopCaptureAsync(
            new StopCaptureRequest("does-not-exist", "capture-id"),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.NotFound, response.Status.Code);
        Assert.Contains("does-not-exist", response.Status.Message);
        Assert.Null(response.Capture);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls CaptureFrame with a session id that the
    /// host runtime registry does not know about.
    /// Acceptance: The RPC returns the standard missing-session NotFound
    /// status and no artifact, without touching the filesystem.
    /// </summary>
    [Fact]
    public async Task CaptureFrameAsync_MissingSession_ReturnsMissingSessionStatus()
    {
        var registry = new EmulatorRuntimeRegistry();
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.CaptureFrameAsync(
            new CaptureFrameRequest("does-not-exist", "captures/frame.bmp"),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.NotFound, response.Status.Code);
        Assert.Contains("does-not-exist", response.Status.Message);
        Assert.Null(response.Artifact);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls StartCapture against a freshly
    /// registered session, expecting a logical capture handle it can
    /// later pass to StopCapture.
    /// Acceptance: Status is Ok, the returned <see cref="CaptureSessionDto"/>
    /// echoes the requested <see cref="CaptureKind"/> and target path,
    /// flags the capture as active, and its CaptureId is registered in
    /// the session's capture map so subsequent Stop calls can find it.
    /// </summary>
    [Fact]
    public async Task StartCaptureAsync_ValidSession_ReturnsOkAndRegistersCapture()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);
        var targetPath = Path.Combine("captures", $"vice-sharp-{Guid.NewGuid():N}.bmp");

        var response = await captureService.StartCaptureAsync(
            new StartCaptureRequest(session.SessionId, CaptureKind.Screenshot, targetPath),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        Assert.NotNull(response.Capture);
        Assert.Equal(CaptureKind.Screenshot, response.Capture.Kind);
        Assert.Equal(targetPath, response.Capture.TargetPath);
        Assert.True(response.Capture.IsActive);
        Assert.NotEmpty(response.Capture.CaptureId);
        Assert.True(session.CaptureSessions.ContainsKey(response.Capture.CaptureId));
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls StopCapture with a session it owns but a
    /// CaptureId that was never started (or has already been removed).
    /// Acceptance: StopCapture returns NotFound, the message identifies
    /// the offending CaptureId, and no capture payload is returned.
    /// </summary>
    [Fact]
    public async Task StopCaptureAsync_UnknownCaptureId_ReturnsNotFound()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.StopCaptureAsync(
            new StopCaptureRequest(session.SessionId, "capture-does-not-exist"),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.NotFound, response.Status.Code);
        Assert.Contains("capture-does-not-exist", response.Status.Message);
        Assert.Null(response.Capture);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls StartCapture for a valid session but
    /// forgets to supply a target path (or supplies whitespace).
    /// Acceptance: StartCapture returns InvalidArgument, no capture is
    /// registered in the session's capture map, and no capture payload
    /// is returned.
    /// </summary>
    [Fact]
    public async Task StartCaptureAsync_EmptyTargetPath_ReturnsInvalidArgument()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.StartCaptureAsync(
            new StartCaptureRequest(session.SessionId, CaptureKind.Screenshot, "   "),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.InvalidArgument, response.Status.Code);
        Assert.Null(response.Capture);
        Assert.Empty(session.CaptureSessions);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client calls CaptureFrame for a valid session but
    /// supplies an empty/whitespace file path. The host must reject the
    /// request before doing any frame-buffer work or filesystem I/O.
    /// Acceptance: CaptureFrame returns InvalidArgument and no artifact.
    /// </summary>
    [Fact]
    public async Task CaptureFrameAsync_EmptyFilePath_ReturnsInvalidArgument()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.CaptureFrameAsync(
            new CaptureFrameRequest(session.SessionId, "   "),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.InvalidArgument, response.Status.Code);
        Assert.Null(response.Artifact);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client cancels a StartCapture RPC before the host
    /// has a chance to service it; the host must observe the
    /// cancellation rather than registering a half-initialised capture.
    /// Acceptance: Invoking StartCaptureAsync with an already-cancelled
    /// <see cref="CancellationToken"/> throws
    /// <see cref="OperationCanceledException"/> (matching the
    /// <c>ThrowIfCancellationRequested</c> contract).
    /// </summary>
    /// <remarks>2026-12-12: FR-MED-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-08). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task StartCaptureAsync_CancelledToken_Throws()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await captureService.StartCaptureAsync(
                new StartCaptureRequest(session.SessionId, CaptureKind.Screenshot, "out.bmp"),
                cts.Token).ConfigureAwait(true));
        Assert.Empty(session.CaptureSessions);
    }

    /// <summary>
    /// FR/TR: FR-MED (BACKFILL-HOSTUI-001 Capture RPC).
    /// Use case: A client cancels a StopCapture RPC before the host
    /// has a chance to service it.
    /// Acceptance: Invoking StopCaptureAsync with an already-cancelled
    /// <see cref="CancellationToken"/> throws
    /// <see cref="OperationCanceledException"/> before any session
    /// lookup or capture-map mutation occurs.
    /// </summary>
    /// <remarks>2026-12-12: FR-MED-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-08). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task StopCaptureAsync_CancelledToken_Throws()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await captureService.StopCaptureAsync(
                new StopCaptureRequest(session.SessionId, "any-capture-id"),
                cts.Token).ConfigureAwait(true));
    }

    /// <summary>
    /// FR-MED-001 / TR-MEDIA-001 (x64sc media-capture parity - capability discovery).
    /// Use case: capability discovery for an unknown session.
    /// Acceptance: GetCaptureCapabilities returns the standard missing-session NotFound status.
    /// </summary>
    [Fact]
    public async Task GetCaptureCapabilitiesAsync_MissingSession_ReturnsMissingSessionStatus()
    {
        var registry = new EmulatorRuntimeRegistry();
        var captureService = new CaptureServiceHost(registry);

        var response = await captureService.GetCaptureCapabilitiesAsync(
            new SessionRequest("does-not-exist"), TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.NotFound, response.Status.Code);
        Assert.Contains("does-not-exist", response.Status.Message);
    }

    /// <summary>
    /// FR-MED-002 / FR-MED-004 (video capture format validation).
    /// Use case: a client requests a video format the host does not support at all
    /// (not bmpseq, and not one of the ffmpeg containers mp4/mkv/avi) - e.g. "wmv".
    /// Acceptance: StartCapture(Video) returns InvalidArgument, registers no
    /// capture, and does not arm the session.
    /// </summary>
    [Fact]
    public async Task StartCapture_Video_UnsupportedFormat_ReturnsInvalidArgument()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreateMinimalSession();
        registry.Add(session);
        var captureService = new CaptureServiceHost(registry);
        var dir = Path.Combine("captures", $"vice-sharp-{Guid.NewGuid():N}");

        var response = await captureService.StartCaptureAsync(
            new StartCaptureRequest(session.SessionId, CaptureKind.Video, dir, "wmv"),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.InvalidArgument, response.Status.Code);
        Assert.Null(response.Capture);
        Assert.Empty(session.CaptureSessions);
        Assert.False(session.IsVideoCaptureActive);
    }

    private static EmulatorRuntimeSession CreateMinimalSession()
    {
        var factory = new DefaultEmulatorRuntimeFactory(
            new ArchitectureBuilder(),
            [MinimalHostArchitectureDescriptor.Instance],
            MinimalHostArchitectureDescriptor.ArchitectureId);
        return factory.Create(new CreateEmulatorSessionRequest());
    }
}
