namespace ViceSharp.Abstractions;

/// <summary>
/// Serializable machine state snapshot
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IViceNative.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct MachineState
{
    // CPU Registers
    public byte A { get; init; }
    public byte X { get; init; }
    public byte Y { get; init; }
    public byte S { get; init; }
    public byte P { get; init; }
    public ushort PC { get; init; }

    // Cycle counter
    public long Cycle { get; init; }
}
