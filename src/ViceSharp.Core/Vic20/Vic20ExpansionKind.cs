namespace ViceSharp.Core.Vic20;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// VIC-20 expansion sizes (kilobytes of expansion pack, not total system RAM).
/// Convenience presets over <see cref="Vic20RamBlocks"/> (xvic -memory).
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public enum Vic20ExpansionKind
{
    Unexpanded = 0,
    Exp3K = 3,
    Exp8K = 8,
    Exp16K = 16,
    Exp24K = 24,
    Exp32K = 32,
}
