using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06 and FR-CIA-007 ac-01.
/// VICE interrupt_set_irq and interrupt_set_nmi retain the source event,
/// separately from the clock at which the CPU first samples the line.
/// </summary>
public sealed class C64InterruptSourceClockTests
{
    private sealed record LineEvent(int Gate, InterruptType Kind, int Source, bool Assert, long? Stamp);
    private sealed record Sample(long? IrqStarted, long? IrqReleased, long? PendingNmi);
    private sealed record Fixture(LineEvent[] Events, int AcknowledgeNmiAt, Sample[] Expected);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Cover overlapping sources, transient edges and the independent NMI latch.
    /// </summary>
    public static TheoryData<string> ClockStampPaths => new()
    {
        "overlap", "irq-pulse", "irq-reassert", "nmi-pulse", "nmi-pending", "nmi-held-line",
        "nmi-two-edges", "irq-and-nmi", "unstamped"
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Use case: Distinguish source clocks from observation clocks with a scripted line.
    /// Acceptance: Reject dropped pulses, false transitions and incorrect source clocks.
    /// </summary>
    [Theory]
    [MemberData(nameof(ClockStampPaths))]
    public void Interrupt_source_clock_mocks_reject_observer_clock_and_dropped_edges(string path)
    {
        var fixture = Pinned(path);
        var mock = Model(fixture);
        Assert.Equal(fixture.Expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(fixture.Expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var index = i;
            var wrong = mock.ToArray();
            var sample = mock[index];
            wrong[index] = sample with { IrqStarted = sample.IrqStarted.HasValue ? sample.IrqStarted + 1 : 100 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(fixture.Expected, wrong));
            wrong[index] = sample with { IrqReleased = sample.IrqReleased.HasValue ? sample.IrqReleased + 1 : 100 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(fixture.Expected, wrong));
            wrong[index] = sample with { PendingNmi = sample.PendingNmi.HasValue ? null : 100 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(fixture.Expected, wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Use case: Send the same edge sequences through the machine clock and its combined lines.
    /// Acceptance: Preserve the native stamps across pulses, acknowledgement and clock replay.
    /// </summary>
    [Theory]
    [MemberData(nameof(ClockStampPaths))]
    public void Interrupt_source_clocks_bind_to_real_combined_lines(string path)
    {
        var fixture = Pinned(path);
        IInterruptLine irq = new InterruptLine(InterruptType.Irq);
        IInterruptLine nmi = new InterruptLine(InterruptType.Nmi);
        var sources = new[] { new TestLineSource(1, irq, nmi), new TestLineSource(2, irq, nmi) };
        var ram = new SimpleRam();
        ram.Fill(0xEA);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        var cpu = new Mos6502(bus) { PC = 0x8000 };
        var clock = new SystemClock(985248, cpu, irq, nmi);
        clock.AdoptElapsedCycles(100);
        var staged = new Mos6502.CycleExecution(cpu);
        clock.RegisterStagedCpu(staged);
        staged.SelectHardwareInterrupt = null;

        List<Sample> actual = [];
        for (var gate = 101; gate < 101 + fixture.Expected.Length; gate++)
        {
            if (fixture.AcknowledgeNmiAt == gate)
                staged.AcknowledgeNmi!.Invoke();
            foreach (var item in fixture.Events.Where(item => item.Gate == gate))
            {
                var line = item.Kind == InterruptType.Irq ? irq : nmi;
                var source = sources[item.Source - 1];
                if (item.Assert && item.Stamp is long assertion)
                    line.Assert(source, assertion);
                else if (item.Assert)
                    line.Assert(source);
                else if (item.Stamp is long release)
                    line.Release(source, release);
                else
                    line.Release(source);
            }
            clock.Step();
            var captured = clock.CaptureInterruptTiming();
            staged.AcknowledgeNmi!.Invoke();
            clock.InjectInterruptTiming(captured);
            var clocks = clock.CaptureStagedInterruptClocks();
            actual.Add(new(clocks.IrqAssertClock, clocks.IrqReleaseClock, clocks.PendingNmiClock));
        }
        Assert.Equal(fixture.Expected, actual);
        clock.Reset();
        Assert.Equal(default, clock.CaptureStagedInterruptClocks());
        Assert.False(irq.IsAsserted);
        Assert.False(nmi.IsAsserted);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06.
    /// Distinct physical sources may share either combined CPU interrupt line.
    /// </summary>
    private sealed class TestLineSource(uint id, params IInterruptLine[] lines) : IInterruptSource
    {
        public DeviceId Id => new(id);
        public DeviceId SourceId => Id;
        public string Name => "Controlled clocked interrupt source";
        public IReadOnlyList<IInterruptLine> ConnectedLines => lines;
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Use fixed source stamps at observed gates 101 through 105.
    /// </summary>
    private static Fixture Pinned(string path)
    {
        const InterruptType irq = InterruptType.Irq;
        const InterruptType nmi = InterruptType.Nmi;
        return path switch
        {
            "overlap" => new(
                [new(101, irq, 1, true, 98), new(102, irq, 2, true, 100), new(103, irq, 1, false, 101), new(104, irq, 2, false, 102)], 0,
                [new(98, null, null), new(98, null, null), new(98, null, null), new(98, 102, null)]),
            "irq-pulse" => new([new(101, irq, 1, true, 98), new(101, irq, 1, false, 99)], 0,
                [new(98, 99, null), new(98, 99, null)]),
            "irq-reassert" => new(
                [new(101, irq, 1, true, 98), new(102, irq, 1, false, 100), new(102, irq, 2, true, 101)], 0,
                [new(98, null, null), new(101, null, null), new(101, null, null)]),
            "nmi-pulse" => new([new(101, nmi, 1, true, 97), new(101, nmi, 1, false, 99)], 102,
                [new(null, null, 97), new(null, null, null), new(null, null, null)]),
            "nmi-pending" => new(
                [new(101, nmi, 1, true, 98), new(102, nmi, 1, false, 100), new(102, nmi, 2, true, 101)], 103,
                [new(null, null, 98), new(null, null, 98), new(null, null, null), new(null, null, null)]),
            "nmi-held-line" => new(
                [new(101, nmi, 1, true, 98), new(103, nmi, 2, true, 102), new(104, nmi, 1, false, 103)], 102,
                [new(null, null, 98), new(null, null, null), new(null, null, null), new(null, null, null)]),
            "nmi-two-edges" => new(
                [new(101, nmi, 1, true, 95), new(101, nmi, 1, false, 97), new(101, nmi, 2, true, 99)], 0,
                [new(null, null, 95), new(null, null, 95)]),
            "irq-and-nmi" => new([new(101, irq, 1, true, 96), new(101, nmi, 2, true, 99)], 0,
                [new(96, null, 99), new(96, null, 99)]),
            "unstamped" => new([new(101, irq, 1, true, null), new(102, irq, 1, false, null), new(102, nmi, 2, true, null)], 0,
                [new(100, null, null), new(100, 101, 101)]),
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Model combined lines from low-level events independently of the real line.
    /// </summary>
    private static Sample[] Model(Fixture fixture)
    {
        HashSet<int> irq = [];
        HashSet<int> nmi = [];
        long? irqStarted = null, irqReleased = null, pendingNmi = null;
        List<Sample> samples = [];
        for (var gate = 101; gate < 101 + fixture.Expected.Length; gate++)
        {
            if (fixture.AcknowledgeNmiAt == gate)
                pendingNmi = null;
            foreach (var item in fixture.Events.Where(item => item.Gate == gate))
            {
                var line = item.Kind == InterruptType.Irq ? irq : nmi;
                var previousCount = line.Count;
                if (item.Assert)
                    line.Add(item.Source);
                else
                    line.Remove(item.Source);
                var stamp = item.Stamp ?? gate - 1;
                if (previousCount == 0 && line.Count > 0)
                {
                    if (item.Kind == InterruptType.Nmi)
                        pendingNmi ??= stamp;
                    else
                    {
                        irqStarted = stamp;
                        irqReleased = null;
                    }
                }
                if (previousCount > 0 && line.Count == 0 && item.Kind == InterruptType.Irq)
                    irqReleased = stamp;
            }
            samples.Add(new(irqStarted, irqReleased, pendingNmi));
        }
        return [.. samples];
    }
}
