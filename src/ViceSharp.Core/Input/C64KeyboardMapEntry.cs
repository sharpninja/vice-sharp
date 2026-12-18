using ViceSharp.Abstractions;

namespace ViceSharp.Core.Input;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): FR-INP-006 ac-7. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record C64KeyboardMapEntry(
    string Key,
    byte Row,
    byte Column,
    int ShiftFlags,
    IReadOnlyList<byte> KeyCodes);
