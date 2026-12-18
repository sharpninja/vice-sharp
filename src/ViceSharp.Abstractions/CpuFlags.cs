namespace ViceSharp.Abstractions;

/// <summary>
/// CPU Status register flags
/// </summary>
/// <remarks>2026-12-12: Declaration copied from ICpu.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[Flags]
public enum CpuFlags : byte
{
    Carry = 1 << 0,
    Zero = 1 << 1,
    InterruptDisable = 1 << 2,
    Decimal = 1 << 3,
    Break = 1 << 4,
    Unused = 1 << 5,
    Overflow = 1 << 6,
    Negative = 1 << 7
}
