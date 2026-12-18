using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using ViceSharp.RomFetch;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
/// Pin the managed projection of the devices at the native READY load boundary.
/// </summary>
/// <param name="output">The retained xUnit evidence output.</param>
public sealed class C64NativeSnapshotRuntimeBindingTests(ITestOutputHelper output)
{
    private const string OriginalReadyHash = "5C284F5CF0A1BC7E01A2E4117A74158B7A9D60485F5626448F4B7655C0E23C19";
    private const string NormalizedReadyHash = "CB4EB08D47A9C1F4BA7F6CD30A1ED5CAFEF0B8C50AAE57E9153E4B1831E8805E";
    private const string Mos6569ReadyHash = "04FA9D86827B91CA9C9156CB696B8054B975C8FCA65C5A6895BDB4A6214E0E28";
    private const ulong Mos6569ReadyGate = 2142507;

    /// <summary>2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. The pinned READY preparation observations.</summary>
    private sealed record ReadyInput(string OriginalHash, string NativeHash, byte ViciiModel, uint DriveNoneMask);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Describe the service result, registered generation and exact saved boundary.
    /// </summary>
    private readonly record struct PublicReadyResult(RpcStatusCode Status, string? SessionId, long? ReportedClock,
        long LiveClock, int GenerationDelta, string OriginalHash, ushort? ProgramCounter);

    /// <summary>
    /// Use case: Public ready restore expectations reject wrong service outcomes.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Reject fallback clocks, missing commits and accidental mutation on rejection.
    /// </summary>
    [Fact]
    public void Public_ready_restore_expectations_reject_wrong_service_outcomes()
    {
        var success = new PublicReadyResult(RpcStatusCode.Ok, "c64-public-ready", 109163946, 109163946, 1,
            OriginalReadyHash, 0x5769);
        AssertPublicRestore(success);
        RejectSuccess(success with { Status = RpcStatusCode.InvalidArgument });
        RejectSuccess(success with { SessionId = "other-session" });
        RejectSuccess(success with { ReportedClock = 0 });
        RejectSuccess(success with { LiveClock = 109163947 });
        RejectSuccess(success with { GenerationDelta = 0 });
        RejectSuccess(success with { GenerationDelta = 2 });
        RejectSuccess(success with { OriginalHash = NormalizedReadyHash });
        RejectSuccess(success with { ProgramCounter = 0x576a });

        foreach (var expected in new[] { RpcStatusCode.InvalidArgument, RpcStatusCode.Unavailable })
        {
            AssertPublicRejection(expected, expected, hasStatus: false, stateUnchanged: true, generationDelta: 0);
            Assert.ThrowsAny<XunitException>(() => AssertPublicRejection(expected, RpcStatusCode.Ok, false, true, 0));
            Assert.ThrowsAny<XunitException>(() => AssertPublicRejection(expected, expected, true, true, 0));
            Assert.ThrowsAny<XunitException>(() => AssertPublicRejection(expected, expected, false, false, 0));
            Assert.ThrowsAny<XunitException>(() => AssertPublicRejection(expected, expected, false, true, 1));
        }

        static void RejectSuccess(PublicReadyResult wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertPublicRestore(wrong));
    }

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. The READY response and board must agree at the native saved boundary.</summary>
    private static void AssertPublicRestore(PublicReadyResult result) => Assert.Equal(
        new PublicReadyResult(RpcStatusCode.Ok, "c64-public-ready", 109163946, 109163946, 1, OriginalReadyHash, 0x5769), result);

