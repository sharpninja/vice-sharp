namespace ViceSharp.Architectures.Adhoc;

/// <summary>
/// Raw YAML/JSON shape for an ad-hoc machine architecture document.
/// This type maps 1:1 to the schema described in
/// <c>docs/schemas/machine-architecture.schema.md</c>; semantic validation
/// is performed by <see cref="AdhocMachineYamlLoader"/>.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class AdhocMachineDocument
{
    public int? SchemaVersion { get; set; }

    public AdhocMachineSection? Machine { get; set; }

    public AdhocMemorySection? Memory { get; set; }

    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the existing nullable public List property of the machine-profile input document. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<AdhocChipDefinition>? Chips { get; set; }

    /// <remarks>2026-12-12, FR-PRF-001: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016", Justification = "2026-12-12, FR-PRF-001: Preserve the existing nullable public List property of the machine-profile input document. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public List<AdhocInterruptLineDefinition>? InterruptLines { get; set; }
}
