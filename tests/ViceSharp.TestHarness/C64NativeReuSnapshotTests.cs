using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Peripherals.C64;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary.
/// Verify the loaded 1764 state at the production native snapshot boundary.
/// </summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeReuSnapshotTests
{
    private const string ActiveHash = "4C1964D281B240213C0BFF09CF14BA664BC398600F238888114FEDEFC53F5DDB";
    private const string IrqHash = "5B3E7BF783B8B65699CBACA21FD4409F268E3D09F470E26DB6263779F9D71D55";
    private const string RamHash = "3F3DE0E4609BE9F22AEA36BFFA9AFB2D3601482DB4032BDD53BA9F126326BD9A";

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Snapshot and reopened lease observations.</summary>
    private sealed record Observation(int Length, string Hash, byte[] Registers, byte FloatingBus, bool Irq,
        bool ClockUnchanged, bool RepeatSame, bool AbsentAfterActive);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply. Readback and one DMA from the live session.</summary>
    private sealed record ManagedResult(ulong Generation, string Hash, byte Status, bool RecPending,
        bool SyntheticEdge, bool OtherIrqAfterAck, bool DormantRequestTriggered, byte ReloadedHostHigh,
        byte FirstFetch, byte SecondFetch, bool AbsentDetached, bool AbsentIrq);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-preflight. Rejection before changes to representative board state.</summary>
    private sealed record Rejection(string Code, bool ClockUnchanged, bool RamUnchanged, bool RecUnchanged);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-reu-restore. Observe a public commit at the exact saved clock.</summary>
    private sealed record PublicRestore(RpcStatusCode Code, long? ReportedClock, long BoardClock, ulong Generation);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-reu-restore. Observe rejection before any live mutation.</summary>
    private sealed record PublicRejection(RpcStatusCode Code, bool HasStatus, bool ClockUnchanged, bool RamUnchanged,
        bool RecUnchanged, ulong Generation);

    /// <summary>2026-11-27, ac-c64-native-public-reu-restore. Check public response and generation alongside the board clock.</summary>
    private static void AssertPublicRestore(long expectedClock, PublicRestore actual) =>
        Assert.Equal(new PublicRestore(RpcStatusCode.Ok, expectedClock, expectedClock, 1), actual);

    /// <summary>2026-11-27, ac-c64-native-public-reu-restore. Unsupported cartridges and wiring leave the live session intact.</summary>
    private static void AssertPublicRejection(PublicRejection actual) =>
        Assert.Equal(new PublicRejection(RpcStatusCode.Unavailable, false, true, true, true, 0), actual);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock public restore detects wrong reu commit and rejection.2026-11-27, ac-c64-native-public-reu-restore. Make wrong clocks, status and live mutations fail the asserted test.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_public_restore_detects_wrong_reu_commit_and_rejection()
    {
        foreach (long clock in new long[] { 6, 9, 109163946 })
        {
            var restored = new PublicRestore(RpcStatusCode.Ok, clock, clock, 1);
            AssertPublicRestore(clock, restored);
            Assert.Throws<EqualException>(() => AssertPublicRestore(clock, restored with { Code = RpcStatusCode.Unavailable }));
            Assert.Throws<EqualException>(() => AssertPublicRestore(clock, restored with { ReportedClock = null }));
            Assert.Throws<EqualException>(() => AssertPublicRestore(clock, restored with { BoardClock = clock + 1 }));
            Assert.Throws<EqualException>(() => AssertPublicRestore(clock, restored with { Generation = 0 }));
            Assert.Throws<EqualException>(() => AssertPublicRestore(clock, restored with { Generation = 2 }));
        }

        var rejected = new PublicRejection(RpcStatusCode.Unavailable, false, true, true, true, 0);
        AssertPublicRejection(rejected);
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { Code = RpcStatusCode.Ok }));
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { HasStatus = true }));
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { ClockUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { RamUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { RecUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertPublicRejection(rejected with { Generation = 1 }));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Expected register values from the stock monitor input and REC masks.</summary>
    private static void AssertExport(Observation actual, bool savedIrq = false)
    {
        Assert.Equal(262144, actual.Length);
        Assert.Equal(RamHash, actual.Hash);
        // Stock reload ignores the saved status byte ($D0 on the IRQ fixture)
        // but restores the pending REC source from its high bit.
        byte[] registers = savedIrq
            ? [0x10, 0x11, 0x35, 0x12, 0x57, 0x78, 0xfa, 0x01, 0x00, 0xdf, 0x3f]
            : [0x10, 0x10, 0x34, 0x12, 0x56, 0x78, 0xfa, 0x9a, 0x00, 0x5f, 0xff];
        Assert.Equal<byte>(registers, actual.Registers);
        Assert.Equal(0xff, actual.FloatingBus);
        Assert.Equal(savedIrq, actual.Irq);
        Assert.True(actual.ClockUnchanged);
        Assert.True(actual.RepeatSame);
        Assert.True(actual.AbsentAfterActive);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply. Seeded bytes from bank 2 offsets $7856 and $7857.</summary>
    private static void AssertManaged(ManagedResult actual, bool savedIrq) =>
        Assert.Equal(new ManagedResult(1, RamHash, 0x10, savedIrq, false, true, false, 0x12,
            savedIrq ? (byte)0x3f : (byte)0x32, savedIrq ? (byte)0x4c : (byte)0x3f, true, false), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-preflight. Require validation failure before changing the board.</summary>
    private static void AssertRejection(Rejection actual) =>
        Assert.Equal(new Rejection("ManagedValidationFailed", true, true, true), actual);

    /// <summary>
    /// Use case: Mock apply rejects the wrong state and side effects.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply and ac-c64-native-reu-preflight. Reject false resumed success.
    /// </summary>
    [Fact]
    public void Mock_apply_rejects_the_wrong_state_and_side_effects()
    {
        var saved = new ManagedResult(1, RamHash, 0x10, true, false, true, false, 0x12, 0x3f, 0x4c, true, false);
        AssertManaged(saved, savedIrq: true);
        AssertManaged(saved with { RecPending = false, FirstFetch = 0x32, SecondFetch = 0x3f }, savedIrq: false);
        foreach (var wrong in new[]
        {
            saved with { Generation = 0 },
            saved with { Hash = string.Empty },
            saved with { Status = 0xd0 },
            saved with { RecPending = false },
            saved with { SyntheticEdge = true },
            saved with { OtherIrqAfterAck = false },
            saved with { DormantRequestTriggered = true },
            saved with { ReloadedHostHigh = 0 },
            saved with { FirstFetch = 0x32 },
            saved with { SecondFetch = 0x3f },
            saved with { AbsentDetached = false },
            saved with { AbsentIrq = true }
        })
            Assert.Throws<EqualException>(() => AssertManaged(wrong, savedIrq: true));

        var rejected = new Rejection("ManagedValidationFailed", true, true, true);
        AssertRejection(rejected);
        Assert.Throws<EqualException>(() => AssertRejection(rejected with { Code = "ManagedApplyFailed" }));
        Assert.Throws<EqualException>(() => AssertRejection(rejected with { ClockUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertRejection(rejected with { RamUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertRejection(rejected with { RecUnchanged = false }));
    }

    /// <summary>
    /// Use case: Mock export rejects unowned or mutated state.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Reject truncation, register corruption and stale lease output.
    /// </summary>
    [Fact]
    public void Mock_export_rejects_unowned_or_mutated_state()
    {
        var saved = new Observation(262144, RamHash,
            [0x10, 0x10, 0x34, 0x12, 0x56, 0x78, 0xfa, 0x9a, 0x00, 0x5f, 0xff],
            0xff, false, true, true, true);
        AssertExport(saved);
        var wrongRegisters = (byte[])saved.Registers.Clone();
        wrongRegisters[6] = 0x02;
        foreach (var wrong in new[]
        {
            saved with { Length = 131072 },
            saved with { Hash = string.Empty },
            saved with { Registers = wrongRegisters },
            saved with { FloatingBus = 0 },
            saved with { Irq = true },
            saved with { ClockUnchanged = false },
            saved with { RepeatSame = false },
            saved with { AbsentAfterActive = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertExport(wrong));

        var pending = saved with
        {
            Irq = true,
            Registers = [0x10, 0x11, 0x35, 0x12, 0x57, 0x78, 0xfa, 0x01, 0x00, 0xdf, 0x3f]
        };
        AssertExport(pending, savedIrq: true);
        Assert.ThrowsAny<XunitException>(() => AssertExport(pending with { Irq = false }, savedIrq: true));
        var fileStatus = (byte[])pending.Registers.Clone();
        fileStatus[0] = 0xd0;
        Assert.ThrowsAny<XunitException>(() => AssertExport(pending with { Registers = fileStatus }, savedIrq: true));
    }

    /// <summary>
    /// Use case: Native resume exports the saved 1764.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary.
    /// Export twice through the real C64SC ABI, then load READY without the 1764.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_exports_the_saved_1764(bool savedIrq)
    {
        string variable = savedIrq ? "VICESHARP_C64_REU_IRQ_VSF" : "VICESHARP_C64_REU_VSF";
        string path = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned active REU fixture.");
        string expectedHash = savedIrq ? IrqHash : ActiveHash;
        var cancellation = TestContext.Current.CancellationToken;
        byte[] original = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(expectedHash, Hash(original));
        var factory = new ViceNativeFactory();
        var reader = new C64ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var activeRules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("REU1764", true, [new(0, 0, 0)])]);
        var prepared = reader.Prepare(original, activeRules);
        Assert.Equal(expectedHash, Hash(prepared.Bytes.AsSpan()));
        // The four modules keep has_tde=1 even though their saved
        // drive types are NONE. The reader installs those types itself.
        Assert.Equal(0U, prepared.DriveNoneMask);
        C64NativeReuContinuation state;
        C64ViceSnapshotStateBridge.State captured;
        bool clockUnchanged;
        bool repeatSame;
        await using (var lease = await factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64CPal,
            TimeSpan.FromSeconds(10), cancellation))
        {
            var runtime = Assert.IsAssignableFrom<IC64NativeSnapshotRuntime>(lease.Native);
            runtime.PrepareSnapshot(prepared.ViciiModel, prepared.DriveNoneMask);
            Assert.Equal(0, lease.Native.ReadSnapshot(path));
            ulong clock = lease.Native.GetCpuPipelineState().Clk;
            captured = C64ViceSnapshotStateBridge.CaptureReadyContinuation(lease.Native);
            state = Assert.IsType<C64NativeReuContinuation>(captured.Continuation!.Reu);
            var repeated = Assert.IsType<C64NativeReuContinuation>(runtime.ReadSnapshotDevices().Reu);
            repeatSame = state.Registers.AsSpan().SequenceEqual(repeated.Registers.AsSpan())
                && state.Ram.AsSpan().SequenceEqual(repeated.Ram.AsSpan()) &&
                state.FloatingBus == repeated.FloatingBus && state.IrqAsserted == repeated.IrqAsserted;
            clockUnchanged = clock == lease.Native.GetCpuPipelineState().Clk;
        }

        var noReuPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        var noReuRules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 3, 3)])]);
        byte[] readyBytes = await File.ReadAllBytesAsync(noReuPath, cancellation);
        var noReuInput = reader.Prepare(readyBytes, noReuRules);
        var absent = await reader.ReadReadyAsync(noReuInput, ViceMachineModel.C64CPal, cancellation);
        AssertExport(new Observation(state.Ram.Length, Hash(state.Ram.AsSpan()), state.Registers.ToArray(),
            state.FloatingBus, state.IrqAsserted, clockUnchanged, repeatSame, absent.Continuation!.Reu is null), savedIrq);
        Assert.Equal(expectedHash, Hash(await File.ReadAllBytesAsync(path, cancellation)));
        await VerifyManagedApply(captured, original, readyBytes, prepared.Envelope, savedIrq, cancellation);

        static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexString(SHA256.HashData(data));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply/ac-c64-native-reu-preflight. Check the actual registered board and clocked FETCH.
    /// 2026-11-27, ac-c64-native-public-reu-restore. Apply both native snapshots through the normal service.
    /// </summary>
    /// <param name="active">The existing active input.</param>
    /// <param name="activeBytes">The existing activeBytes input.</param>
    /// <param name="readyBytes">The existing readyBytes input.</param>
    /// <param name="envelope">The existing envelope input.</param>
    /// <param name="savedIrq">The existing savedIrq input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task VerifyManagedApply(C64ViceSnapshotStateBridge.State active, byte[] activeBytes, byte[] readyBytes,
        ViceSnapshotEnvelope envelope, bool savedIrq, CancellationToken cancellation)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(C64PeripheralCatalog.Reu1764.Selector);
        var reu = Assert.Single(board.Devices.GetAll<Reu1764Controller>());
        var cia = Assert.IsAssignableFrom<IInterruptSource>(board.Devices.GetByRole(DeviceRole.Cia1));
        var irq = Assert.IsType<InterruptLine>(Assert.Single(reu.ConnectedLines));
        BanachArmPreRestoreReu(board);
        var devices = active.Continuation!;
        var invalid = active with { Continuation = devices with { Reu = devices.Reu! with { Ram = ImmutableArray<byte>.Empty } } };
        VerifyRejected(board, reu, invalid);
        VerifyRejected(C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(), null, active);
        var (session, snapshots, bareSession) = BanachCreateReuSessions(board);
        await VerifyPublicRejection(snapshots, bareSession, activeBytes, cancellation).ConfigureAwait(true);
        await BanachVerifyReuPreflightAsync(envelope, activeBytes, snapshots, session, cancellation).ConfigureAwait(true);
        AssertPublicRestore(savedIrq ? 9 : 6, await Restore(activeBytes).ConfigureAwait(true));
        ulong generation = session.SnapshotMutationGeneration;
        var loaded = reu.CaptureCheckpoint();
        Assert.True(reu.IsAttached);
        Assert.Equal(devices.Reu!.FloatingBus, loaded.Dma.FloatingBus);
        var bus = board.Bus;
        for (int index = 0; index < devices.Reu.Registers.Length; index++)
            Assert.Equal(devices.Reu.Registers[index], bus.Peek((ushort)(0xdf00 + index)));
        string hash = Convert.ToHexString(SHA256.HashData(loaded.Ram.AsSpan()));
        bool recPending = irq.CaptureSources().Contains(reu.Id.Value);
        bool syntheticEdge = irq.PendingRisingEdge;
        if (savedIrq)
        {
            var timing = Assert.IsType<SystemClock>(board.Clock).CaptureStagedInterruptClocks();
            long? sourceClock = active.Port.IrqClk <= long.MaxValue ? (long)active.Port.IrqClk : null;
            Assert.Equal(sourceClock, timing.IrqAssertClock);
            Assert.Equal((uint)active.Port.IrqDelayCycles, timing.IrqDelay);
            Assert.Equal((active.Port.GlobalPendingInt & (1u << 6)) != 0, timing.IrqPending);
        }
        var (status, otherIrq, staleTriggered, hostShadow, first, second) = BanachExerciseRestoredReu(irq, cia, board, reu, bus);

        bus.Write(0xdf09, 0xc0);
        Assert.Contains(reu.Id.Value, irq.CaptureSources());
        bus.Write(0xdf01, 0x90);
        Assert.True(reu.Requested);
        AssertPublicRestore(109163946, await Restore(readyBytes).ConfigureAwait(true));
        Assert.Equal(2UL, session.SnapshotMutationGeneration);
        Assert.False(reu.Requested);
        AssertManaged(new ManagedResult(generation, hash, status, recPending, syntheticEdge, otherIrq,
            staleTriggered, hostShadow, first, second, !reu.IsAttached, irq.CaptureSources().Contains(reu.Id.Value)), savedIrq);

        Task<PublicRestore> Restore(byte[] snapshot) => BanachRestorePublicReuAsync(snapshot, session, snapshots, cancellation, board);
    }

    /// <summary>2026-11-27, ac-c64-native-public-reu-restore. Submit the raw fixture to the registered snapshot service.</summary>
    private static ValueTask<RestoreSnapshotResponse> RestorePublicAsync(ISnapshotService service,
        EmulatorRuntimeSession session, byte[] snapshot, CancellationToken cancellation) =>
        service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, snapshot)), cancellation);

    /// <summary>2026-11-27, ac-c64-native-public-reu-restore. Observe the same board across rejected public inputs.</summary>
    /// <param name="service">The existing service input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="snapshot">The existing snapshot input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task VerifyPublicRejection(ISnapshotService service, EmulatorRuntimeSession session,
        byte[] snapshot, CancellationToken cancellation)
    {
        var board = session.Machine;
        var reu = board.Devices.GetAll<Reu1764Controller>().SingleOrDefault();
        var saved = reu?.CaptureCheckpoint();
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var bytes = ram.Span.ToArray();
        long clock = board.Clock.TotalCycles;
        ulong generation = session.SnapshotMutationGeneration;
        var response = await RestorePublicAsync(service, session, snapshot, cancellation).ConfigureAwait(true);
        AssertPublicRejection(new PublicRejection(response.Status.Code, response.EmulatorStatus is not null,
            clock == board.Clock.TotalCycles, bytes.AsSpan().SequenceEqual(ram.Span),
            RecUnchanged(saved, reu?.CaptureCheckpoint()), session.SnapshotMutationGeneration - generation));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-preflight. Verify early rejection leaves both machines intact.</summary>
    private static void VerifyRejected(IMachine board, Reu1764Controller? reu, C64ViceSnapshotStateBridge.State state)
    {
        var saved = reu?.CaptureCheckpoint();
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var bytes = ram.Span.ToArray();
        long clock = board.Clock.TotalCycles;
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() => C64ViceSnapshotStateBridge.Apply(board, state));
        AssertRejection(new Rejection(error.Code.ToString(), clock == board.Clock.TotalCycles,
            bytes.AsSpan().SequenceEqual(ram.Span), RecUnchanged(saved, reu?.CaptureCheckpoint())));
    }

    /// <summary>2026-11-27, ac-c64-native-public-reu-restore. Compare active REC state across the direct and public rejection checks.</summary>
    private static bool RecUnchanged(Reu1764Controller.Checkpoint? saved, Reu1764Controller.Checkpoint? later) =>
        saved is null ? later is null : later is not null &&
            saved.Armed == later.Armed && saved.IsAttached == later.IsAttached &&
            saved.Ram.AsSpan().SequenceEqual(later.Ram.AsSpan()) &&
            saved.Registers.Values.AsSpan().SequenceEqual(later.Registers.Values.AsSpan());

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="envelope">The existing envelope input.</param>
    /// <param name="activeBytes">The existing activeBytes input.</param>
    /// <param name="snapshots">The existing snapshots input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task BanachVerifyReuPreflightAsync(ViceSnapshotEnvelope envelope, byte[] activeBytes, ISnapshotService snapshots, EmulatorRuntimeSession session, CancellationToken cancellation) {

        // The pinned C64CART 0.1 ends its single four-byte cartridge ID list after the global state.
        var cart = envelope.Modules.Single(module => string.Equals(module.Name, "C64CART", global::System.StringComparison.Ordinal));
        Assert.Equal(88, cart.Length);
        var idOffset = cart.Offset + cart.Length - sizeof(int);
        Assert.Equal(-105, BinaryPrimitives.ReadInt32LittleEndian(activeBytes.AsSpan(idOffset)));
        var unsupported = activeBytes.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(unsupported.AsSpan(idOffset), -104);
        await VerifyPublicRejection(snapshots, session, unsupported, cancellation).ConfigureAwait(true);
        var recModule = envelope.Modules.Single(module => string.Equals(module.Name, "REU1764", global::System.StringComparison.Ordinal));
        byte[] withoutRec = [.. activeBytes.AsSpan(0, recModule.Offset), .. activeBytes.AsSpan(recModule.Offset + recModule.Length)];
        await VerifyPublicRejection(snapshots, session, withoutRec, cancellation).ConfigureAwait(true);
        byte[] wrongCapacity = [.. activeBytes];
        var sizeOffset = recModule.Offset + 22;
        Assert.Equal(256u, BinaryPrimitives.ReadUInt32LittleEndian(activeBytes.AsSpan(sizeOffset)));
        BinaryPrimitives.WriteUInt32LittleEndian(wrongCapacity.AsSpan(sizeOffset), 512);
        await VerifyPublicRejection(snapshots, session, wrongCapacity, cancellation).ConfigureAwait(true);

    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="cia">The existing cia input.</param>
    /// <param name="board">The existing board input.</param>
    /// <param name="reu">The existing reu input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static (byte status, bool otherIrq, bool staleTriggered, byte hostShadow, byte first, byte second) BanachExerciseRestoredReu(InterruptLine irq, IInterruptSource cia, IMachine board, Reu1764Controller reu, IBus bus) {
        irq.Assert(cia, board.Clock.TotalCycles);
        byte status = bus.Read(0xdf00);
        bool otherIrq = irq.CaptureSources().SequenceEqual(new[] { cia.SourceId.Value });
        irq.Release(cia, board.Clock.TotalCycles);
        bool staleTriggered = reu.TriggerFromCpuWrite();
        bus.Write(0xdf02, 0x77);
        byte hostShadow = bus.Peek(0xdf03);

        bus.Write(0x3022, 0);
        bus.Write(0x3023, 0);
        bus.Write(0xdf02, 0x22);
        bus.Write(0xdf03, 0x30);
        bus.Write(0xdf07, 2);
        bus.Write(0xdf08, 0);
        bus.Write(0xdf0a, 0);
        bus.Write(0xdf01, 0x91);
        for (int cycle = 0; cycle < 64 && (reu.Requested || reu.Phase != Reu1764DmaPhase.Inactive || reu.CompletionPending); cycle++)
            board.Clock.Step();
        Assert.False(reu.CompletionPending);
        byte first = bus.Peek(0x3022);
        byte second = bus.Peek(0x3023);

        return (status, otherIrq, staleTriggered, hostShadow, first, second);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="board">The existing board input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachArmPreRestoreReu(IMachine board) {
        board.Bus.Write(0, 7);
        board.Bus.Write(1, 0x37);
        board.Bus.Write(0xdf01, 0x80); // Arm a command that a native load must discard.

    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="board">The existing board input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static (EmulatorRuntimeSession session, ISnapshotService snapshots, EmulatorRuntimeSession bareSession) BanachCreateReuSessions(IMachine board) {

        var session = new EmulatorRuntimeSession("c64-native-reu", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService snapshots = new SnapshotServiceHost(registry);
        var bareBoard = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var bareSession = new EmulatorRuntimeSession("c64-native-no-reu", bareBoard.Architecture, bareBoard);
        registry.Add(bareSession);

        return (session, snapshots, bareSession);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="snapshot">The existing snapshot input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="snapshots">The existing snapshots input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <param name="board">The existing board input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-public-reu-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task<PublicRestore> BanachRestorePublicReuAsync(byte[] snapshot, EmulatorRuntimeSession session, ISnapshotService snapshots, CancellationToken cancellation, IMachine board) {

            var before = session.SnapshotMutationGeneration;
            var result = await RestorePublicAsync(snapshots, session, snapshot, cancellation).ConfigureAwait(true);
            return new PublicRestore(result.Status.Code, result.EmulatorStatus?.Cycle, board.Clock.TotalCycles,
                session.SnapshotMutationGeneration - before);
        
    }
}