    /// <summary>
    /// Use case: Public ready restore mos6569 expectations reject wrong service outcomes.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and TEST-SNP-002.
    /// Check the exact service result against the pinned MOS6569 READY receipt.
    /// </summary>
    [Fact]
    public void Public_ready_restore_mos6569_expectations_reject_wrong_service_outcomes()
    {
        var saved = new PublicReadyResult(RpcStatusCode.Ok, "c64-public-mos6569-ready", 2142506,
            2142506, 1, Mos6569ReadyHash, 0xe5cf);
        AssertMos6569PublicRestore(saved);
        Reject(saved with { Status = RpcStatusCode.InvalidArgument });
        Reject(saved with { SessionId = "c64-public-ready" });
        Reject(saved with { ReportedClock = 2142507 });
        Reject(saved with { LiveClock = 2142507 });
        Reject(saved with { GenerationDelta = 0 });
        Reject(saved with { GenerationDelta = 2 });
        Reject(saved with { OriginalHash = OriginalReadyHash });
        Reject(saved with { ProgramCounter = 0x5769 });

        static void Reject(PublicReadyResult wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertMos6569PublicRestore(wrong));
    }

    /// <summary>2026-11-27, TEST-SNP-002. Check the registered MOS6569 session and saved boundary.</summary>
    private static void AssertMos6569PublicRestore(PublicReadyResult result) => Assert.Equal(
        new PublicReadyResult(RpcStatusCode.Ok, "c64-public-mos6569-ready", 2142506, 2142506, 1, Mos6569ReadyHash, 0xe5cf), result);

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Check the public response and unchanged state after rejection.</summary>
    private static void AssertPublicRejection(RpcStatusCode expected, RpcStatusCode actual, bool hasStatus,
        bool stateUnchanged, ulong generationDelta) => Assert.Equal((expected, false, true, 0UL),
            (actual, hasStatus, stateUnchanged, generationDelta));

