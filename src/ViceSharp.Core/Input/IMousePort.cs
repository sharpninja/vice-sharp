using ViceSharp.Abstractions;

namespace ViceSharp.Core.Input;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// C64 Digital Joystick Port implementation.
/// </summary>
/// <summary>
/// FR-INP-003. A mouse port accepts host pointer deltas.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-INP-006 ac-7. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public interface IMousePort
{
    /// <summary>Apply host pointer deltas to the pot position.</summary>
    void ApplyDelta(int deltaX, int deltaY);
}
