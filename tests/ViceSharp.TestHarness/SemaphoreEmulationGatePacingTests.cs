namespace ViceSharp.TestHarness;

using ViceSharp.Host.Services;
using Xunit;

/// <summary>
/// BUG-THROTTLE-001 / TEST-SYSINDEP-001.
/// The semaphore pacing fallback must compute real-time deficit from the
/// requested limiter rate, matching the VICE gate's speed semantics.
/// </summary>
public sealed class SemaphoreEmulationGatePacingTests
{
    /// <summary>
    /// TR-PACESEL-STRAT-001 ac-semaphore-no-wait-while-behind.
    /// Use case: Apply independent timer and CPU-cycle samples to the pacing assertions.
    /// Acceptance: A timer wait while the emulated clock is behind, or skipping the wait when caught up, fails.
    /// </summary>
    [Fact]
    public void Mock_semaphore_wait_assertions_reject_late_and_early_waits()
    {
        AssertSemaphoreWaits((now, cycles) => cycles >= 2000 * now);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertSemaphoreWaits((_, _) => true));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertSemaphoreWaits((_, _) => false));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertSemaphoreWaits((now, cycles) => cycles > 2000 * now));
    }

    /// <summary>TR-PACESEL-STRAT-001 ac-semaphore-no-wait-while-behind. One MHz at 200% targets two thousand clocks per millisecond.</summary>
    private static void AssertSemaphoreWaits(Func<long, long, bool> shouldWait)
    {
        Assert.False(shouldWait(100, 199999));
        Assert.True(shouldWait(100, 200000));
        Assert.True(shouldWait(100, 200001));
        Assert.False(shouldWait(101, 200001));
    }

    /// <summary>
    /// TR-PACESEL-STRAT-001 ac-semaphore-no-wait-while-behind.
    /// Use case: The live desktop limiter makes its decision from the clock after the batch.
    /// Acceptance: The exact 200% clock target enables timer wait, while one clock of debt continues.
    /// </summary>
    [Fact]
    public void Semaphore_waits_at_or_ahead_of_its_rate_after_each_batch()
    {
        AssertSemaphoreWaits((now, cycles) => SemaphoreEmulationGate.ShouldWaitAtLatestCycle(
            1_000_000, 200, 1_000, 0, 0, now, cycles));
    }

    /// <summary>
    /// FR-PACESEL-001 / TR-PACESEL-STRAT-001 / BUG-THROTTLE-001 / TEST-SYSINDEP-001.
    /// Use case: true-drive IEC LOAD is sensitive to pump fragmentation. The Semaphore gate
    ///   must advance one full paced quantum even when the persistent anchor says the master
    ///   clock is exactly on pace; otherwise the worker alternates tiny deficit-only advances
    ///   with waits and can under-feed the host/drive protocol path.
    /// Acceptance: at 1 MHz and 100%, an on-pace tick still advances the 2 ms quantum.
    /// </summary>
    [Fact]
    public void LimitedAdvance_OnPaceStillAdvancesOnePacedQuantum()
    {
        var advance = SemaphoreEmulationGate.ComputeLimitedAdvanceCycles(
            frequencyHz: 1_000_000,
            limiterRatePercent: 100,
            swFreq: 1_000,
            anchorWall: 0,
            anchorCycle: 0,
            now: 2,
            totalCycles: 2_000,
            out var resync);

        Assert.False(resync);
        Assert.Equal(2_000, advance);
    }

    /// <summary>
    /// FR-PACESEL-001 / TR-PACESEL-STRAT-001 / BUG-THROTTLE-001 / TEST-SYSINDEP-001.
    /// Use case: the Semaphore strategy must honor the limiter when computing its fixed
    ///   look-ahead quantum, matching the requested speed rather than always feeding a
    ///   full-speed slice.
    /// Acceptance: at 1 MHz and 50%, the 2 ms quantum is 1,000 cycles.
    /// </summary>
    [Fact]
    public void LimitedAdvance_QuantumUsesLimiterRatePercent()
    {
        var advance = SemaphoreEmulationGate.ComputeLimitedAdvanceCycles(
            frequencyHz: 1_000_000,
            limiterRatePercent: 50,
            swFreq: 1_000,
            anchorWall: 0,
            anchorCycle: 0,
            now: 2,
            totalCycles: 1_000,
            out var resync);

        Assert.False(resync);
        Assert.Equal(1_000, advance);
    }

    /// <summary>
    /// FR-PACESEL-001 / TR-PACESEL-STRAT-001 / BUG-THROTTLE-001 / TEST-SYSINDEP-001.
    /// Use case: if a user selects the Semaphore strategy and sets the limiter
    ///   below 100%, the emulated clock must advance at that requested fraction
    ///   rather than silently running at full speed.
    /// Acceptance: 100 ms of wall time at 1 MHz and a 50% limiter produces a
    ///   50,000-cycle deficit, not the 100,000-cycle full-speed deficit.
    /// </summary>
    [Fact]
    public void Deficit_UsesLimiterRatePercent()
    {
        var deficit = SemaphoreEmulationGate.ComputeRealtimeDeficit(
            frequencyHz: 1_000_000,
            limiterRatePercent: 50,
            swFreq: 1_000,
            anchorWall: 0,
            anchorCycle: 0,
            now: 100,
            totalCycles: 0,
            out var resync);

        Assert.False(resync);
        Assert.Equal(50_000, deficit);
    }
}
