using ViceSharp.Abstractions;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-15, TR-CYCLE-001 ac-02/ac-04 and TR-REU1764-C64-001 ac-clock-ownership.
/// Guard the ordered device callbacks when optimizing the clock dispatcher.
/// Stock C64 orders a pending CPU transfer before the VIC clock advances
/// (c64/c64cpusc.c CLK_INC), with VIC BA and REU arbitration at the bus access.
/// </summary>
public sealed class SystemClockDispatchOrderTests
{
    private static readonly string[] SourceOrdered =
    [
        "dma:1", "ba:1", "cpu:1", "alarm:0", "vic:1",
        "dma:2", "ba:2", "held:2", "slow-phi2:2", "alarm:1", "vic:2", "slow-phi1:2",
        "dma:3", "ba:3", "held:3", "alarm:2", "vic:3",
    ];

    private static readonly string[] Ordinary =
    [
        "vic:1", "legacy-ba:1", "legacy-mandatory:1", "cpu:1",
        "vic:2", "slow-phi1:2", "legacy-ba:2", "legacy-mandatory:2", "held:2", "slow-phi2:2",
        "vic:3", "legacy-ba:3", "legacy-mandatory:3", "cpu:3",
    ];

    /// <summary>
    /// TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Exercise the ordered comparison with scripted device observations.
    /// Acceptance: Correct observations pass and missing, reordered, or wrong callbacks fail.
    /// </summary>
    [Fact]
    public void Dispatch_assertions_reject_missing_reordered_and_wrong_callbacks()
    {
        foreach (bool sourceOrdered in new[] { false, true })
        {
            var expected = sourceOrdered ? SourceOrdered : Ordinary;
            AssertDispatch(sourceOrdered, [.. expected]);
            for (int index = 0; index < expected.Length; index++)
            {
                var missing = expected.Where((_, position) => position != index).ToArray();
                Assert.NotNull(Record.Exception(() => AssertDispatch(sourceOrdered, missing)));

                var replaced = expected.ToArray();
                replaced[index] = $"wrong:{index}";
                Assert.NotNull(Record.Exception(() => AssertDispatch(sourceOrdered, replaced)));

                if (index == 0)
                    continue;
                var reordered = expected.ToArray();
                (reordered[index - 1], reordered[index]) = (reordered[index], reordered[index - 1]);
                Assert.NotNull(Record.Exception(() => AssertDispatch(sourceOrdered, reordered)));
            }
        }
    }

    /// <summary>
    /// TR-CYCLE-001 ac-02/ac-04 and TR-REU1764-C64-001 ac-clock-ownership.
    /// Use case: Dispatch clocks with controlled device pins using both board orders.
    /// Acceptance: Normal CPU transfer, holds, and device callbacks retain their expected order and clocks.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dispatch_preserves_source_and_ordinary_phase_order(bool sourceOrdered)
    {
        var clock = new SystemClock();
        var events = new List<string>();
        long Cycle() => clock.TotalCycles;
        void RecordEvent(string name) => events.Add($"{name}:{Cycle()}");
        bool Sample(string name, long assertedCycle)
        {
            RecordEvent(name);
            return Cycle() == assertedCycle;
        }

        var video = new VideoProbe(RecordEvent, () => Sample("legacy-ba", 2), () => Sample("legacy-mandatory", 0));
        clock.Register(video);
        clock.Register(new CpuProbe(RecordEvent));
        clock.Register(new ClockProbe(3, ClockPhase.Phi1, 2, () => RecordEvent("slow-phi1")));
        clock.Register(new ClockProbe(4, ClockPhase.Phi2, 2, () => RecordEvent("slow-phi2")));
        if (sourceOrdered)
        {
            clock.ConfigureSourceOrderedBus(video, () => Sample("ba", 2), () => Sample("dma", 3),
                alarmClock => events.Add($"alarm:{alarmClock}"));
        }

        clock.Step(3);

        AssertDispatch(sourceOrdered, events);
    }

    /// <summary>Compare callback identity, clock, and order as one sequence.</summary>
    private static void AssertDispatch(bool sourceOrdered, IReadOnlyList<string> actual) =>
        Assert.Equal(sourceOrdered ? SourceOrdered : Ordinary, actual);

    /// <summary>An observable clock device with a fixed phase and divisor.</summary>
    private class ClockProbe(uint id, ClockPhase phase, uint divisor, Action tick) : IClockedDevice
    {
        public DeviceId Id => new(id);
        public string Name => nameof(ClockProbe);
        public ClockPhase Phase => phase;
        public uint ClockDivisor => divisor;
        public void Tick() => tick();
        public void Reset() { }
        public void Initialize() { }
    }

    /// <summary>Record the old stealer probes so an unintended duplicate sample is visible.</summary>
    private sealed class VideoProbe(Action<string> record, Func<bool> readBa, Func<bool> readMandatory)
        : ClockProbe(1, ClockPhase.Phi1, 1, () => record("vic")), ICpuCycleStealer
    {
        public bool IsCpuCycleStolen => readBa();
        public bool IsCpuCycleStealMandatory => readMandatory();
    }

    /// <summary>Record a normal CPU transfer and the complementary hold notification.</summary>
    private sealed class CpuProbe(Action<string> record)
        : ClockProbe(2, ClockPhase.Phi2, 1, () => record("cpu")), ICpuCycleStealTarget
    {
        public bool CanStealCurrentCycle => true;
        public bool CanForceStealCurrentCycle => true;
        public bool NotifyOnStolenCycle => true;
        public void OnStolenCycle() => record("held");
    }
}
