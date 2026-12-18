namespace ViceSharp.Core.Vic20;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// VIC-20 system RAM expansion blocks (VICE RAMBlock0/1/2/3/5 / xvic -memory).
/// </summary>
/// <remarks>
/// FR-VIC20-002. Aligns with VICE <c>vic20-cmdline-options.c</c> cmdline_memory:
/// BLK0 $0400-$0FFF, BLK1 $2000-$3FFF, BLK2 $4000-$5FFF, BLK3 $6000-$7FFF,
/// BLK5 $A000-$BFFF. Base low RAM and main $1000-$1FFF are always installed.
/// </remarks>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[Flags]
public enum Vic20RamBlocks : byte
{
    None = 0,
    /// <summary>BLK0 / 3k: $0400-$0FFF.</summary>
    Blk0 = 1 << 0,
    /// <summary>BLK1 / 8k: $2000-$3FFF.</summary>
    Blk1 = 1 << 1,
    /// <summary>BLK2: $4000-$5FFF.</summary>
    Blk2 = 1 << 2,
    /// <summary>BLK3: $6000-$7FFF.</summary>
    Blk3 = 1 << 3,
    /// <summary>BLK5: $A000-$BFFF.</summary>
    Blk5 = 1 << 4,
    /// <summary>All expansion blocks (xvic -memory all).</summary>
    All = Blk0 | Blk1 | Blk2 | Blk3 | Blk5,
}
