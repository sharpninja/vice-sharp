
namespace ViceSharp.TestHarness.Multisystem;

using ViceSharp.Abstractions;


/// <summary>
/// Counting test-double for IClock. Records Step() calls, Reset() calls,
/// and registered device counts. FrequencyHz is settable at construction
/// so coordinator tests can pin precise host:peripheral ratios.
/// </summary>
/// <remarks>2026-12-12: FR-SYSINDEP-001; TR-SYS-SCHED-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal sealed class TestClock : IClock
{
    /// <summary>Initializes the existing contract fixture.</summary>
    /// <param name="frequencyHz">The existing frequencyHz input.</param>
    /// <remarks>2026-12-12: FR-SYSINDEP-001; TR-SYS-SCHED-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    public TestClock(long frequencyHz)
    {
        FrequencyHz = frequencyHz;
    }

    public long FrequencyHz { get; }

    public long TotalCycles { get; private set; }

    public int ResetCount { get; private set; }

    public int RegisterCount { get; private set; }

    public int UnregisterCount { get; private set; }

    public void Step()
    {
        TotalCycles++;
    }

    public void Step(long cycles)
    {
        TotalCycles += cycles;
    }

    public void Register(IClockedDevice device) => RegisterCount++;

    public void Unregister(IClockedDevice device) => UnregisterCount++;

    public void Reset()
    {
        ResetCount++;
        TotalCycles = 0;
    }
}
