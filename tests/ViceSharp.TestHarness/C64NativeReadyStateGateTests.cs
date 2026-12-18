using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using ViceSharp.ViceCompatibility;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, FR-SNP-005 ac-03, TR-LOCKSTEP-VSF-001 ac-02 and TEST-SNP-002.
/// Observe the C64 PAL READY continuation through the public VSF restore.
/// Join the live architectural and device state to the bus gate on the same board.
/// </summary>
/// <remarks>2026-12-12, FR-CIA-002 ac-02. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64NativeReadyStateGateTests(ITestOutputHelper output)
{
    private const string PinnedRevision = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    private const string TimerProjectionHash = "DCFFADE5A858BF720E5E446F6FAA8A3F4B9B2B28F258CB0E6DCD3336FE8F56B9";
    private const int ReadyClocks = 100_000;
    private const long Mos6569ReadyClock = 2_142_506;
    private const string Mos6569ReadyFixtureHash = "04FA9D86827B91CA9C9156CB696B8054B975C8FCA65C5A6895BDB4A6214E0E28";
    private static readonly PowerPhase PalOraclePhase = new(19_704, 59_112, 3);
    private static readonly PowerContext PalOraclePower = new(7_858_284_021_217_401_579UL, PalOraclePhase, PalOraclePhase);

    /// <summary>
    /// 2026-11-28, FR-SNP-005 ac-03 and TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Use case: Compare a closing gate with non-default CIA interrupt and serial state.
    /// Acceptance: The oracle values pass and every independently changed raw field is rejected.
    /// </summary>
    [Fact]
    public void Mock_ready_continuation_rejects_each_changed_raw_field()
    {
        const long clock = 2158943;
        const ulong port = 0x37;
        var cia1 = new ReadyCiaContinuation(0x1001, 10, 0x0a50, 0xf000);
        var cia2 = new ReadyCiaContinuation(0x0220, 1, 0xa500, 4);
        CheckReadyContinuation(clock, port, cia1, cia2, port, cia1, cia2);
        Reject("PortDataRead", 0x27, cia1, cia2);
        foreach (var (name, position) in new[] { ("CIA1", true), ("CIA2", false) })
        {
            ReadyCiaContinuation original = position ? cia1 : cia2;
            RejectCia("ifr_delay", original with { IfrDelay = original.IfrDelay ^ 1 });
            RejectCia("sr_bits", original with { Bits = original.Bits ^ 1 });
            RejectCia("shifter", original with { Shifter = original.Shifter ^ 0x0100 });
            RejectCia("sdr_delay", original with { SdrDelay = original.SdrDelay ^ 0x1000 });

            void RejectCia(string field, ReadyCiaContinuation wrong) =>
                Reject($"{name}.{field}", port, position ? wrong : cia1, position ? cia2 : wrong);
        }

        void Reject(string field, ulong actualPort, ReadyCiaContinuation actual1, ReadyCiaContinuation actual2)
        {
            var exception = Assert.ThrowsAny<XunitException>(() =>
                CheckReadyContinuation(clock, port, cia1, cia2, actualPort, actual1, actual2));
            Assert.StartsWith($"READY clock {clock}, {field}:", exception.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// 2026-11-28, FR-SNP-005 ac-03 and TEST-SNP-002 ac-c64-ready-raw-continuation.
    /// Use case: Compare a CIA alarm in steady and reload stages after READY.
    /// Acceptance: Distinguish a scheduled underflow, its closing gate and a disarmed timer.
    /// </summary>
    [Fact]
    public void Mock_ready_continuation_checks_timer_alarm_in_steady_and_reload_slots()
    {
        const ulong closingGate = 2142521;
        const ulong firstGate = 2142507;
        const ushort counter = 14;
        const ushort latch = 16421;
        var steady = Mos6526.TimerPipeline.Count2 | Mos6526.TimerPipeline.Count3;
        var reload = Mos6526.TimerPipeline.Count2 | Mos6526.TimerPipeline.Load;
        CheckReadyAlarm(firstGate, "CIA1.ta", closingGate, true, counter, steady);
        CheckReadyAlarm(closingGate, "CIA1.ta", closingGate, true, latch, reload);
        CheckReadyAlarm(closingGate, "CIA1.tb", ulong.MaxValue, false, ushort.MaxValue, Mos6526.TimerPipeline.None);
        Assert.ThrowsAny<XunitException>(() => CheckReadyAlarm(firstGate, "CIA1.ta", closingGate, true, counter + 1, steady));
        Assert.ThrowsAny<XunitException>(() => CheckReadyAlarm(closingGate, "CIA1.ta", closingGate, true, latch, steady));
        Assert.ThrowsAny<XunitException>(() => CheckReadyAlarm(firstGate, "CIA1.ta", closingGate, false, counter, steady));
        Assert.ThrowsAny<XunitException>(() => CheckReadyAlarm(firstGate, "CIA1.ta", closingGate, true, counter, Mos6526.TimerPipeline.Load1));
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation and TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Use case: Load stock MAINCPU READY state while an instruction is in flight on the receiving machine.
    /// Acceptance: The saved PC supplies the first opcode fetch and the receiving instruction cannot continue.
    /// </summary>
    [Fact]
    public void Mock_ready_continuation_rejects_stale_cpu_boundary()
    {
        const ushort pc = 0xe5cf;
        var boundary = new ReadyCpuBoundary(pc, pc, true, Mos6502.CycleExecution.BodyPhase.None, false, false, false, false);
        AssertReadyCpuBoundary(pc, boundary);
        Reject(boundary with { PC = 0x0200 });
        Reject(boundary with { FetchAddress = 0x0200 });
        Reject(boundary with { OpcodePending = false });
        Reject(boundary with { Body = Mos6502.CycleExecution.BodyPhase.ModifyWriteOld });
        Reject(boundary with { InterruptInProgress = true });
        Reject(boundary with { Jammed = true });
        Reject(boundary with { StackPullPrepared = true });
        Reject(boundary with { OpcodeBoundaryPrepared = true });

        static void Reject(ReadyCpuBoundary wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertReadyCpuBoundary(pc, wrong));
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-03 and TEST-SNP-002 ac-c64-ready-raw-continuation.
    /// Use case: Compare pending INC writes after rolling back a READY restore.
    /// Acceptance: Reject duplicate, missing, reordered or altered pending writes.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mock_ready_continuation_rejects_wrong_rollback_writes(bool afterDummy)
    {
        var dummy = new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.DummyWrite, 0x0712, 0x7f);
        var final = new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Write, 0x0712, 0x80);
        AssertRmwWrites(afterDummy, afterDummy ? [final] : [dummy, final]);
        Assert.ThrowsAny<XunitException>(() => AssertRmwWrites(afterDummy, afterDummy ? [dummy, final] : [final]));
        Assert.ThrowsAny<XunitException>(() => AssertRmwWrites(afterDummy, afterDummy ? [] : [final, dummy]));
        Assert.ThrowsAny<XunitException>(() => AssertRmwWrites(afterDummy,
            afterDummy ? [final with { Data = 0x81 }] : [dummy, final with { Data = 0x81 }]));
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation and TR-LOCKSTEP-VSF-001 ac-03.
    /// Use case: Inject a failed live READY apply on either side of an INC dummy write.
    /// Acceptance: Rollback restores the original instruction phase and the exact remaining physical writes.
    /// </summary>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void PalFailedReadyRestorePreservesOriginalRmwPhase(string model, bool afterDummy)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        PreparePendingRmwWrite(board);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        if (afterDummy)
            clock.Step();
        var saved = execution.CaptureReplayState();
        Assert.Equal(afterDummy ? Mos6502.CycleExecution.BodyPhase.ModifyWriteNew :
            Mos6502.CycleExecution.BodyPhase.ModifyWriteOld, saved.Body);
        long savedClock = clock.TotalCycles;
        ushort savedPc = cpu.PC;
        var session = new EmulatorRuntimeSession($"native-ready-rollback-{model}", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(context, () => new C64NativeSnapshotRollback(board).Restore, () =>
            {
                cpu.InjectSnapshotResumeState(1, 2, 3, 0xfd, 0x26, 0xe5cf);
                ram.Span[0x0712] = 0x84;
                clock.AdoptElapsedCycles(2_142_506);
                throw new InvalidOperationException("Injected apply fault after CPU, RAM and clock mutation.");
            }, TestContext.Current.CancellationToken));

        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.Equal(context.Generation, session.SnapshotMutationGeneration);
        Assert.Equal(savedClock, clock.TotalCycles);
        Assert.Equal(savedPc, cpu.PC);
        Assert.Equal(saved, execution.CaptureReplayState());
        Assert.Equal((byte)0x7f, ram.Span[0x0712]);

        var transfers = new List<Mos6502.BusCycleTransfer>();
        var previous = execution.TransferObserver;
        execution.TransferObserver = transfers.Add;
        try
        {
            clock.Step(afterDummy ? 1 : 2);
            AssertRmwWrites(afterDummy, transfers);
            Assert.Equal((byte)0x80, ram.Span[0x0712]);
        }
        finally
        {
            execution.TransferObserver = previous;
        }
    }

    /// <summary>2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation. Preserve the physical INC write order.</summary>
    private static void AssertRmwWrites(bool afterDummy, IEnumerable<Mos6502.BusCycleTransfer> observed)
    {
        var final = new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Write, 0x0712, 0x80);
        Mos6502.BusCycleTransfer[] expected = afterDummy
            ? [final]
            : [new(Mos6502.BusCycleAccess.DummyWrite, 0x0712, 0x7f), final];
        Assert.Equal(expected, observed);
    }

    /// <summary>
    /// 2026-11-28, FR-SNP-005 ac-03 and TEST-SNP-002.
    /// Use case: Restore each pinned PAL READY fixture through the public service.
    /// Acceptance: The observed state and ordered bus records match at each closing clock for the full window.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalPublicReadyRestoreMatchesNativeStateOnEveryBusGate(string model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(
            RequiredPath("VICESHARP_C64_READY_STATE_GATES"), cancellation));
        Assert.Equal(PinnedRevision, manifest.RootElement.GetProperty("Revision").GetString());
        Assert.Equal(ReadyClocks, manifest.RootElement.GetProperty("RequestedClocks").GetInt32());
        var native = Assert.Single(manifest.RootElement.GetProperty("Cases").EnumerateArray(),
            item => global::System.String.Equals(item.GetProperty("Model").GetString(), model, global::System.StringComparison.Ordinal));
        Assert.True(native.GetProperty("Complete").GetBoolean());
        Assert.Equal(ReadyClocks, native.GetProperty("Captured").GetInt32());

        long start = native.GetProperty("FirstGate").GetInt64();
        Assert.Equal(start + ReadyClocks - 1, native.GetProperty("LastGate").GetInt64());
        bool c64 = global::System.String.Equals(model, "c64", global::System.StringComparison.Ordinal);
        string fixturePath = c64 ? RequiredPath("VICESHARP_C64_MOS6569_READY_VSF") :
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] fixture = await File.ReadAllBytesAsync(fixturePath, cancellation);
        Assert.Equal(native.GetProperty("OriginalFixtureSHA256").GetString(),
            Convert.ToHexString(SHA256.HashData(fixture)));
        string gates = ReadHashedInput(native, "StateFile", "StateSHA256");
        string stockBus = c64 ? RequiredPath("VICESHARP_C64_MOS6569_READY_TRACE") : RequiredPath("VICESHARP_C64_READY_TRACE");
        const string Mos6569BusHash = "5B6347E106A7913318A9A379ED89C1EE9C97ACC761D6DE209028F7994723B510";
        const string Mos8565BusHash = "D1597DB8ADFE1803A42161E970B812A89EF3018509CE103F47534A19A2EA72C8";
        AssertFileHash(stockBus, c64 ? Mos6569BusHash : Mos8565BusHash);

        string library = RequiredPath("VICESHARP_C64_READY_CIA_PROJECTION");
        AssertFileHash(library, TimerProjectionHash);
        var handle = NativeLibrary.Load(library);
        try
        {
            var projectTimer = Marshal.GetDelegateForFunctionPointer<ProjectTimer>(
                NativeLibrary.GetExport(handle, "phase_e_project_cia_timer"));
            var board = await RestorePublicReady(model, fixture, start - 1, cancellation, PalOraclePower,
                preparePendingWrite: true);
            AssertReadyCpuBoundary(X64ScNativeLaunch.ReadMainCpu(fixture).Pc, ObserveReadyCpuBoundary(board));

            var actual = ObserveWithStateComparison(board, gates, projectTimer);
            var mismatch = LockstepValidator.CompareC64ExactObserverTrace(actual, File.ReadLines(stockBus),
                2 * ReadyClocks, (ulong)start, waitForResume: true);
            Assert.True(mismatch is null, mismatch?.ToString());
        }
        finally
        {
            NativeLibrary.Free(handle);
        }
        output.WriteLine("{0} matched {1} READY state gates and {2} ordered half-cycle records.",
            model, ReadyClocks, 2 * ReadyClocks);
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-007 and TEST-CIA-001/ac-c64-cia-idle-ack-after-vicii-steal.
    /// Use case: Compare a scripted held-read interrupt acknowledgement.
    /// Acceptance: Reject early or missing acknowledgement, a false IRQ, and a changed reschedule base.
    /// </summary>
    [Fact]
    public void CiaIdleMockRejectsEarlyOrMissingAcknowledgementAndWrongDeadline()
    {
        var exact = ExpectedIdleWindow();
        AssertIdleWindow(exact);
        Reject(1, exact[1] with { Flags = 0 });
        Reject(1, exact[1] with { Delay = 0 });
        Reject(1, exact[1] with { Irq = true });
        Reject(exact.Length - 1, exact[^1] with { Flags = 0x80 });
        Reject(exact.Length - 1, exact[^1] with { IdleAlarm = 2_182_523 });
        Reject(exact.Length - 1, exact[^1] with { NextIfr = 2_177_524 });

        static void Reject(int row, CiaIdleGate wrong)
        {
            var actual = ExpectedIdleWindow();
            actual[row] = wrong;
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertIdleWindow(actual));
        }
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-007 and TEST-CIA-001/ac-c64-cia-idle-ack-after-vicii-steal.
    /// Use case: Resume the pinned MOS6569 READY fixture and cross its held-read window.
    /// Acceptance: The real CIA retains the interrupt latch through the hold and uses the original idle deadline.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalReadyCiaIdleAcknowledgementWaitsForTheVicIiHoldToEnd()
    {
        const long FirstGate = 2_177_506;
        var cancellation = TestContext.Current.CancellationToken;
        var board = await RestorePinnedMos6569Ready(PalOraclePower, cancellation);
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        clock.Step(FirstGate - Mos6569ReadyClock - 1);
        var actual = new CiaIdleGate[19];
        for (int index = 0; index < actual.Length; index++)
        {
            clock.Step();
            var irq = cia.CaptureIrqPipeline();
            actual[index] = new(clock.TotalCycles, irq.Flags, Mos6569ReadyClock + irq.NextClock,
                Mos6569ReadyClock + irq.IdleAlarm, irq.Delay, irq.LineAsserted);
        }
        AssertIdleWindow(actual);
    }

    /// <summary>
    /// 2026-11-28, TR-DET-001 and TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context.
    /// Use case: Compare a scripted restore result for a stock VSF.
    /// Acceptance: Reject a helper's stream or mains phase and incorrect saved power deadlines.
    /// </summary>
    [Fact]
    public void PowerContextMockRejectsHelperEntropyAndWrongSavedDeadlines()
    {
        var want = new PowerRestore(PalOraclePower, 2_147_844, 2_147_886);
        AssertPowerRestore(want, want);
        Reject(want with { Context = PalOraclePower with { Random = 573 } });
        Reject(want with { Context = PalOraclePower with { One = new PowerPhase(19_704, 0, 0) } });
        Reject(want with { Context = PalOraclePower with { Two = new PowerPhase(19_705, 59_113, 3) } });
        Reject(want with { DeadlineOne = 19_704 });
        Reject(want with { DeadlineTwo = 2_147_887 });

        void Reject(PowerRestore wrong) =>
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertPowerRestore(want, wrong));
    }

    /// <summary>
    /// 2026-11-28, TR-DET-001 and TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context.
    /// Use case: Open the same standard VSF with two valid receiving contexts.
    /// Acceptance: Each load retains its receiver's stream and mains phases and restores the file deadlines exactly.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PublicC64VsfRetainsDestinationPowerContextAndRestoresFileDeadlines()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var second = new PowerContext(PalOraclePower.Random ^ 1, new(19_706, 78_819, 4), new(19_702, 19_702, 1));
        foreach (PowerContext input in new[] { PalOraclePower, second })
        {
            var board = await RestorePinnedMos6569Ready(input, cancellation);
            AssertPowerRestore(new(input, 2_147_844, 2_147_886), ObservePowerRestore(board));
        }
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-002 and TEST-CIA-001/ac-c64-tod-alarm-source-slot.
    /// Use case: Compare a scripted TOD source-clock callback.
    /// Acceptance: Reject an early or omitted callback, a changed deadline, false IRQ, and an extra PCG advance.
    /// </summary>
    [Fact]
    public void TodSlotMockRejectsWrongClosingGateAndPowerContinuation()
    {
        var exact = ExpectedTodSlot();
        AssertTodSlot(exact);
        Reject(1, exact[2] with { Clock = exact[1].Clock });
        Reject(2, exact[1] with { Clock = exact[2].Clock });
        Reject(2, exact[2] with { TodDeadline = exact[2].TodDeadline + 1 });
        Reject(2, exact[2] with { Random = exact[2].Random ^ 1 });
        Reject(2, exact[2] with { Irq = true });

        static void Reject(int index, TodSlotGate wrong)
        {
            var actual = ExpectedTodSlot();
            actual[index] = wrong;
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertTodSlot(actual));
        }
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-002 and TEST-CIA-001/ac-c64-tod-alarm-source-slot.
    /// Use case: Observe the TOD callback on the real restored C64.
    /// Acceptance: IFR, the mains phase, and PCG change exactly on the closing gate after the native source clock.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalReadyTodCallbackRunsBetweenItsSourceAndClosingGates()
    {
        long first = ExpectedTodSlot()[0].Clock;
        var board = await RestorePinnedMos6569Ready(PalOraclePower, TestContext.Current.CancellationToken);
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        clock.Step(first - clock.TotalCycles - 1);
        var actual = new TodSlotGate[4];
        for (int index = 0; index < actual.Length; index++)
        {
            clock.Step();
            var tod = cia.CaptureTod();
            var irq = cia.CaptureIrqPipeline();
            actual[index] = new(clock.TotalCycles, irq.Flags, Mos6569ReadyClock + irq.NextClock,
                clock.TotalCycles + tod.PowerPeriod - tod.CycleCounter, tod.PowerPulse, tod.PowerTicks,
                memory.StartupRandom!.State, irq.LineAsserted);
        }
        AssertTodSlot(actual);
    }

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-tod-alarm-source-slot. Pinned VICE READY values at the two phases.</summary>
    private static TodSlotGate[] ExpectedTodSlot() =>
    [
        new(2_226_663, 0x80, 2_224_840, 2_226_664, 7, 137_932, 16_733_630_468_351_492_586UL, false),
        new(2_226_664, 0x80, 2_224_840, 2_226_664, 7, 137_932, 16_733_630_468_351_492_586UL, false),
        new(2_226_665, 0, 2_226_665, 2_246_368, 8, 157_636, 4_249_881_491_613_543_459UL, false),
        new(2_226_666, 0, 2_226_665, 2_246_368, 8, 157_636, 4_249_881_491_613_543_459UL, false)
    ];

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-tod-alarm-source-slot. Check the actual ordered clock observations.</summary>
    private static void AssertTodSlot(TodSlotGate[] actual) => Assert.Equal(ExpectedTodSlot(), actual);

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-tod-alarm-source-slot. One observation of TOD and its subsequent IFR state.</summary>
    private readonly record struct TodSlotGate(long Clock, byte Flags, long NextIfr, long TodDeadline,
        int PowerPulse, int PowerTicks, ulong Random, bool Irq);

    /// <summary>2026-11-28, TEST-SNP-002. Verify the pinned fixture before running all MOS6569 subwindows.</summary>
    private static async Task<IMachine> RestorePinnedMos6569Ready(PowerContext power, CancellationToken cancellation)
    {
        byte[] fixture = await File.ReadAllBytesAsync(RequiredPath("VICESHARP_C64_MOS6569_READY_VSF"), cancellation).ConfigureAwait(true);
        Assert.Equal(Mos6569ReadyFixtureHash, Convert.ToHexString(SHA256.HashData(fixture)));
        return await RestorePublicReady("c64", fixture, Mos6569ReadyClock, cancellation, power).ConfigureAwait(true);
    }

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-cia-idle-ack-after-vicii-steal. Pinned VICE held-read sample.</summary>
    private static CiaIdleGate[] ExpectedIdleWindow() =>
    [
        .. Enumerable.Range(2_177_506, 18).Select(clock => new CiaIdleGate(clock, 0x80, 2_175_618, 2_177_506, 0x1001, false)),
        new(2_177_524, 0, 2_177_507, 2_182_506, 0, false)
    ];

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-cia-idle-ack-after-vicii-steal. Compare the entire callback window.</summary>
    private static void AssertIdleWindow(CiaIdleGate[] actual) => Assert.Equal(ExpectedIdleWindow(), actual);

    /// <summary>2026-11-28, TEST-CIA-001/ac-c64-cia-idle-ack-after-vicii-steal. One closed C64 clock.</summary>
    private readonly record struct CiaIdleGate(long Clock, byte Flags, long NextIfr, long IdleAlarm, int Delay, bool Irq);

    /// <summary>2026-11-28, TEST-SNP-002. Use the production public handler for the same READY inputs.</summary>
    private static async Task<IMachine> RestorePublicReady(string model, byte[] fixture, long savedClock,
        CancellationToken cancellation, PowerContext power, bool preparePendingWrite = false, Action<IMachine>? prepareReceiver = null)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        if (preparePendingWrite)
            PreparePendingRmwWrite(board);
        prepareReceiver?.Invoke(board);
        SetIncomingPower(board, power);
        var session = new EmulatorRuntimeSession($"native-ready-state-{model}", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ulong originalGeneration = session.SnapshotMutationGeneration;
        var service = new SnapshotServiceHost(registry);
        var reply = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, fixture)), cancellation).ConfigureAwait(true);
        Assert.True(reply.Status.Code == RpcStatusCode.Ok, reply.Status.Message);
        Assert.Equal(originalGeneration + 1, session.SnapshotMutationGeneration);
        Assert.Equal(savedClock, board.Clock.TotalCycles);
        return board;
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation.
    /// Put a real receiving CPU between its INC data read and its two writes before applying the stock file.
    /// </summary>
    private static void PreparePendingRmwWrite(IMachine board)
    {
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        ReadOnlySpan<byte> code = [0xee, 0x12, 0x07, 0xea];
        code.CopyTo(ram.Span[0x0200..]);
        ram.Span[0x0712] = 0x7f;
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        cpu.SetNextInstructionAddress(0x0200);
        board.Clock.Step(4);
        var before = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).CaptureReplayState();
        Assert.Equal((Mos6502.CycleExecution.BodyPhase.ModifyWriteOld, (ushort)0x0712, (byte)0x7f),
            (before.Body, before.Address, before.OperandValue));
        Assert.Equal((byte)0x7f, ram.Span[0x0712]);
    }

    /// <summary>2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation. Live execution fields at the loaded READY boundary.</summary>
    private readonly record struct ReadyCpuBoundary(ushort PC, ushort FetchAddress, bool OpcodePending,
        Mos6502.CycleExecution.BodyPhase Body, bool InterruptInProgress, bool Jammed, bool StackPullPrepared,
        bool OpcodeBoundaryPrepared);

    /// <summary>2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation. Sample the phase without stepping the receiving CPU.</summary>
    private static ReadyCpuBoundary ObserveReadyCpuBoundary(IMachine board)
    {
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var state = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).CaptureReplayState();
        return new(cpu.PC, state.Fetch.InstructionAddress, state.Fetch.IsOpcodePending, state.Body,
            state.HardwareInterrupt != Mos6502.CycleExecution.HardwareInterrupt.None, state.JammedOpcode.HasValue,
            state.StackPullPrepared, state.OpcodeBoundaryPrepared);
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// mainc64cpu.c writes the boundary registers. 6510dtvcore.c imports them inside the load trap,
    /// before declaring fresh opcode locals and calling FETCH_OPCODE.
    /// </summary>
    private static void AssertReadyCpuBoundary(ushort savedPc, ReadyCpuBoundary observed) =>
        Assert.Equal(new ReadyCpuBoundary(savedPc, savedPc, true, Mos6502.CycleExecution.BodyPhase.None,
            false, false, false, false), observed);

    /// <summary>
    /// 2026-11-28, TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context.
    /// Set only the receiving context that the stock READY loader keeps outside the VSF.
    /// The pinned context is measured on both PAL models in the seed-1 native reference.
    /// </summary>
    private static void SetIncomingPower(IMachine board, PowerContext power)
    {
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        memory.StartupRandom!.AdoptNativeState(power.Random);
        Set(DeviceRole.Cia1, power.One);
        Set(DeviceRole.Cia2, power.Two);

        void Set(DeviceRole role, PowerPhase phase)
        {
            var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(role));
            var state = cia.CaptureTod();
            cia.InjectTod(state with { PowerPeriod = phase.Period, PowerTicks = phase.Ticks, PowerPulse = phase.Pulse });
        }
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context. Observe public restore state.</summary>
    private static PowerRestore ObservePowerRestore(IMachine board)
    {
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1)).CaptureTod();
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2)).CaptureTod();
        return new(new(memory.StartupRandom!.State, Phase(cia1), Phase(cia2)),
            board.Clock.TotalCycles + cia1.PowerPeriod - cia1.CycleCounter,
            board.Clock.TotalCycles + cia2.PowerPeriod - cia2.CycleCounter);

        static PowerPhase Phase(Mos6526.TodReplayState state) => new(state.PowerPeriod, state.PowerTicks, state.PowerPulse);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context. Compare file and live fields.</summary>
    private static void AssertPowerRestore(PowerRestore expected, PowerRestore actual) => Assert.Equal(expected, actual);

    /// <summary>2026-11-28, TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context. Current mains oscillator phase.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct PowerPhase(int Period, int Ticks, int Pulse);

    /// <summary>2026-11-28, TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context. Nonserialized native power context.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct PowerContext(ulong Random, PowerPhase One, PowerPhase Two);

    /// <summary>2026-11-28, TEST-SNP-002/ac-stock-c64-vsf-retains-destination-power-context. Restore result samples.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct PowerRestore(PowerContext Context, long DeadlineOne, long DeadlineTwo);

    /// <summary>2026-11-28, TEST-SNP-002. Catch missing rows and compare state from the same tick as the bus tap.</summary>
    private static IEnumerable<C64ObserverRecord> ObserveWithStateComparison(IMachine board, string gatePath,
        ProjectTimer projectTimer)
    {
        using var rows = File.ReadLines(gatePath).GetEnumerator();
        Assert.True(rows.MoveNext());
        var columns = rows.Current.Split(',').Select((name, index) => (name, index))
            .ToDictionary(column => column.name, column => column.index, StringComparer.Ordinal);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var pla = Assert.IsType<Mos906114>(board.Devices.GetByRole(DeviceRole.Pla));
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        foreach (var bus in C64NativeSnapshotRuntimeBindingTests.ObserveManagedBoard(board, clock, vic, ReadyClocks))
        {
            if (bus.Phase == ClockPhase.Phi2)
            {
                Assert.True(rows.MoveNext(), $"Missing READY state at clock {clock.TotalCycles}.");
                string[] values = rows.Current.Split(',');
                Assert.Equal(columns.Count, values.Length);
                CompareCurrentState(columns, values, clock, cpu, execution, vic, pla, ram, cia1, cia2,
                    board.Bus.Peek(1), projectTimer);
            }
            yield return bus;
        }
        Assert.False(rows.MoveNext(), "Unexpected extra READY state gate.");
    }

    /// <summary>
    /// 2026-11-28, FR-SNP-005 ac-03 and TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Compare the live state on the closing gate, including the READY port readback and both raw CIA continuations.
    /// </summary>
    /// <param name="columns">Native trace field positions.</param>
    /// <param name="values">The current native record values.</param>
    /// <param name="clock">The resumed machine clock.</param>
    /// <param name="cpu">The resumed CPU.</param>
    /// <param name="execution">The staged CPU engine.</param>
    /// <param name="vic">The resumed VIC-II.</param>
    /// <param name="pla">The resumed processor port and memory mapper.</param>
    /// <param name="ram">The resumed RAM.</param>
    /// <param name="cia1">The first resumed CIA.</param>
    /// <param name="cia2">The second resumed CIA.</param>
    /// <param name="portDataRead">The observed processor-port readback.</param>
    /// <param name="projectTimer">The pinned native timer projection callback.</param>
    /// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore: Preserve the ordered per-record full-state comparator and shared local readers without adding delegates in the hot comparison path. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore: Preserve the ordered per-record full-state comparator and shared local readers without adding delegates in the hot comparison path.")]
    private static void CompareCurrentState(Dictionary<string, int> columns, string[] values, SystemClock clock,
        Mos6502 cpu, Mos6502.CycleExecution execution, Mos6569 vic, Mos906114 pla, IMemory ram,
        Mos6526 cia1, Mos6526 cia2, byte portDataRead, ProjectTimer projectTimer)
    {
        ulong Read(string field) => ulong.Parse(values[columns[field]], CultureInfo.InvariantCulture);
        void Check(string field, ulong actual) => CheckField(clock.TotalCycles, field, Read(field), actual);
        Check("Clock", (ulong)clock.TotalCycles);
        Check("PC", cpu.PC);
        Check("A", cpu.A);
        Check("X", cpu.X);
        Check("Y", cpu.Y);
        Check("SP", cpu.S);
        Check("P", cpu.P);
        uint opcode = execution.LastOpcode;
        if (cpu.LastOpcodeDelaysInterrupt)
            opcode |= 1U << 8;
        if (execution.LastOpcodeDisablesIrq)
            opcode |= 1U << 9;
        if (cpu.LastOpcodeEnablesIrq)
            opcode |= 1U << 10;
        Check("LastOpcode", opcode);
        Check("Interrupts", clock.CaptureStagedInterruptMask());
        var video = vic.CaptureSnapshotState();
        var rendering = vic.CaptureRendering();
        Check("RasterLine", video.RasterLine);
        Check("RasterCycle", video.InLineCycle);
        Check("VideoCounter", video.VideoCounter);
        Check("VideoCounterBase", video.VideoCounterBase);
        Check("RowCounter", video.RowCounter);
        Check("MatrixIndex", video.VideoMatrixLineIndex);
        Check("Refresh", video.RefreshCounter);
        Check("Prefetch", (ulong)rendering.PrefetchCycles);
        Check("AllowBadLines", video.AllowBadLines ? 1U : 0U);
        Check("BadLine", rendering.BadLine ? 1U : 0U);
        Check("Idle", video.IdleState ? 1U : 0U);
        Check("SpriteDma", video.SpriteDmaActiveMask);
        Check("SpriteDisplay", rendering.SpriteDisplay);
        Check("LastPhi1", vic.LastReadPhi1);
        Check("LastPhi2", vic.LastBusPhi2);
        Check("PortDirection", pla.DataDirection);
        Check("PortData", pla.DataRegister);
        Check("MapConfig", (pla.Loram ? 1U : 0U) | (pla.Hiram ? 2U : 0U) | (pla.Charen ? 4U : 0U));
        Check("Ram0", ram.Span[0]);
        Check("Ram1", ram.Span[1]);
        CheckReadyContinuation(clock.TotalCycles, Read("PortDataRead"), ReadCia("CIA1"), ReadCia("CIA2"),
            portDataRead, SampleCia(cia1), SampleCia(cia2));
        CompareCia("CIA1", cia1);
        CompareCia("CIA2", cia2);

        ReadyCiaContinuation ReadCia(string name) =>
            new(Read(name + ".ifr_delay"), Read(name + ".sr_bits"), Read(name + ".shifter"), Read(name + ".sdr_delay"));

        void CompareCia(string name, Mos6526 cia)
        {
            var state = cia.CaptureSnapshotState();
            var pipeline = cia.CaptureTimerPipeline();
            var irq = cia.CaptureIrqPipeline();
            Check(name + ".irqflags", irq.Flags | (irq.TimerBReadQuirk ? 0x100U : 0U));
            Check(name + ".irq_enabled", irq.LineAsserted ? 1U : 0U);
            CompareTimer(name + ".ta", state.TimerACounter, state.TimerALatch, pipeline.A, (irq.TimerAlarms & 1) != 0);
            CompareTimer(name + ".tb", state.TimerBCounter, state.TimerBLatch, pipeline.B, (irq.TimerAlarms & 2) != 0);
        }

        void CompareTimer(string name, ushort counter, ushort latch, Mos6526.TimerPipeline pipeline, bool armed)
        {
            Check(name + ".latch", latch);
            ulong target = (ulong)clock.TotalCycles;
            ulong storedClock = Read(name + ".clk");
            ulong alarm = Read(name + ".alarmclk");
            ushort state = (ushort)Read(name + ".state");
            Assert.True(storedClock <= target && alarm >= target && (state & 0x21) != 0x01,
                $"The READY trace has an unsupported deferred or externally clocked {name} at {target}.");
            uint projected = projectTimer(storedClock, (ushort)Read(name + ".cnt"), latch, state, alarm, target);
            CheckField(clock.TotalCycles, name + ".cnt", projected & 0xffff, counter);
            CheckField(clock.TotalCycles, name + ".state", (byte)TranslateTimerStages(projected >> 16), (byte)pipeline);
            CheckReadyAlarm(target, name, alarm, armed, counter, pipeline);
        }
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002 ac-c64-ready-raw-continuation.
    /// The steady PHI2 path in pinned ciatimer.h schedules clock plus count.
    /// At the READY reload gate the copy has latched the reload, while the
    /// native alarm still names the underflow that closes this gate.
    /// The managed deadline derives from managed arming and timer stages alone.
    /// </summary>
    private static void CheckReadyAlarm(ulong clock, string timer, ulong expected, bool armed, ushort counter,
        Mos6526.TimerPipeline stages)
    {
        ulong observed = ulong.MaxValue;
        if (armed)
        {
            observed = stages switch
            {
                Mos6526.TimerPipeline.Count2 | Mos6526.TimerPipeline.Count3 => clock + counter,
                Mos6526.TimerPipeline.Count2 | Mos6526.TimerPipeline.Load => clock,
                _ => throw new XunitException($"READY clock {clock}, {timer}.alarmclk: unsupported armed stage {stages}.")
            };
        }
        CheckField(checked((long)clock), timer + ".alarmclk", expected, observed);
    }

    /// <summary>2026-11-28, FR-SNP-005 ac-03. Raw CIA lanes at the native closing-gate sampling boundary.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct ReadyCiaContinuation(ulong IfrDelay, ulong Bits, ulong Shifter, ulong SdrDelay);

    /// <summary>2026-11-28, FR-SNP-005 ac-03. Observe the staged CIA state without driving register or timer callbacks.</summary>
    private static ReadyCiaContinuation SampleCia(Mos6526 cia)
    {
        var irq = cia.CaptureIrqPipeline();
        var serial = cia.CaptureSerialOutput();
        return new((uint)irq.Delay, (uint)serial.SrBits, (uint)serial.Shifter, serial.Delay);
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002 and TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Check the same named fields for synthetic controls and the hash-verified native READY rows.
    /// </summary>
    private static void CheckReadyContinuation(long clock, ulong nativePort, ReadyCiaContinuation native1,
        ReadyCiaContinuation native2, ulong actualPort, ReadyCiaContinuation actual1, ReadyCiaContinuation actual2)
    {
        CheckField(clock, "PortDataRead", nativePort, actualPort);
        CheckCia("CIA1", native1, actual1);
        CheckCia("CIA2", native2, actual2);

        void CheckCia(string name, ReadyCiaContinuation native, ReadyCiaContinuation actual)
        {
            CheckField(clock, name + ".ifr_delay", native.IfrDelay, actual.IfrDelay);
            CheckField(clock, name + ".sr_bits", native.Bits, actual.Bits);
            CheckField(clock, name + ".shifter", native.Shifter, actual.Shifter);
            CheckField(clock, name + ".sdr_delay", native.SdrDelay, actual.SdrDelay);
        }
    }

    /// <summary>2026-11-28, FR-SNP-005 ac-03. Translate native pipeline bit names from pinned ciatimer.h.</summary>
    private static Mos6526.TimerPipeline TranslateTimerStages(uint state)
    {
        return Stage(0x002, Mos6526.TimerPipeline.Count2) | Stage(0x040, Mos6526.TimerPipeline.Count3)
             | Stage(0x004, Mos6526.TimerPipeline.Step) | Stage(0x010, Mos6526.TimerPipeline.ForceLoad)
             | Stage(0x080, Mos6526.TimerPipeline.Load1) | Stage(0x200, Mos6526.TimerPipeline.Load)
             | Stage(0x100, Mos6526.TimerPipeline.OneShot0) | Stage(0x1000, Mos6526.TimerPipeline.OneShot);

        Mos6526.TimerPipeline Stage(uint mask, Mos6526.TimerPipeline bit) =>
            (state & mask) != 0 ? bit : Mos6526.TimerPipeline.None;
    }

    /// <summary>2026-11-28, TEST-SNP-002. Report the exact first field and clock with unequal state.</summary>
    private static void CheckField(long clock, string name, ulong expected, ulong actual)
    {
        if (expected != actual)
            Assert.Fail($"READY clock {clock}, {name}: VICE {expected}, managed {actual}.");
    }

    /// <summary>2026-11-28, TEST-SNP-002. Bind a manifest state file to its captured content.</summary>
    private static string ReadHashedInput(JsonElement native, string path, string hash)
    {
        string file = native.GetProperty(path).GetString()!;
        AssertFileHash(file, native.GetProperty(hash).GetString());
        return file;
    }

    /// <summary>2026-11-28, TEST-SNP-002. Verify native bytes before reading state.</summary>
    private static void AssertFileHash(string file, string? expected)
    {
        using var bytes = File.OpenRead(file);
        Assert.Equal(expected, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    /// <summary>2026-11-28, TEST-SNP-002. A missing native prerequisite fails the integration test.</summary>
    private static string RequiredPath(string variable) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } file
            ? file
            : throw new InvalidOperationException($"Set {variable} for the composed native READY comparison.");

    /// <summary>2026-11-28, FR-SNP-005 ac-03. The pinned VICE update runs only on a captured CIA timer copy.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint ProjectTimer(ulong clock, ushort count, ushort latch, ushort state, ulong alarm, ulong target);
}
