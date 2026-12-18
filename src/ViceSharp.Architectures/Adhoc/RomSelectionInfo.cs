using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class RomSelectionInfo
{
    public string System { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    /// <summary>A single pinned ROM dump (variant definitions). Mutually exclusive with Candidates.</summary>
    public string? File { get; set; }

    /// <summary>Ordered candidate dumps, most-preferred first (generic/fallback definitions).</summary>
    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the existing nullable public List property and ordered ROM fallback candidates. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<string>? Candidates { get; set; }
}
