namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class AdhocMachineSection
{
    public string? Name { get; set; }
    public string? VideoStandard { get; set; }
    public long? MasterClockHz { get; set; }
    public string? ResetVector { get; set; }
}
