using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class MemoryInfo
{
    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the existing public mutable List property used to build and serialize profile memory regions. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<MemoryRegionInfo> Regions { get; set; } = [];
}
