using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.Adhoc;

/// <summary>
/// Internal post-validation representation of an ad-hoc machine. All numeric
/// values are resolved and all references are checked before this plan is
/// produced.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class AdhocMachinePlan
{
    public required IReadOnlyList<AdhocMemoryRegionPlan> Regions { get; init; }
    public required IReadOnlyList<AdhocChipPlan> Chips { get; init; }
    public required IReadOnlyList<AdhocInterruptLinePlan> InterruptLines { get; init; }
}
