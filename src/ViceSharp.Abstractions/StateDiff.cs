namespace ViceSharp.Abstractions;

/// <summary>
/// Result of state comparison between managed and native implementations
/// </summary>
/// <remarks>2026-12-12: Declare the existing sequential snapshot layout explicitly for the analyzer.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct StateDiff
{
    public long Cycle { get; init; }
    public MachineState Expected { get; init; }
    public MachineState Actual { get; init; }
}
