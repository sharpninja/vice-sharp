namespace ViceSharp.Abstractions;

/// <summary>
/// CPU register state snapshot.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMonitor.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct RegisterSnapshot
{
    /// <summary>Accumulator register</summary>
    public byte A { get; init; }
    
    /// <summary>X index register</summary>
    public byte X { get; init; }
    
    /// <summary>Y index register</summary>
    public byte Y { get; init; }
    
    /// <summary>Stack pointer</summary>
    public byte S { get; init; }
    
    /// <summary>Processor status flags</summary>
    public byte P { get; init; }
    
    /// <summary>Program counter</summary>
    public ushort PC { get; init; }
}
