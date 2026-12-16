namespace ViceSharp.TestHarness;

using Google.Protobuf;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Avalonia.Host;
using ViceSharp.Core;
using ViceSharp.Chips.IEC;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using GrpcContracts = ViceSharp.Protocol.Grpc;
using Xunit;

/// <remarks>2026-12-12, FR-CFG-003 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
/// <remarks>2026-12-13: Physically reclassified environmental cases into Host.Integration; original requirement context, assertions, case data, helper state and lifetimes are retained. No product acceptance change.</remarks>
[Trait("Category", "Integration")]
public sealed class ProtocolHostIntegrationTests
{
    /// <summary>
    /// FR: FR-DRV-005, FR-HOST-006; TR: TR-HOST-STATUS-001; TEST-DRV-001.
    /// Use case: ResetAndAutostartDrive8 must read the PRG from the runtime
    /// drive after media has been attached, not by re-reading the original
    /// host D64 file.
    /// Acceptance: Moving the original D64 file after attach does not break
    /// autostart; stepping the emulated machine still loads the first PRG from
    /// the runtime drive.
    /// </summary>
    [Fact]
    public async Task EmulatorHost_ResetAndAutostartDrive8ReadsRuntimeDiskOverIecBus()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = MachineTestFactory.CreateC64RuntimeSession();
        var machine = session.Machine;
        registry.Add(session);
        var emulatorHost = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        var mediaService = new MediaServiceHost(registry);
        var diskPath = Path.Combine(Path.GetTempPath(), $"vicesharp-{Guid.NewGuid():N}.d64");
        var movedPath = diskPath + ".moved";
        await File.WriteAllBytesAsync(diskPath, CreateLoadableD64Image(), TestContext.Current.CancellationToken);

        var attached = await mediaService.AttachMediaAsync(
            new AttachMediaRequest(session.SessionId, MediaSlot.Drive8, diskPath, "demo.d64"),
            TestContext.Current.CancellationToken);
        File.Move(diskPath, movedPath);
        var autostart = await emulatorHost.ResetAndAutostartDrive8Async(
            new ResetAndAutostartDrive8Request(session.SessionId),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, attached.Status.Code);
        Assert.True(attached.Attachment!.AppliedToRuntime);
        Assert.Equal(RpcStatusCode.Ok, autostart.Status.Code);
        Assert.NotNull(autostart.EmulatorStatus);

        EmulatorCommandResponse? lastStep = autostart;
        var loadedProgram = false;
        for (var frame = 0; frame < 520; frame++)
        {
            lastStep = await emulatorHost.StepFrameAsync(
                new StepFrameRequest(session.SessionId),
                TestContext.Current.CancellationToken);
            loadedProgram |= BasicAutostartProgramLoaded(machine);
            if (loadedProgram)
            {
                break;
            }
        }