    /// <summary>
    /// Use case: Native public restore resumes the pinned ready fixture.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore and TEST-SNP-002.
    /// Load the unmodified READY snapshot through the public service and compare its resumed trace.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_resumes_the_pinned_ready_fixture()
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] payload = await File.ReadAllBytesAsync(path, cancellation);
        var board = CreateReadyBoard();
        var session = new EmulatorRuntimeSession("c64-public-ready", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var unavailableFactory = new UnavailableReadyRuntime();
        ISnapshotService unavailable = new SnapshotServiceHost(registry, unavailableFactory);
        var sessionRequest = new SessionRequest(session.SessionId);
        var initial = await unavailable.CaptureSnapshotAsync(sessionRequest, cancellation);
        var starting = session.SnapshotMutationGeneration;
        var invalid = await unavailable.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto("vice.native.vsf", 0, [.. payload.AsSpan(0, 16)])), cancellation);
        var afterInvalid = await unavailable.CaptureSnapshotAsync(sessionRequest, cancellation);
        AssertPublicRejection(RpcStatusCode.InvalidArgument, invalid.Status.Code, invalid.EmulatorStatus is not null,
            Assert.IsType<SnapshotDto>(initial.Snapshot).Payload.AsSpan().SequenceEqual(
                Assert.IsType<SnapshotDto>(afterInvalid.Snapshot).Payload), session.SnapshotMutationGeneration - starting);
        Assert.Equal(0, unavailableFactory.Calls);

        var request = new RestoreSnapshotRequest(session.SessionId, new SnapshotDto("vice.native.vsf", 0, payload));
        var failed = await unavailable.RestoreSnapshotAsync(request, cancellation);
        var afterUnavailable = await unavailable.CaptureSnapshotAsync(sessionRequest, cancellation);
        AssertPublicRejection(RpcStatusCode.Unavailable, failed.Status.Code, failed.EmulatorStatus is not null,
            Assert.IsType<SnapshotDto>(initial.Snapshot).Payload.AsSpan().SequenceEqual(
                Assert.IsType<SnapshotDto>(afterUnavailable.Snapshot).Payload), session.SnapshotMutationGeneration - starting);
        Assert.Equal(1, unavailableFactory.Calls);

        ISnapshotService service = new SnapshotServiceHost(registry);
        var response = await service.RestoreSnapshotAsync(request, cancellation);
        AssertPublicRestore(ObservePublicRestore(session, starting, payload, response));
        CompareReadyTrace(board);
    }

    /// <summary>
    /// Use case: Native public restore resumes the pinned mos6569 ready fixture.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and TEST-SNP-002.
    /// Compare the first 100000 resumed clocks on the MOS6569 C64 with pinned x64sc.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_resumes_the_pinned_mos6569_ready_fixture()
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = RequiredEnvironmentPath("VICESHARP_C64_MOS6569_READY_VSF");
        byte[] payload = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(Mos6569ReadyHash, Convert.ToHexString(SHA256.HashData(payload)));
        var board = CreateReadyBoard(profileId: "c64");
        var session = new EmulatorRuntimeSession("c64-public-mos6569-ready", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var starting = session.SnapshotMutationGeneration;
        var returned = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, payload)), cancellation);
        Assert.True(returned.Status.Code == RpcStatusCode.Ok, returned.Status.Message);
        AssertMos6569PublicRestore(ObservePublicRestore(session, starting, payload, returned));

        CompareReadyWindow(board, RequiredEnvironmentPath("VICESHARP_C64_MOS6569_READY_TRACE"),
            "5B6347E106A7913318A9A379ED89C1EE9C97ACC761D6DE209028F7994723B510", Mos6569ReadyGate);
        output.WriteLine("MOS6569 VSF SHA-256 {0}.", Mos6569ReadyHash);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Read the same response and mutation fields for both READY models.</summary>
    private static PublicReadyResult ObservePublicRestore(EmulatorRuntimeSession session, ulong starting,
        byte[] payload, RestoreSnapshotResponse response) => new(response.Status.Code, response.EmulatorStatus?.SessionId,
            response.EmulatorStatus?.Cycle, session.Machine.Clock.TotalCycles,
            checked((int)(session.SnapshotMutationGeneration - starting)), Convert.ToHexString(SHA256.HashData(payload)),
            response.EmulatorStatus?.Pc);

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Make native acquisition fail deterministically after envelope validation.</summary>
    private sealed class UnavailableReadyRuntime : IViceNativeFactory
    {
        public int Calls { get; private set; }

        /// <inheritdoc />
        public ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model, TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(ViceMachineKind.C64Sc, machine);
            Assert.Equal(ViceMachineModel.C64CPal, model);
            Assert.Equal(TimeSpan.FromSeconds(10), timeout);
            Assert.Equal(TestContext.Current.CancellationToken, cancellationToken);
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable, "Scripted unavailable runtime.");
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Values read through the managed native factory.</summary>
    private sealed record ReadyDevices(
        ulong Clock, ushort Pc, byte PortDirection, byte PortData, byte Ram0, byte Ram1,
        ushort RasterLine, byte RasterCycle, ushort VideoCounter, ushort VideoCounterBase,
        byte RowCounter, byte PrefetchCycles, byte MatrixIndex, ushort[] TimerPipelines, ulong[] TimerClocks,
        byte SidBusValue, uint SidBusLifetime, string ColorRamHash, string VideoBufferHash, string ColorBufferHash);

    /// <summary>
    /// Use case: Mock rejects misaligned native ready fields.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Test the same readiness assertions against pinned VICE
    /// observations and deliberate ABI misreads before binding the managed importer.
    /// </summary>
    [Fact]
    public void Mock_rejects_misaligned_native_ready_fields()
    {
        var scripted = new ReadyDevices(109163946, 0x5769, 0x2f, 0xe7, 0x30, 0x00,
            225, 3, 880, 840, 6, 4, 40, [2147, 4392, 4392, 4392], [109163946, 109163946, 109163946, 109163946],
            0x99, 663552,
            "4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4",
            "7EA876D646AE9AC0DC26B5DADE35C8CA70498AAEF0464DB2247D0AFBE823D62D",
            "9B9C4AC554078716A5E6A7BC3B1C82726F4987785B6AD7FF02464BA369B230B1");
        AssertReadyDevices(scripted);
        Reject(scripted with { Clock = 0 });
        Reject(scripted with { Ram0 = scripted.PortDirection, Ram1 = scripted.PortData });
        Reject(scripted with { VideoCounter = scripted.VideoCounterBase });
        Reject(scripted with { MatrixIndex = 0 });
        Reject(scripted with { MatrixIndex = 39 });
        Reject(scripted with { TimerPipelines = [4392, 2147, 4392, 4392] });
        Reject(scripted with { TimerClocks = [109163946, 109163946, 109163946, 0] });
        Reject(scripted with { SidBusValue = 0 });
        Reject(scripted with { SidBusLifetime = 663551 });
        Reject(scripted with { ColorRamHash = string.Empty });
        Reject(scripted with { VideoBufferHash = scripted.ColorBufferHash });

        static void Reject(ReadyDevices wrong) => Assert.ThrowsAny<XunitException>(() => AssertReadyDevices(wrong));
    }

    /// <summary>
    /// Use case: Mock rejects wrong ready normalization or preconditions.
    /// Acceptance:
    /// 2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Pin the normalizer and
    /// precondition assertions against the original READY fixture receipt.
    /// </summary>
    [Fact]
    public void Mock_rejects_wrong_ready_normalization_or_preconditions()
    {
        var original = new ReadyInput(OriginalReadyHash, NormalizedReadyHash, 1, 1);
        AssertReadyInput(original);
        Reject(original with { OriginalHash = NormalizedReadyHash });
        Reject(original with { NativeHash = OriginalReadyHash });
        Reject(original with { ViciiModel = 0 });
        Reject(original with { DriveNoneMask = 2 });
        Reject(original with { DriveNoneMask = 0 });

        static void Reject(ReadyInput wrong) => Assert.ThrowsAny<XunitException>(() => AssertReadyInput(wrong));
    }

    /// <summary>2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Check provenance and the exact native precondition.</summary>
    private static void AssertReadyInput(ReadyInput actual)
    {
        Assert.Equal(OriginalReadyHash, actual.OriginalHash);
        Assert.Equal(NormalizedReadyHash, actual.NativeHash);
        Assert.Equal((byte)1, actual.ViciiModel);
        Assert.Equal(1U, actual.DriveNoneMask);
    }

    /// <summary>
    /// Use case: Native resume projects the saved ready boundary.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
    /// Read the pinned checkpoint through the real managed factory and
    /// P/Invoke state projector in an isolated test process.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_projects_the_saved_ready_boundary()
    {
        string snapshot = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] original = await File.ReadAllBytesAsync(snapshot, TestContext.Current.CancellationToken);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var envelopeRules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 3, 3)])]);
        var prepared = reader.Prepare(original, envelopeRules);
        AssertReadyInput(new ReadyInput(Hash(original), Hash(prepared.Bytes.AsSpan()), prepared.ViciiModel,
            prepared.DriveNoneMask));

        var board = CreateReadyBoard();
        var session = new EmulatorRuntimeSession("c64-ready", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var starting = transaction.Begin(session);
        var checkpoint = await reader.ReadReadyAsync(prepared, ViceMachineModel.C64CPal, TestContext.Current.CancellationToken);
        Assert.Equal(OriginalReadyHash, Hash(await File.ReadAllBytesAsync(snapshot, TestContext.Current.CancellationToken)));

        var cpu = checkpoint.Cpu;
        var pipeline = checkpoint.Port;
        var devices = Assert.IsType<C64NativeSnapshotDevices>(checkpoint.Continuation);
        var video = devices.Video;
        AssertReadyDevices(new ReadyDevices(pipeline.Clk, cpu.PC, pipeline.PportDir, pipeline.PportData,
            checkpoint.PhysicalRam[0], checkpoint.PhysicalRam[1], video.RasterLine, video.RasterCycle, video.VideoCounter,
            video.VideoCounterBase, video.RowCounter, video.PrefetchCycles, video.MatrixIndex, devices.CiaTimerPipelines.ToArray(),
            devices.CiaTimerClocks.ToArray(), devices.SidBusValue, devices.SidBusLifetime, Hash(devices.ColorRam.AsSpan()),
            Hash(video.VideoBuffer.AsSpan()), Hash(video.ColorBuffer.AsSpan())));
        Assert.Equal(0, cpu.Cycle);
        Assert.Equal(((byte)0xc2, (byte)2, (byte)0, (byte)0xfa, (byte)0xa0), (cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P));
        Assert.Equal(0xcdU, pipeline.LastOpcodeInfo);
        VerifyManagedReadyContinuation(transaction, starting, checkpoint, TestContext.Current.CancellationToken);

        static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02/ac-c64-vic-matrix-cursor-restore and TEST-VICE-001 ac-04.
    /// Apply the native continuation to a managed board, then compare all
    /// 200,000 half-cycle observations starting at the first resumed gate.
    /// </summary>
    private void VerifyManagedReadyContinuation(NativeSnapshotRestoreTransaction transaction,
        NativeSnapshotRestoreTransaction.Context starting, C64ViceSnapshotStateBridge.State checkpoint, CancellationToken cancellationToken)
    {
        var board = starting.Session.Machine;
        transaction.Commit(starting, CaptureInitialBoard, () => C64ViceSnapshotStateBridge.Apply(board, checkpoint), cancellationToken);
        Assert.Equal(starting.Generation + 1, starting.Session.SnapshotMutationGeneration);
        CompareReadyTrace(board);
        output.WriteLine("Registered session committed generation {0}.", starting.Session.SnapshotMutationGeneration);

        // 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback.
        // Reuse the staged clock already in the runtime image.
        Action CaptureInitialBoard() => new C64NativeSnapshotRollback(board).Restore;
    }

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Apply the same 200,000-record comparison to either restore entry point.</summary>
    private void CompareReadyTrace(IMachine board)
    {
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        Assert.Equal((byte)40, vic.CaptureSnapshotState().VideoMatrixLineIndex);

        CompareReadyWindow(board, RequiredEnvironmentPath("VICESHARP_C64_READY_TRACE"),
            "D1597DB8ADFE1803A42161E970B812A89EF3018509CE103F47534A19A2EA72C8", 109163947);
        output.WriteLine("Original VSF SHA-256 {0}. Normalized VSF SHA-256 {1}.", OriginalReadyHash, NormalizedReadyHash);
    }

    /// <summary>2026-11-27, TEST-SNP-002 and TEST-VICE-001 ac-04. Reuse the strict 200000-record comparison for both VIC-II variants.</summary>
    private void CompareReadyWindow(IMachine board, string oracle, string traceHash, ulong firstGate)
    {
        const int clocks = 100000;
        using var bytes = File.OpenRead(oracle);
        Assert.Equal(traceHash, Convert.ToHexString(SHA256.HashData(bytes)));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        Assert.Equal((long)firstGate - 1, clock.TotalCycles);
        var difference = LockstepValidator.CompareC64ExactObserverTrace(ObserveManagedBoard(board, clock, vic, clocks),
            File.ReadLines(oracle), 2 * clocks, firstGate, waitForResume: true);
        Assert.True(difference is null, difference?.ToString());
        output.WriteLine("READY matched {0} clocks and {1} half-cycle records beginning at gate {2}.",
            clocks, 2 * clocks, firstGate);
    }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. Configure the clocked C64 with the pinned ROM data.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Select the guest's virtual IEC trap device when needed.
    /// </summary>
    internal static IMachine CreateReadyBoard(int? expansionCartridge = null, string profileId = "c64c", ushort trapDriveMask = 0)
    {
        string romRoot = RequiredEnvironmentPath("VICESHARP_ROM_PATH");
        var profile = C64MachineProfiles.Resolve(profileId);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        return new ArchitectureBuilder(new RomProvider(romRoot)).Build(new C64Descriptor(profile with
        {
            CoreDefinition = core with
            {
                UseStagedCpu = true,
                UsePackedInstructionFetch = false,
                StartupRandomSeed = 1,
                ExpansionCartridgeSelector = expansionCartridge,
                RomTrapDriveMask = trapDriveMask
            }
        }));
    }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. Capture the typed CPU transfer and board lines on every clock.
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume. Read the pending bits from the clock.
    /// </summary>
    internal static IEnumerable<C64ObserverRecord> ObserveManagedBoard(IMachine board, SystemClock clock, Mos6569 vic, int clocks)
    {
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var previous = execution.TransferObserver;
        Mos6502.BusCycleTransfer? transfer = null;
        execution.TransferObserver = observation =>
        {
            Assert.Null(transfer);
            transfer = observation;
        };
        try
        {
            for (int index = 0; index < clocks; index++)
            {
                transfer = null;
                clock.Step();
                var irq = clock.CaptureStagedInterruptClocks();
                byte interruptMask = clock.CaptureStagedInterruptMask();
                bool ba = !vic.NativeBaLow;
                bool aec = ba || vic.PrefetchCycles > 0;
                ulong completed = (ulong)clock.TotalCycles;
                var access = transfer?.Access switch
                {
                    Mos6502.BusCycleAccess.Read => C64ObserverAccess.Read,
                    Mos6502.BusCycleAccess.Write => C64ObserverAccess.Write,
                    Mos6502.BusCycleAccess.DummyRead => C64ObserverAccess.DummyRead,
                    Mos6502.BusCycleAccess.DummyWrite => C64ObserverAccess.DummyWrite,
                    _ => C64ObserverAccess.Idle
                };
                yield return new(2L * index, ClockPhase.Phi1, false, ba, C64ObserverAccess.Idle,
                    0, vic.LastReadPhi1, interruptMask, irq.HeldRead, completed);
                yield return new(2L * index + 1, ClockPhase.Phi2, aec, ba, access,
                    transfer?.Address ?? 0, transfer?.Data, interruptMask, irq.HeldRead, completed);
            }
        }
        finally
        {
            execution.TransferObserver = previous;
        }
    }

    /// <summary>2026-11-26, TEST-VICE-001 ac-04. Missing real READY evidence fails the integration case.</summary>
    private static string RequiredEnvironmentPath(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value
            : throw new InvalidOperationException($"Set {name} for the native READY integration.");

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Compare with the pinned debugger READY receipt.</summary>
    private static void AssertReadyDevices(ReadyDevices actual)
    {
        Assert.Equal((109163946UL, (ushort)0x5769), (actual.Clock, actual.Pc));
        Assert.Equal(((byte)0x2f, (byte)0xe7, (byte)0x30, (byte)0), (actual.PortDirection, actual.PortData, actual.Ram0, actual.Ram1));
        Assert.Equal(((ushort)225, (byte)3, (ushort)880, (ushort)840, (byte)6, (byte)4),
            (actual.RasterLine, actual.RasterCycle, actual.VideoCounter, actual.VideoCounterBase, actual.RowCounter, actual.PrefetchCycles));
        Assert.Equal((byte)40, actual.MatrixIndex);
        Assert.Equal<ushort>([2147, 4392, 4392, 4392], actual.TimerPipelines);
        Assert.Equal<ulong>([109163946, 109163946, 109163946, 109163946], actual.TimerClocks);
        Assert.Equal(((byte)0x99, 663552U), (actual.SidBusValue, actual.SidBusLifetime));
        Assert.Equal("4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4", actual.ColorRamHash);
        Assert.Equal("7EA876D646AE9AC0DC26B5DADE35C8CA70498AAEF0464DB2247D0AFBE823D62D", actual.VideoBufferHash);
        Assert.Equal("9B9C4AC554078716A5E6A7BC3B1C82726F4987785B6AD7FF02464BA369B230B1", actual.ColorBufferHash);
    }
}
