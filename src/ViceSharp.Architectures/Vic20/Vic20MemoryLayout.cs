using CoreLayout = ViceSharp.Core.Vic20.Vic20MemoryLayout;
using CoreExpansion = ViceSharp.Core.Vic20.Vic20ExpansionKind;
using CoreBlocks = ViceSharp.Core.Vic20.Vic20RamBlocks;

namespace ViceSharp.Architectures.Vic20;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Architecture-layer facade over <see cref="CoreLayout"/> (xvic RAM blocks).
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class Vic20MemoryLayout
{
    public const ushort UnexpandedScreenBase = CoreLayout.UnexpandedScreenBase;

    public static CoreBlocks ToBlocks(Vic20Expansion expansion)
        => CoreLayout.ToBlocks((CoreExpansion)(int)expansion);

    public static bool IsInstalledRam(Vic20Expansion expansion, ushort address)
        => CoreLayout.IsInstalledRam(ToBlocks(expansion), address);

    public static bool IsInstalledRam(CoreBlocks blocks, ushort address)
        => CoreLayout.IsInstalledRam(blocks, address);

    public static IReadOnlyList<(ushort Start, ushort End)> ExpansionRegions(Vic20Expansion expansion)
        => CoreLayout.ExpansionRegions(ToBlocks(expansion));

    public static IReadOnlyList<(ushort Start, ushort End)> ExpansionRegions(CoreBlocks blocks)
        => CoreLayout.ExpansionRegions(blocks);
}
