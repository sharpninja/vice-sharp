namespace ViceSharp.Abstractions;

/// <remarks>2026-12-12: Declaration copied from IStateComparable.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public static class StateComparisonExtensions
{
    public static StateDiff CompareTo(this MachineState expected, MachineState actual)
    {
        return new StateDiff
        {
            Cycle = expected.Cycle,
            Expected = expected,
            Actual = actual
        };
    }
}