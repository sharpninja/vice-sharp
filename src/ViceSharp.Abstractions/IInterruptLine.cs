namespace ViceSharp.Abstractions;

/// <summary>
/// Represents a physical interrupt line (IRQ or NMI) with open-drain
/// semantics. The line is active-low: it is asserted when any source
/// pulls it low, and deasserted only when all sources release.
/// </summary>
public interface IInterruptLine
{
    /// <summary>Assert (pull low) the interrupt line from the given source.</summary>
    void Assert(IInterruptSource source);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06 and
    /// FR-CIA-007 ac-01. Assert the line at the device's source clock.
    /// </summary>
    void Assert(IInterruptSource source, long sourceClock) => Assert(source);

    /// <summary>Deassert (release) the interrupt line from the given source.</summary>
    void Release(IInterruptSource source);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-06. Release a
    /// source at its clock so the CPU can age the retained IRQ.
    /// </summary>
    void Release(IInterruptSource source, long sourceClock) => Release(source);

    /// <summary>True when at least one source is asserting the line.</summary>
    bool IsAsserted { get; }

    /// <summary>The type of interrupt this line carries.</summary>
    InterruptType Type { get; }
}
