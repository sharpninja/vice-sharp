using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;

/// <summary>
/// Serialization entity for a machine-definition YAML document (schema v1 plus
/// the variant extensions: machine.id, systemCore, chip model/raster, rom).
/// Populated from a profile and written with YamlDotNet's source-generated
/// (AOT/trim-safe) serializer - see <see cref="MachineDefinitionYamlContext"/>.
/// Property names map to YAML keys via the camelCase naming convention;
/// nullable members are omitted when null so optional fields don't emit keys.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class MachineDefinitionDocument
{
    public int SchemaVersion { get; set; } = 1;
    public MachineInfo Machine { get; set; } = new();
    public SystemCoreInfo? SystemCore { get; set; }
    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the public concrete collection property consumed by the existing machine-profile schema and callers. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<InterruptLineInfo> InterruptLines { get; set; } = [];
    public MemoryInfo Memory { get; set; } = new();
    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the public concrete collection property consumed by the existing machine-profile schema and callers. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<ChipInfo> Chips { get; set; } = [];
}
