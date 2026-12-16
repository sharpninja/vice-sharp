namespace ViceSharp.Abstractions;

/// <summary>
/// Type of interrupt.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IInterruptLine.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public enum InterruptType
{
    /// <summary>Maskable Interrupt Request</summary>
    Irq = 1,
    
    /// <summary>Non-Maskable Interrupt</summary>
    Nmi = 2,
    
    /// <summary>Reset line</summary>
    Reset = 3
}
