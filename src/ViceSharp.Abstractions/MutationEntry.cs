namespace ViceSharp.Abstractions;

/// <summary>
/// Single mutation entry representing a state change.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMutationQueue.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct MutationEntry
{
    public DeviceId Source { get; }
    public ushort Address { get; }
    public byte OldValue { get; }
    public byte NewValue { get; }
    public ulong Cycle { get; }

    public MutationEntry(DeviceId source, ushort address, byte oldValue, byte newValue, ulong cycle)
    {
        Source = source;
        Address = address;
        OldValue = oldValue;
        NewValue = newValue;
        Cycle = cycle;
    }
}
