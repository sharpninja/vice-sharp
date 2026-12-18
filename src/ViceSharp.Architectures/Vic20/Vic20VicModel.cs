using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;

namespace ViceSharp.Architectures.Vic20;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// VIC chip revision used by a VIC-20 profile (maps to <see cref="IMachineProfile.VicIIModel"/> string).
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public enum Vic20VicModel
{
    /// <summary>MOS 6561 PAL.</summary>
    Mos6561,

    /// <summary>MOS 6560 NTSC.</summary>
    Mos6560
}