        Assert.NotNull(lastStep?.EmulatorStatus);
        Assert.True(loadedProgram, "ResetAndAutostartDrive8 should use the runtime D64 attachment after the source file is moved.");
    }

    /// <summary>
    /// FR: FR-HOST-002, TR: TR-GRPC-BOUNDARY-001.
    /// Use case: The HostProtocolClient must be able to attach media to
    /// the runtime by sending the file contents inline over gRPC rather
    /// than relying on a shared filesystem path.
    /// Acceptance: Attaching media via inline payload returns Ok and the
    /// host registers the attachment with the runtime.
    /// </summary>
    [Fact]
    public async Task GrpcHostProtocolClient_AttachesMediaPayloadWithoutSharedFilePath()
    {
        await using var host = await InProcessGrpcHost.StartAsync(TestContext.Current.CancellationToken);
        using var client = new GrpcHostProtocolClient(host.Endpoint);
        var clientOnlyPath = Path.Combine("client-only-" + Guid.NewGuid().ToString("N"), "demo.d64");
        Assert.False(File.Exists(clientOnlyPath));

        var response = await client.AttachMediaAsync(
            MediaSlot.Drive8,
            clientOnlyPath,
            isReadOnly: true,
            CreateD64Image(),
            "demo.d64",
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        Assert.NotNull(response.Attachment);
        Assert.Equal("demo.d64", response.Attachment.DisplayName);
        Assert.True(response.Attachment.IsReadOnly);
        Assert.NotEqual(clientOnlyPath, response.Attachment.FilePath, global::System.StringComparer.Ordinal);
        Assert.True(File.Exists(response.Attachment.FilePath));
    }

    /// <summary>
    /// FR: FR-HOST-001, FR: FR-HOST-003, FR: FR-HOST-005, TR: TR-GRPC-BOUNDARY-001.
    /// Use case: Walk the generated gRPC clients through Input, Snapshot,
    /// Video and Capture commands to confirm the entire service surface
    /// can be driven end-to-end over a single channel.
    /// Acceptance: Every Input, Snapshot, Video and Capture RPC returns
    /// Ok over the generated gRPC client and the returned payloads
    /// match the runtime state.
    /// </summary>
    [Fact]
    public async Task GrpcServices_RoundTripInputSnapshotVideoAndCaptureCommands()
    {
        using var host = await CreateGrpcHostAsync();
        using var httpClient = CreateGrpcHttpClient(host);
        using var channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions { HttpClient = httpClient });
        var hostClient = new GrpcContracts.EmulatorHost.EmulatorHostClient(channel);
        var inputClient = new GrpcContracts.InputService.InputServiceClient(channel);
        var videoClient = new GrpcContracts.VideoService.VideoServiceClient(channel);
        var snapshotClient = new GrpcContracts.SnapshotService.SnapshotServiceClient(channel);
        var captureClient = new GrpcContracts.CaptureService.CaptureServiceClient(channel);

        var created = await hostClient.CreateSessionAsync(
            new GrpcContracts.CreateEmulatorSessionRequest(),
            cancellationToken: TestContext.Current.CancellationToken);
        var key = await inputClient.SetKeyStateAsync(
            new GrpcContracts.SetKeyStateRequest
            {
                SessionId = created.SessionId,
                Key = "Space",
                IsPressed = true,
                PhysicalKey = "Space",
                Text = " ",
                Modifiers = 1
            },
            cancellationToken: TestContext.Current.CancellationToken);
        var joystick = await inputClient.SetJoystickStateAsync(
            new GrpcContracts.SetJoystickStateRequest
            {
                SessionId = created.SessionId,
                Port = GrpcContracts.InputPort.Joystick2,
                DirectionMask = 0x11,
                FireButton = true
            },
            cancellationToken: TestContext.Current.CancellationToken);
        var videoStatus = await videoClient.GetVideoStatusAsync(
            new GrpcContracts.SessionRequest { SessionId = created.SessionId },
            cancellationToken: TestContext.Current.CancellationToken);
        var frame = await videoClient.GetFrameAsync(
            new GrpcContracts.SessionRequest { SessionId = created.SessionId },
            cancellationToken: TestContext.Current.CancellationToken);
        var snapshot = await snapshotClient.CaptureSnapshotAsync(
            new GrpcContracts.SessionRequest { SessionId = created.SessionId },
            cancellationToken: TestContext.Current.CancellationToken);
        var restored = await snapshotClient.RestoreSnapshotAsync(
            new GrpcContracts.RestoreSnapshotRequest { SessionId = created.SessionId, Snapshot = snapshot.Snapshot },
            cancellationToken: TestContext.Current.CancellationToken);
        var capture = await captureClient.StartCaptureAsync(
            new GrpcContracts.StartCaptureRequest
            {
                SessionId = created.SessionId,
                Kind = GrpcContracts.CaptureKind.Screenshot,
                TargetPath = Path.Combine(Path.GetTempPath(), $"vice-sharp-{Guid.NewGuid():N}.bmp")
            },
            cancellationToken: TestContext.Current.CancellationToken);
        var stopped = await captureClient.StopCaptureAsync(
            new GrpcContracts.StopCaptureRequest { SessionId = created.SessionId, CaptureId = capture.Capture.CaptureId },
            cancellationToken: TestContext.Current.CancellationToken);

        AssertGrpcServiceRoundTrip(host, created, key, joystick, videoStatus, frame, snapshot, restored, capture, stopped);
    }

    private static async Task<IHost> CreateGrpcHostAsync()
    {
        var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddViceSharpGrpcHost();
                });
                webBuilder.Configure(app =>
                {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapViceSharpGrpcHost());
                });
            })
            .Build();

        await host.StartAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        return host;
    }

    private static HttpClient CreateGrpcHttpClient(IHost host)
    {
        var httpClient = host.GetTestClient();
        httpClient.DefaultRequestVersion = new Version(2, 0);
        return httpClient;
    }

    private static void AssertGrpcKeyStateDrivesCiaMatrix(IHost host, string sessionId)
    {
        var registry = host.Services.GetRequiredService<EmulatorRuntimeRegistry>();
        Assert.True(registry.TryGet(sessionId, out var session));

        lock (session.SyncRoot)
        {
            // Configure CIA1 PortB as output (DDRB = 0xFF) so writing $DC01
            // drives the keyboard column mask. Mos6526 now reports DDR-gated
            // pins from PortBOutputChanged (latch | ~DDR), so an unconfigured
            // PortB floats high and never selects a column. This mirrors the
            // canonical Cia1KeyboardScanTests setup and what the KERNAL does
            // during a real keyboard scan.
            session.Machine.Bus.Write(0xDC03, 0xFF);
            session.Machine.Bus.Write(0xDC01, 0xEF);
            Assert.Equal(0, session.Machine.Bus.Read(0xDC00) & 0x80);
        }
    }

    private static void AssertGrpcJoystickStateDrivesCiaPortA(IHost host, string sessionId)
    {
        var registry = host.Services.GetRequiredService<EmulatorRuntimeRegistry>();
        Assert.True(registry.TryGet(sessionId, out var session));

        lock (session.SyncRoot)
        {
            Assert.Equal(0, session.Machine.Bus.Read(0xDC00) & 0x11);
        }
    }

    private static byte[] CreateD64Image()
    {
        var image = CreateD64WithFirstProgram("BOOT", CreateBasicProgramPrg());
        var sectorOffset = Track18Sector1Offset();
        for (var i = 32; i < 256; i++)
            image[sectorOffset + i] = (byte)(255 - i);

        return image;
    }

    private static byte[] CreateLoadableD64Image() =>
        CreateD64WithFirstProgram("BOOT", CreateBasicProgramPrg());

    private static byte[] CreateD64WithFirstProgram(string fileName, byte[] programBytes)
    {
        if (programBytes.Length > 254)
            throw new ArgumentOutOfRangeException(nameof(programBytes), "Test PRG must fit in one D64 sector.");

        var image = new D64Image();
        image.Format();

        const int directoryEntryOffset = 2;
        image.WriteSectorByte(18, 1, directoryEntryOffset, 0x82);
        image.WriteSectorByte(18, 1, directoryEntryOffset + 1, 17);
        image.WriteSectorByte(18, 1, directoryEntryOffset + 2, 0);

        for (var index = 0; index < 16; index++)
        {
            var value = index < fileName.Length
                ? (byte)char.ToUpperInvariant(fileName[index])
                : (byte)0xA0;
            image.WriteSectorByte(18, 1, directoryEntryOffset + 3 + index, value);
        }

        image.WriteSectorByte(17, 0, 0, 0);
        image.WriteSectorByte(17, 0, 1, (byte)(programBytes.Length + 1));
        for (var offset = 0; offset < programBytes.Length; offset++)
            image.WriteSectorByte(17, 0, 2 + offset, programBytes[offset]);

        return image.ToArray();
    }

    private static byte[] CreateBasicProgramPrg()
    {
        return
        [
            0x01, 0x08,
            0x0B, 0x08,
            0x0A, 0x00,
            0x99,
            0x22, (byte)'O', (byte)'K', 0x22,
            0x00,
            0x00, 0x00
        ];
    }

    private static int Track18Sector1Offset()
    {
        var offset = 0;
        for (var track = 1; track < 18; track++)
            offset += 21 * 256;

        return offset + 256;
    }

    private static bool BasicAutostartProgramLoaded(IMachine machine)
    {
        return machine.Bus.Peek(0x0801) == 0x0B &&
            machine.Bus.Peek(0x0802) == 0x08 &&
            machine.Bus.Peek(0x0805) == 0x99 &&
            machine.Bus.Peek(0x002D) == 0x0D &&
            machine.Bus.Peek(0x002E) == 0x08;
    }

    /// <summary>2026-12-12, FR-CFG-003 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    /// <remarks><para>2026-12-12, FR-HOST-004/ac-01, FR-HOST-004/ac-02 and TR-GRPC-BOUNDARY-001/tr-grpc-boundary-ac-1: correct the borrowed host formal to IHost, matching CreateGrpcHostAsync and the existing runtime assertion helpers. The caller still owns its using lifetime; assertion bodies, inputs, order and DTO checks are unchanged. This type-only maintenance makes no acceptance claim.</para></remarks>
    /// <param name="host">The started IHost borrowed synchronously from the caller; this helper neither replaces nor disposes it.</param>
    /// <param name="created">The original session-creation response identifying the runtime session inspected by the assertions.</param>
    /// <param name="key">The original generated-client keyboard-command response.</param>
    /// <param name="joystick">The original generated-client joystick-command response.</param>
    /// <param name="videoStatus">The original video-availability response selecting the existing frame assertions.</param>
    /// <param name="frame">The original frame response retained for available and unavailable video paths.</param>
    /// <param name="snapshot">The original captured snapshot response and payload.</param>
    /// <param name="restored">The original snapshot-restore response.</param>
    /// <param name="capture">The original start-capture response.</param>
    /// <param name="stopped">The original stop-capture response.</param>
    private static void AssertGrpcServiceRoundTrip(IHost host, GrpcContracts.CreateEmulatorSessionResponse created, GrpcContracts.InputCommandResponse key, GrpcContracts.InputCommandResponse joystick, GrpcContracts.GetVideoStatusResponse videoStatus, GrpcContracts.GetVideoFrameResponse frame, GrpcContracts.CaptureSnapshotResponse snapshot, GrpcContracts.RestoreSnapshotResponse restored, GrpcContracts.StartCaptureResponse capture, GrpcContracts.StopCaptureResponse stopped)
    {

        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, key.Status.Code);
        Assert.Contains(key.InputState.Keys, state =>
            global::System.String.Equals(state.Key, "Space", global::System.StringComparison.Ordinal) &&
            state.IsPressed &&
            state.AppliedToRuntime &&
            global::System.String.Equals(state.PhysicalKey, "Space", global::System.StringComparison.Ordinal) &&
            global::System.String.Equals(state.Text, " ", global::System.StringComparison.Ordinal) &&
            state.Modifiers == 1);
        AssertGrpcKeyStateDrivesCiaMatrix(host, created.SessionId);
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, joystick.Status.Code);
        Assert.Contains(joystick.InputState.Joysticks, state =>
            state.Port == GrpcContracts.InputPort.Joystick2 &&
            state.State.FireButton &&
            state.State.AppliedToRuntime);
        AssertGrpcJoystickStateDrivesCiaPortA(host, created.SessionId);
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, videoStatus.Status.Code);
        Assert.NotNull(videoStatus.VideoStatus);
        if (videoStatus.VideoStatus.IsAvailable)
        {
            Assert.Equal(GrpcContracts.RpcStatusCode.Ok, frame.Status.Code);
            Assert.NotNull(frame.Frame);
            Assert.NotEmpty(frame.Frame.Bgra);
        }
        else
        {
            Assert.Equal(GrpcContracts.RpcStatusCode.Unavailable, frame.Status.Code);
        }
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, snapshot.Status.Code);
        Assert.NotEmpty(snapshot.Snapshot.Payload);
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, restored.Status.Code);
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, capture.Status.Code);
        Assert.True(capture.Capture.IsActive);
        Assert.Equal(GrpcContracts.RpcStatusCode.Ok, stopped.Status.Code);
        Assert.False(stopped.Capture.IsActive);

    }
}
