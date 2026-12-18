namespace ViceSharp.Abstractions;

/// <summary>
/// CIA resume state exported by the native shim (TR-LOCKSTEP-VSF-001):
/// everything a managed MOS 6526 needs to resume a .vsf mid-run - the port
/// output latches and data directions, the LIVE timer counters (ciat_read_timer)
/// with their reload latches (ciat_read_latch), the control registers, the
/// latched interrupt flags, and the ICR interrupt-enable mask from the low
/// seven bits of the CIA ICR register.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IViceNative.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct NativeCiaState
{
    /// <summary>Port A output latch ($DC00 written value).</summary>
    public byte PortA { get; init; }

    /// <summary>Port B output latch ($DC01 written value).</summary>
    public byte PortB { get; init; }

    /// <summary>Port A data direction ($DC02).</summary>
    public byte DdrA { get; init; }

    /// <summary>Port B data direction ($DC03).</summary>
    public byte DdrB { get; init; }

    /// <summary>Timer A live counter.</summary>
    public ushort TimerA { get; init; }

    /// <summary>Timer B live counter.</summary>
    public ushort TimerB { get; init; }

    /// <summary>Timer A reload latch.</summary>
    public ushort TimerALatch { get; init; }

    /// <summary>Timer B reload latch.</summary>
    public ushort TimerBLatch { get; init; }

    /// <summary>Control register A ($DC0E).</summary>
    public byte Cra { get; init; }

    /// <summary>Control register B ($DC0F).</summary>
    public byte Crb { get; init; }

    /// <summary>Latched interrupt flags (ICR read side).</summary>
    public byte InterruptFlags { get; init; }

    /// <summary>ICR interrupt-enable mask (write side).</summary>
    public byte IrqMask { get; init; }
}
