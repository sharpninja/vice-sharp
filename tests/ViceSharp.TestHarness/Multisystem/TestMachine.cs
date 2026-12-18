
namespace ViceSharp.TestHarness.Multisystem;

using ViceSharp.Abstractions;


/// <summary>
/// Minimal IMachine test-double for coordinator tests. Wraps a TestClock and
/// counts Reset() calls. Bus/Devices/Architecture throw - the coordinator only
/// touches Clock and Reset under test, so this surface is enough.
/// </summary>
/// <remarks>2026-12-12: FR-SYSINDEP-001; TR-SYS-SCHED-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal sealed class TestMachine : IMachine
{
    /// <summary>Initializes the existing contract fixture.</summary>
    /// <param name="frequencyHz">The existing frequencyHz input.</param>
    /// <remarks>2026-12-12: FR-SYSINDEP-001; TR-SYS-SCHED-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    public TestMachine(long frequencyHz)
    {
        Clock = new TestClock(frequencyHz);
    }

    public TestClock Clock { get; }

    IClock IMachine.Clock => Clock;

    public IBus Bus => throw new NotSupportedException();

    public IDeviceRegistry Devices => throw new NotSupportedException();

    public IArchitectureDescriptor Architecture => throw new NotSupportedException();

    public int ResetCount { get; private set; }

    public void RunFrame() => throw new NotSupportedException();

    public void StepInstruction() => throw new NotSupportedException();

    public MachineState GetState() => new();

    public void Reset()
    {
        ResetCount++;
        Clock.Reset();
    }
}
