using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public enum C64VicIIModel
{
    Mos6569,
    Mos6569R1,
    Mos6567R56A,
    Mos6567R8,
    Mos6572,
    Mos8565,
    Mos8562
}
