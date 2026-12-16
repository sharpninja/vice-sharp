using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.C64ObserverAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-MOS6510-INTERRUPT-001, TR-CYCLE-001 ac-04, TEST-CPU-001 ac-12.
/// Independent fixtures distinguish the one-shot CIA IRQ on the LDA
/// operand clock from the earlier IRQ that displaces the following NOP.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (ac-04); TEST-CPU-001 (ac-04, ac-12); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64IrqBoundaryContractTests
{
    /// <summary>Retains the existing Access contract declaration and behavior.</summary>
    /// <param name="Clock">The existing Clock input.</param>
    /// <param name="Kind">The existing Kind input.</param>
    /// <param name="Address">The existing Address input.</param>
    /// <param name="Data">The existing Data input.</param>
    /// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (ac-04); TEST-CPU-001 (ac-04, ac-12); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Access(ulong Clock, C64ObserverAccess Kind, ushort Address, byte Data);

    private readonly record struct Observation(long HalfCycle, Access Bus, bool Irq)
    {
        public Observation(long halfCycle, ulong clock, C64ObserverAccess kind, ushort address, byte data, bool irq) :
            this(halfCycle, new(clock, kind, address, data), irq)
        {
        }
    }

    /// <summary>
    /// 2026-11-24, FR-MOS6510-INTERRUPT-001 and TEST-CPU-001 ac-12.
    /// Use case: Compare the early and late IRQ around an immediate LDA.
    /// Acceptance: Accept both pinned witnesses and reject incorrect IRQ, bus, and accumulator observations.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void VICE_irq_boundary_assertions_distinguish_a_real_nop_fetch(int timerLatch)
    {
        var trace = RecordedWindow(timerLatch);
        AssertIrqWindow(timerLatch, trace);
        Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(4 - timerLatch, trace));
        var firstIrqClock = timerLatch == 3 ? 82UL : 80UL;
        Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(timerLatch, trace.Select(observation =>
            observation.Bus.Clock == firstIrqClock ? observation with { HalfCycle = observation.HalfCycle + 1 } : observation).ToArray()));

        var firstStackClock = timerLatch == 3 ? 87UL : 85UL;
        Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(timerLatch,
            Replace(trace, firstStackClock, bus => bus with { Clock = bus.Clock - 1 })));
        Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(timerLatch,
            Replace(trace, 83, bus => bus with { Kind = bus.Kind == Read ? Dummy : Read })));

        var witnessClock = timerLatch == 3 ? 95UL : 93UL;
        Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(timerLatch,
            Replace(trace, witnessClock, bus => bus with { Data = 0x19 })));
    }

    // Clock and byte values transcribed from the pinned native x64sc timer-1
    // and timer-3 PHI2 captures. The assertions below do not derive them from
    // the test inputs or from managed CPU state.
    private static Observation[] RecordedWindow(int timerLatch) => timerLatch switch
    {
        1 =>
        [
            new(145, 79, Read, 0x803A, 0xEA, false),
            new(147, 80, Read, 0x803B, 0xA9, true),
            new(149, 81, Read, 0x803B, 0xA9, true),
            new(151, 82, Read, 0x803C, 0x20, true),
            new(153, 83, Dummy, 0x803D, 0xEA, true),
            new(155, 84, Dummy, 0x803D, 0xEA, true),
            new(157, 85, Write, 0x01FF, 0x80, true),
            new(159, 86, Write, 0x01FE, 0x3D, true),
            new(161, 87, Write, 0x01FD, 0x20, true),
            new(173, 93, Write, 0xC000, 0x20, true)
        ],
        3 =>
        [
            new(145, 79, Read, 0x803A, 0xEA, false),
            new(147, 80, Read, 0x803B, 0xA9, false),
            new(149, 81, Read, 0x803B, 0xA9, false),
            new(151, 82, Read, 0x803C, 0x20, true),
            new(153, 83, Read, 0x803D, 0xEA, true),
            new(155, 84, Read, 0x803E, 0xEA, true),
            new(157, 85, Dummy, 0x803E, 0xEA, true),
            new(159, 86, Dummy, 0x803E, 0xEA, true),
            new(161, 87, Write, 0x01FF, 0x80, true),
            new(163, 88, Write, 0x01FE, 0x3E, true),
            new(165, 89, Write, 0x01FD, 0x20, true),
            new(177, 95, Write, 0xC000, 0x20, true)
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(timerLatch))
    };

    /// <summary>2026-11-24, TEST-CPU-001 ac-12. Check real access kinds and early stack activity.</summary>
    private static void AssertIrqWindow(int timerLatch, IReadOnlyList<Observation> observations)
    {
        var late = timerLatch == 3;
        var firstIrq = observations.First(observation => observation.Irq);
        Assert.Equal(late ? 151L : 147L, firstIrq.HalfCycle);
        Assert.Equal(late ? new Access(82, Read, 0x803C, 0x20) : new Access(80, Read, 0x803B, 0xA9), firstIrq.Bus);
        var nop = Assert.Single(observations, observation => observation.Bus.Clock == 83).Bus;
        Assert.Equal(new Access(83, late ? Read : Dummy, 0x803D, 0xEA), nop);
        var stackClock = late ? 87UL : 85UL;
        var afterNop = observations.Select(observation => observation.Bus)
            .Where(bus => bus.Clock >= 84 && bus.Clock < stackClock);
        Access[] expectedAfterNop = late
            ? [new(84, Read, 0x803E, 0xEA), new(85, Dummy, 0x803E, 0xEA), new(86, Dummy, 0x803E, 0xEA)]
            : [new(84, Dummy, 0x803D, 0xEA)];
        Assert.Equal(expectedAfterNop, afterNop);

        Access[] expectedStack =
        [
            new(stackClock, Write, 0x01FF, 0x80),
            new(stackClock + 1, Write, 0x01FE, late ? (byte)0x3E : (byte)0x3D),
            new(stackClock + 2, Write, 0x01FD, 0x20)
        ];
        var stack = observations.Select(observation => observation.Bus)
            .Where(bus => bus.Kind == Write && bus.Address is >= 0x0100 and <= 0x01FF);
        Assert.Equal(expectedStack, stack);
        var witness = Assert.Single(observations, observation => observation.Bus is { Kind: Write, Address: 0xC000 });
        Assert.Equal(new Access(late ? 95UL : 93UL, Write, 0xC000, 0x20), witness.Bus);
    }

    private static Observation[] Replace(Observation[] trace, ulong clock, Func<Access, Access> replace) =>
        trace.Select(observation => observation.Bus.Clock == clock
            ? observation with { Bus = replace(observation.Bus) }
            : observation).ToArray();
}
