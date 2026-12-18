using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install and TEST-SNP-002.
/// Check both saved VIA contexts and the first active drive timer deadline.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeDriveViaInstallTests
{
    private sealed record Ports(byte A, byte B, byte DdrA, byte DdrB, byte Acr, byte Pcr, byte Ifr,
        byte Ier, bool Ca2, bool Cb2, bool Pb7);
    private sealed record Timers(long Cycle, int Via1T1, int Via2T1, int Via2T1Bus,
        int Via1T2, int Via2T2, byte Via1Ifr, byte Via2Ifr, bool Irq, bool Via2Pb7);
    private sealed record Trace(Ports Via1, Ports Via2, int InstallPortEvents, Timers[] Samples,
        long FirstIrqClock, bool Restored);
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct StackWrite(long Clock, int Address, byte Value);
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct StackSample(long SourceClock, byte High, byte Low, byte Status);
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct VectorRead(long SourceClock, ushort Address, byte Value, byte PreviousLatch);
    private readonly record struct VectorSample(long SourceClock, byte Latch, bool InterruptMasked);
    private sealed record PendingIrqBoundary(long HostClock, long DriveClock, long AssertedAt,
        bool Irq, bool NewEdge, bool Via2TimerPending, ushort Pc, byte Status, byte StackPointer);
    private sealed record IecRestoreBoundary(long HostClock, long DriveClock, long IrqClock,
        long HostExecuted, long DriveExecuted, byte Via1Output, int Events, int RestoreCount);
    private sealed record IecLine(string Signal, bool High, string Pullers);

    private const long RestoredDriveClock = 3407;
    private const long FirstIrqClock = 3807;
    private const long LastIrqStackWriteClock = 3813;
    private static readonly StackWrite[] StockStackWrites =
    [
        new(3811, 0x0100, 0x03), new(3811, 0x01ff, 0x0f), new(3813, 0x01fe, 0x20)
    ];
    private static readonly VectorRead[] StockVectorReads =
    [
        new(3814, 0xfffe, 0x67, 0x20),
        new(3814, 0xffff, 0xfe, 0x67),
        new(3816, 0xfe67, 0x48, 0xfe)
    ];
    private static readonly VectorSample[] StockVectorSamples =
    [
        new(3814, 0xfe, true),
        new(3815, 0xfe, true),
        new(3816, 0x48, true)
    ];
    private static readonly PendingIrqBoundary StockPendingIrq =
        new(5391, 5468, 3807, true, false, true, 0x030f, 0x20, 0);
    private static readonly StackSample[] StockPendingIrqStack =
    [
        new(5467, 0, 0, 0), new(5468, 0, 0, 0), new(5469, 0, 0, 0),
        new(5470, 0x03, 0x0f, 0), new(5471, 0x03, 0x0f, 0), new(5472, 0x03, 0x0f, 0x20)
    ];
    private static readonly IecRestoreBoundary StockIecBoundary = new(5391, 5468, 3807, 0, 0, 0xe7, 0, 1);
    private static readonly IecLine[] StockUndumpLines =
    [
        new(IecInterSystemBus.Atn, true, ""),
        new(IecInterSystemBus.Clk, false, "c64"),
        new(IecInterSystemBus.Data, false, "drive-8")
    ];

    // Pinned viacore.c:265-329 and paused VIA pair plus Timer 1 alarm receipts.
    private static readonly Ports Via1Ports = new(0, 2, 255, 26, 0, 0, 0, 0, true, true, true);
    private static readonly Ports Via2Ports = new(0, 0, 0, 0, 0, 0, 0, 64, true, true, false);
    private static readonly Timers[] Stock =
    [
        new(3407, 62134, 399, 399, 62135, 62135, 0, 0, false, false),
        new(3410, 62131, 396, 397, 62132, 62132, 0, 0, false, false),
        new(3416, 62125, 390, 391, 62126, 62126, 0, 0, false, false),
        new(3806, 61735, 0, 1, 61736, 61736, 0, 0, false, false),
        new(3807, 61734, 65535, 0, 61735, 61735, 0, 0xc0, true, true),
        new(3808, 61733, 576, 65535, 61734, 61734, 0, 0xc0, true, true),
        new(3811, 61730, 0, 1, 61731, 61731, 0, 0, false, false),
        new(3812, 61729, 65535, 0, 61730, 61730, 0, 0xc0, true, true),
        new(3813, 61728, 3, 65535, 61729, 61729, 0, 0xc0, true, true)
    ];

    /// <summary>Compare the ordered timer observations, the two port contexts and rollback.</summary>
    private static void AssertTrace(Trace trace)
    {
        Assert.Equal(Via1Ports, trace.Via1);
        Assert.Equal(Via2Ports, trace.Via2);
        Assert.Equal(0, trace.InstallPortEvents);
        Assert.Equal(Stock.AsEnumerable(), trace.Samples);
        Assert.Equal(3807, trace.FirstIrqClock);
        Assert.True(trace.Restored);
    }

    /// <summary>
    /// Use case: Via install mock rejects reset swapped or retimed counters.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Challenge saved latches, silent import, unarmed countdowns, accurate alarms and rollback.
    /// </summary>
    [Fact]
    public void Via_install_mock_rejects_reset_swapped_or_retimed_counters()
    {
        var stock = new Trace(Via1Ports with { }, Via2Ports with { }, 0, [.. Stock], 3807, true);
        AssertTrace(stock);
        foreach (var wrong in new[]
        {
            stock with { Via1 = Via2Ports, Via2 = Via1Ports },
            stock with { Via1 = Via1Ports with { B = 0 } },
            stock with { Via2 = Via2Ports with { Ier = 0 } },
            stock with { InstallPortEvents = 1 },
            stock with { FirstIrqClock = 3806 },
            stock with { Samples = [Stock[0] with { Via2T1 = 576 }, .. Stock.Skip(1)] },
            stock with { Samples = [.. Stock.Take(1), Stock[1] with { Via1T2 = 62135 }, .. Stock.Skip(2)] },
            stock with { Samples = [.. Stock.Take(3), Stock[3] with { Via2Ifr = 0xc0, Irq = true }, .. Stock.Skip(4)] },
            stock with { Samples = [.. Stock.Take(4), Stock[4] with { Via2T1 = 576 }, .. Stock.Skip(5)] },
            stock with { Samples = [.. Stock.Take(4), Stock[4] with { Via2Pb7 = false }, .. Stock.Skip(5)] },
            stock with { Samples = [.. Stock[..^1], Stock[^1] with { Via2T1 = 576 }] }
        })
            Assert.Throws<EqualException>(() => AssertTrace(wrong));
        Assert.Throws<TrueException>(() => AssertTrace(stock with { Restored = false }));
    }

    /// <summary>
    /// Use case: Native via pair resumes at the stock timer and irq boundaries.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Apply both live VIAs in the registered 1541 transaction, then exercise their first saved and live alarms.
    /// </summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_via_pair_resumes_at_the_stock_timer_and_irq_boundaries()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var session = CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var vias = drive.Devices.GetAll<Via6522>().OrderBy(via => via.BaseAddress).ToArray();
        Assert.Equal(2, vias.Length);
        var via1 = vias[0];
        var via2 = vias[1];
        var irq = Assert.IsType<InterruptLine>(Assert.Single(via2.ConnectedLines));
        var driveClock = Assert.IsType<SystemClock>(drive.Clock);
        var hostClock = Assert.IsType<SystemClock>(rig.Clock);
        rig.Coordinator.Step(37);
        var before1 = via1.CaptureCheckpoint();
        var before2 = via2.CaptureCheckpoint();
        var beforeIrq = irq.CaptureSources();
        bool beforeRise = irq.PendingRisingEdge;
        long beforeClock = driveClock.TotalCycles;

        int portEvents = 0;
        var notifyVia1 = via1.PortBOutputChanged;
        via1.PortBOutputChanged = pins =>
        {
            portEvents++;
            notifyVia1?.Invoke(pins);
        };
        var notifyVia2 = via2.PortBOutputChanged;
        via2.PortBOutputChanged = pins =>
        {
            portEvents++;
            notifyVia2?.Invoke(pins);
        };

        var previous = await InstallUnmaskedDriveFixtureAsync(session, rig, cancellation);

        Assert.False(irq.PendingRisingEdge);
        var ports1 = ReadInstalledViaPorts(via1);
        var ports2 = ReadInstalledViaPorts(via2);
        int installEvents = portEvents;
        var samples = new List<Timers> { ReadInstalledViaTimers(via1, via2, driveClock, irq) };
        long firstIrq = ExerciseInstalledViaTimerBoundaries(hostClock, rig, driveClock, via1, via2, irq, samples);

        int beforeRestoreEvents = portEvents;
        previous.Restore();
        bool restored = before1.Equals(via1.CaptureCheckpoint()) && before2.Equals(via2.CaptureCheckpoint())
            && beforeClock == driveClock.TotalCycles && portEvents == beforeRestoreEvents
            && beforeIrq.SequenceEqual(irq.CaptureSources()) && beforeRise == irq.PendingRisingEdge;
        AssertTrace(new Trace(ports1, ports2, installEvents, [.. samples], firstIrq, restored));
    }

    /// <summary>Performs the unchanged contiguous ExerciseInstalledViaTimerBoundaries sequence for Native_via_pair_resumes_at_the_stock_timer_and_irq_boundaries.</summary>
    /// <param name="hostClock">The original hostClock fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="rig">The original rig fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="driveClock">The original driveClock fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="via1">The original via1 fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="via2">The original via2 fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="irq">The original irq fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="samples">The original samples fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private long ExerciseInstalledViaTimerBoundaries(SystemClock hostClock, CoordinatorMachine rig, SystemClock driveClock, Via6522 via1, Via6522 via2, InterruptLine irq, List<Timers> samples)
    {
        hostClock.AdoptElapsedCycles(3363);
        rig.Coordinator.SynchronizePeripheralSystemsToHost();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        hostClock.AdoptElapsedCycles(3367);
        rig.Coordinator.SynchronizePeripheralSystemsToHost();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));

        driveClock.Step(3806 - driveClock.TotalCycles);
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        driveClock.Step();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        long firstIrq = driveClock.DebugIrqAssertCycle;
        Assert.Equal(via2.SourceId.Value, Assert.Single(irq.CaptureSources()));
        driveClock.Step();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));

        via2.Write(0x1C04, 3);
        via2.Write(0x1C05, 0);
        driveClock.Step(3);
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        driveClock.Step();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        driveClock.Step();
        samples.Add(ReadInstalledViaTimers(via1, via2, driveClock, irq));
        return firstIrq;
    }

    /// <summary>Performs the unchanged ReadPorts local-function body for Native_via_pair_resumes_at_the_stock_timer_and_irq_boundaries with explicit stable captures.</summary>
    /// <param name="via">The unchanged via input to the original local function.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static Ports ReadInstalledViaPorts(Via6522 via)         {
            var state = via.CaptureCheckpoint();
            return new Ports(state.PortAOutput, state.PortBOutput, state.DdrA, state.DdrB,
                state.Acr, state.Pcr, state.Ifr, state.Ier, state.Ca2State, state.Cb2State, state.Pb7TimerToggle);
        }


    /// <summary>Performs the unchanged ReadTimers local-function body for Native_via_pair_resumes_at_the_stock_timer_and_irq_boundaries with explicit stable captures.</summary>
    /// <param name="via1">The original via1 fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="via2">The original via2 fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="driveClock">The original driveClock fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="irq">The original irq fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static Timers ReadInstalledViaTimers(Via6522 via1, Via6522 via2, SystemClock driveClock, InterruptLine irq)         {
            var first = via1.CaptureCheckpoint();
            var second = via2.CaptureCheckpoint();
            return new Timers(driveClock.TotalCycles, first.Timer1, second.Timer1, second.Timer1BusVisible,
                first.Timer2, second.Timer2, first.Ifr, second.Ifr, irq.IsAsserted, second.Pb7TimerToggle);
        }


    /// <summary>
    /// Use case: Irq stack mock rejects separated missing or retimed pushes.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry, TEST-SNP-002.
    /// Independently play the stock hardware watchpoints and challenge each stack byte and deadline.
    /// </summary>
    [Fact]
    public void Irq_stack_mock_rejects_separated_missing_or_retimed_pushes()
    {
        Check(StockStackWrites, FirstIrqClock);
        foreach (var wrong in new StackWrite[][]
        {
            [StockStackWrites[0], StockStackWrites[1] with { Clock = 3812 }, StockStackWrites[2]],
            [StockStackWrites[0] with { Clock = 3810 }, StockStackWrites[1], StockStackWrites[2]],
            [StockStackWrites[0], StockStackWrites[1], StockStackWrites[2] with { Clock = 3812 }],
            [StockStackWrites[0], StockStackWrites[1], StockStackWrites[2] with { Clock = 3814 }],
            [StockStackWrites[1], StockStackWrites[2]],
            [StockStackWrites[0], StockStackWrites[2]],
            [StockStackWrites[0], StockStackWrites[1]],
            [StockStackWrites[0] with { Value = 0x0f }, StockStackWrites[1] with { Value = 0x03 }, StockStackWrites[2]],
            [StockStackWrites[0], StockStackWrites[1], StockStackWrites[2] with { Value = 0x30 }],
            [StockStackWrites[0], StockStackWrites[1] with { Address = 0x00ff }, StockStackWrites[2]]
        })
            Assert.Throws<EqualException>(() => Check(wrong, FirstIrqClock));
        Assert.Throws<EqualException>(() => Check(StockStackWrites, FirstIrqClock + 1));
        Assert.Throws<EqualException>(() => Check(StockStackWrites, FirstIrqClock, updatesLatch: false));

        static void Check(StackWrite[] writes, long irqClock, bool updatesLatch = true)
        {
            byte[] ram = new byte[0x800];
            long clock = RestoredDriveClock;
            byte lastData = 0x4c;
            CheckIrqStack(() => clock, Step, address => ram[address], () => irqClock, () => lastData);

            void Step()
            {
                foreach (var write in writes)
                    if (write.Clock == clock)
                    {
                        ram[write.Address] = write.Value;
                        if (updatesLatch)
                            lastData = write.Value;
                    }
                clock++;
            }
        }
    }

    /// <summary>
    /// Use case: Native drive pushes the irq frame at the stock source clocks.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry, TEST-SNP-002.
    /// Read the real unit-8 stack after each drive clock from the registered snapshot transaction.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_pushes_the_irq_frame_at_the_stock_source_clocks()
    {
        var session = CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        await InstallUnmaskedDriveFixtureAsync(session, rig, TestContext.Current.CancellationToken);
        CheckIrqStack(() => clock.TotalCycles, clock.Step, address => ram.Span[address],
            () => clock.DebugIrqAssertCycle, () => bus.LastBusValue);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry.
    /// Check the saved stack and all closing states associated with source clocks through the status write.
    /// </summary>
    private static void CheckIrqStack(Func<long> currentClock, Action step, Func<int, byte> readRam,
        Func<long> irqClock, Func<byte> readLastData)
    {
        Assert.Equal(RestoredDriveClock, currentClock());
        var actual = new List<StackSample> { ReadStack(RestoredDriveClock - 1) };
        for (long sourceClock = RestoredDriveClock; sourceClock <= LastIrqStackWriteClock; sourceClock++)
        {
            step();
            actual.Add(ReadStack(currentClock() - 1));
        }

        var expected = new List<StackSample>();
        for (long sourceClock = RestoredDriveClock - 1; sourceClock < 3811; sourceClock++)
            expected.Add(new StackSample(sourceClock, 0, 0, 0));
        expected.Add(new StackSample(3811, 0x03, 0x0f, 0));
        expected.Add(new StackSample(3812, 0x03, 0x0f, 0));
        expected.Add(new StackSample(3813, 0x03, 0x0f, 0x20));
        Assert.Equal(expected.AsEnumerable(), actual);
        Assert.Equal(FirstIrqClock, irqClock());
        Assert.Equal(0x20, readLastData());

        StackSample ReadStack(long sourceClock) => new(sourceClock, readRam(0x0100), readRam(0x01ff), readRam(0x01fe));
    }

    /// <summary>
    /// Use case: Irq vector mock rejects split swapped or unlatched reads.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector, TEST-SNP-002.
    /// Verify the required read ordering and drive latch at each vector and handler clock.
    /// </summary>
    [Fact]
    public void Irq_vector_mock_rejects_split_swapped_or_unlatched_reads()
    {
        AssertVectorReads([.. StockVectorReads]);
        AssertVectorSamples([.. StockVectorSamples]);
        foreach (var wrong in new VectorRead[][]
        {
            [StockVectorReads[0], StockVectorReads[1] with { SourceClock = 3815 }, StockVectorReads[2]],
            [StockVectorReads[1], StockVectorReads[0], StockVectorReads[2]],
            [StockVectorReads[0], StockVectorReads[2]],
            [.. StockVectorReads[..2], StockVectorReads[2] with { SourceClock = 3817 }],
            [.. StockVectorReads[..2], StockVectorReads[2] with { Address = 0xfe66 }],
            [StockVectorReads[0], StockVectorReads[1] with { PreviousLatch = 0x20 }, StockVectorReads[2]],
            [.. StockVectorReads[..2], StockVectorReads[2] with { Value = 0x68 }]
        })
            Assert.Throws<EqualException>(() => AssertVectorReads(wrong));
        Assert.Throws<EqualException>(() => AssertVectorSamples(
            [StockVectorSamples[0] with { Latch = 0x67 }, .. StockVectorSamples[1..]]));
        Assert.Throws<EqualException>(() => AssertVectorSamples(
            [StockVectorSamples[0] with { InterruptMasked = false }, .. StockVectorSamples[1..]]));
        Assert.Throws<EqualException>(() => AssertVectorSamples(
            [.. StockVectorSamples[..2], StockVectorSamples[2] with { Latch = 0xfe }]));
    }

    /// <summary>
    /// Use case: Native drive reads the irq vector and first handler at the stock source clocks.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector, TEST-SNP-002.
    /// Check the installed physical ROM's latch first, then separately record the actual mapped accesses.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_reads_the_irq_vector_and_first_handler_at_the_stock_source_clocks()
    {
        var session = CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var cancellation = TestContext.Current.CancellationToken;
        var original = await InstallUnmaskedDriveFixtureAsync(session, rig, cancellation);
        clock.Step(3814 - clock.TotalCycles);
        Assert.Equal(0x20, bus.LastBusValue);

        var samples = new List<VectorSample>();
        for (int step = 0; step < StockVectorSamples.Length; step++)
        {
            long sourceClock = clock.TotalCycles;
            clock.Step();
            samples.Add(new(sourceClock, bus.LastBusValue, (cpu.P & 0x04) != 0));
        }

        original.Restore();
        await InstallUnmaskedDriveFixtureAsync(session, rig, cancellation);
        clock.Step(3814 - clock.TotalCycles);
        var rom = Assert.IsType<RomDevice>(drive.Devices.GetByRole(DeviceRole.DriveRom));
        var reads = new List<VectorRead>();
        var recording = new IrqRomWatch(rom, (address, value) =>
            reads.Add(new(clock.TotalCycles - 1, address, value, bus.LastBusValue)));
        bus.RegisterDevice(recording);
        try
        {
            clock.Step(3);
        }
        finally
        {
            bus.UnregisterDevice(recording);
        }

        Assert.Multiple(() => AssertVectorReads([.. reads]), () => AssertVectorSamples([.. samples]));
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector. Check the exact mapped ROM calls.</summary>
    private static void AssertVectorReads(VectorRead[] reads) => Assert.Equal(StockVectorReads.AsEnumerable(), reads);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector. Check the original drive ROM's data latch.</summary>
    private static void AssertVectorSamples(VectorSample[] samples) => Assert.Equal(StockVectorSamples.AsEnumerable(), samples);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector.
    /// Record the clocked bus reads while delegating every mapped address to its real drive ROM.
    /// </summary>
    private sealed class IrqRomWatch(RomDevice rom, Action<ushort, byte> onRead) : IAddressSpace
    {
        public DeviceId Id => rom.Id;
        public string Name => rom.Name;
        public bool HandlesAddress(ushort address) => rom.HandlesAddress(address);
        public byte Peek(ushort address) => rom.Peek(address);
        public void Reset() => rom.Reset();
        public void Write(ushort address, byte value) => rom.Write(address, value);

        public byte Read(ushort address)
        {
            byte value = rom.Read(address);
            onRead(address, value);
            return value;
        }
    }

    /// <summary>
    /// Use case: Pending irq mock rejects lost age edge or late admission.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq.
    /// Reject a restamped IRQ, a fabricated edge, a different owner, or a delayed frame.
    /// </summary>
    [Fact]
    public void Pending_irq_mock_rejects_lost_age_edge_or_late_admission()
    {
        AssertPendingIrq(StockPendingIrq with { }, true, [.. StockPendingIrqStack]);
        foreach (var wrong in new[]
        {
            StockPendingIrq with { Irq = false },
            StockPendingIrq with { AssertedAt = 5468 },
            StockPendingIrq with { NewEdge = true },
            StockPendingIrq with { Via2TimerPending = false },
            StockPendingIrq with { Status = 0x24 },
            StockPendingIrq with { StackPointer = 0xff }
        })
            Assert.ThrowsAny<XunitException>(() => AssertPendingIrq(wrong, true, StockPendingIrqStack));
        Assert.ThrowsAny<XunitException>(() => AssertPendingIrq(StockPendingIrq, false, StockPendingIrqStack));
        Assert.ThrowsAny<XunitException>(() =>
            AssertPendingIrq(StockPendingIrq, true, [.. StockPendingIrqStack[..3], new(5470, 0, 0, 0), .. StockPendingIrqStack[4..]]));
        Assert.ThrowsAny<XunitException>(() =>
            AssertPendingIrq(StockPendingIrq, true, [.. StockPendingIrqStack[..5], new(5472, 0x03, 0x0f, 0)]));
    }

    /// <summary>
    /// Use case: Native drive admits the already pending irq at the restored boundary.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq, TEST-SNP-002.
    /// Restore a native fixture with the IRQ already asserted and watch the first mapped frame.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_admits_the_already_pending_irq_at_the_restored_boundary()
    {
        var session = CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var via2 = Assert.Single(drive.Devices.GetAll<Via6522>(), via => via.BaseAddress == 0x1c00);
        var irq = Assert.IsType<InterruptLine>(Assert.Single(via2.ConnectedLines));
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        await InstallUnmaskedDriveFixtureAsync(session, rig, TestContext.Current.CancellationToken,
            "active-1541-pending-irq-c64c.vsf",
            "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375");
        var saved = new PendingIrqBoundary(rig.Clock.TotalCycles, clock.TotalCycles, clock.DebugIrqAssertCycle,
            irq.IsAsserted, irq.PendingRisingEdge, (via2.Peek(0x1c0d) & 0x40) != 0, cpu.PC, cpu.P, cpu.S);
        var stack = new List<StackSample> { SampleStack() };
        clock.Step();
        bool admittedFirst = cpu.DebugInterruptSequenceRemaining > 0;
        stack.Add(SampleStack());
        for (int remaining = 4; remaining > 0; remaining--)
        {
            clock.Step();
            stack.Add(SampleStack());
        }

        AssertPendingIrq(saved, admittedFirst, [.. stack]);

        StackSample SampleStack() => new(clock.TotalCycles - 1, ram.Span[0x0100], ram.Span[0x01ff], ram.Span[0x01fe]);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq.
    /// Check the saved line, original clock and frame through the first eligible boundary.
    /// </summary>
    private static void AssertPendingIrq(PendingIrqBoundary actual, bool admittedFirst, StackSample[] stack)
    {
        Assert.Multiple(() => Assert.Equal(StockPendingIrq, actual), () => Assert.True(admittedFirst),
            () => Assert.Equal(StockPendingIrqStack.AsEnumerable(), stack));
    }

    /// <summary>
    /// Use case: Iec restore mock rejects spurious edges and wrong pulls.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore.
    /// Reject clock movement, lost endpoint ownership and synthetic serial events.
    /// </summary>
    [Fact]
    public void Iec_restore_mock_rejects_spurious_edges_and_wrong_pulls()
    {
        AssertIecRestore(StockIecBoundary with { }, [.. StockUndumpLines]);
        foreach (var wrong in new[]
        {
            StockIecBoundary with { HostClock = 5392 },
            StockIecBoundary with { DriveClock = 5469 },
            StockIecBoundary with { IrqClock = 5468 },
            StockIecBoundary with { Via1Output = 0x02 },
            StockIecBoundary with { Events = 1 },
            StockIecBoundary with { HostExecuted = 1 },
            StockIecBoundary with { DriveExecuted = 1 },
            StockIecBoundary with { RestoreCount = 0 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertIecRestore(wrong, StockUndumpLines));
        Assert.ThrowsAny<XunitException>(() => AssertIecRestore(StockIecBoundary,
            [StockUndumpLines[0] with { High = false, Pullers = "c64" }, .. StockUndumpLines[1..]]));
        Assert.ThrowsAny<XunitException>(() => AssertIecRestore(StockIecBoundary,
            [StockUndumpLines[0], StockUndumpLines[1] with { Pullers = "drive-8" }, StockUndumpLines[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertIecRestore(StockIecBoundary,
            [.. StockUndumpLines[..2], StockUndumpLines[2] with { High = true, Pullers = "" }]));
    }

    /// <summary>
    /// Use case: Native coordinated apply restores saved drive iec pulls without edges.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore, TEST-SNP-002.
    /// Exercise the integrated registered bridge with the initial IEC wires at different levels.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_coordinated_apply_restores_saved_drive_iec_pulls_without_edges()
    {
        var session = CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var driveIec = Assert.Single(drive.Devices.GetAll<C1541IecInterfaceDevice>());
        var bus = Assert.IsType<InterSystemBus>(rig.IecBus);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var hostCpu = Assert.IsType<Mos6502>(rig.PrimaryCpu);
        var driveCpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        rig.Bus.Write(0xdd02, 0x38);
        rig.Bus.Write(0xdd00, 0x08);
        Assert.False(bus.ReadLine(IecInterSystemBus.Atn));

        var cancellation = TestContext.Current.CancellationToken;
        var stock = await ReadDriveFixtureAsync("active-1541-pending-irq-c64c.vsf",
            "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375", cancellation);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var starting = transaction.Begin(session);
        int edges = 0;
        bus.LineChanged += (_, _) => edges++;
        transaction.Commit(starting, () => new C64NativeSnapshotRollback(rig).Restore,
            () => C64ViceSnapshotStateBridge.Apply(rig, stock), cancellation);

        var lines = bus.Snapshot().Lines.ToDictionary(line => line.Signal, StringComparer.Ordinal);
        IecLine[] ownership = StockUndumpLines.Select(expected =>
        {
            var line = lines[expected.Signal];
            return new IecLine(line.Signal, line.IsHigh, string.Join(',', line.Pullers));
        }).ToArray();
        var boundary = new IecRestoreBoundary(rig.Clock.TotalCycles, clock.TotalCycles,
            clock.DebugIrqAssertCycle, hostCpu.ExecutedCycles, driveCpu.ExecutedCycles,
            driveIec.CaptureCheckpoint().PortBOutput, edges, (int)(session.SnapshotMutationGeneration - starting.Generation));
        AssertIecRestore(boundary, ownership);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. Check the composed bridge state.</summary>
    private static void AssertIecRestore(IecRestoreBoundary boundary, IecLine[] ownership)
    {
        Assert.Multiple(() => Assert.Equal(StockIecBoundary, boundary),
            () => Assert.Equal(StockUndumpLines.AsEnumerable(), ownership));
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry. Build the fixture's matching C64C and drive.</summary>
    internal static EmulatorRuntimeSession CreateTrueDriveSession(bool useStagedHost = false)
    {
        var descriptor = new C64Descriptor("c64c");
        if (useStagedHost)
        {
            // 2026-11-27, ac-c64-native-public-1541-topology. Match the source-clock public restore route.
            var core = Assert.IsType<C64SystemCoreDefinition>(descriptor.Profile.SystemCore);
            descriptor = new C64Descriptor(descriptor.Profile with
            {
                CoreDefinition = core with { UseStagedCpu = true, UsePackedInstructionFetch = false, StartupRandomSeed = 1 }
            });
        }
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateC64RomProvider());
        return new DefaultEmulatorRuntimeFactory(builder, [descriptor], descriptor.Profile.Id)
            .Create(new CreateEmulatorSessionRequest("c64c", TrueDrive: true));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install and ac-c64-native-c1541-irq-entry.
    /// Verify the bytes, then apply the paused CPU and VIA contexts using the registered transaction.
    /// </summary>
    /// <param name="session">The original session test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="rig">The original rig test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="cancellation">The original cancellation test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="fixture">The original fixture test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="sha256">The original sha256 test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task<C64NativeSnapshotRollback> InstallUnmaskedDriveFixtureAsync(EmulatorRuntimeSession session,
        CoordinatorMachine rig, CancellationToken cancellation, string fixture = "active-1541-via2-irq-c64c.vsf",
        string sha256 = "4E93DAEAF7398D4BE7DF87B884F289041949C76F6978405B5F5E487D8C57B832")
    {
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var starting = transaction.Begin(session);
        var stock = await (ReadDriveFixtureAsync(fixture, sha256, cancellation)).ConfigureAwait(true);
        C64NativeSnapshotRollback? previous = null;
        transaction.Commit(starting, () => (previous = new C64NativeSnapshotRollback(rig)).Restore,
            () => C64ViceSnapshotStateBridge.Apply(rig, stock), cancellation);
        return Assert.IsType<C64NativeSnapshotRollback>(previous);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. Read a pinned immutable stock fixture.</summary>
    /// <param name="fixture">The original fixture test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="sha256">The original sha256 test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="cancellation">The original cancellation test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
    internal static async Task<C64ViceSnapshotStateBridge.State> ReadDriveFixtureAsync(string fixture, string sha256,
        CancellationToken cancellation)
    {
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var manifest = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", fixture);
        var image = await (File.ReadAllBytesAsync(path, cancellation)).ConfigureAwait(true);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(image)));
        return await (reader.ReadReadyAsync(reader.Prepare(image, manifest), ViceMachineModel.C64CPal, cancellation)).ConfigureAwait(true);
    }
}
