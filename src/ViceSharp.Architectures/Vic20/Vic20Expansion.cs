using CoreLayout = ViceSharp.Core.Vic20.Vic20MemoryLayout;
using CoreExpansion = ViceSharp.Core.Vic20.Vic20ExpansionKind;
using CoreBlocks = ViceSharp.Core.Vic20.Vic20RamBlocks;

namespace ViceSharp.Architectures.Vic20;

/// <summary>
/// VIC-20 RAM expansion configuration (aliases Core expansion kind).
/// </summary>
/// <remarks>FR-VIC20-002.</remarks>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public enum Vic20Expansion
{
    Unexpanded = 0,
    Exp3K = 3,
    Exp8K = 8,
    Exp16K = 16,
    Exp24K = 24,
    Exp32K = 32,
}
