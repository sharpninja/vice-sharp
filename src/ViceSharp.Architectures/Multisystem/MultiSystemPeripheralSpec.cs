namespace ViceSharp.Architectures.Multisystem;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class MultiSystemPeripheralSpec
{
    public string? Id { get; set; }
    public string? Role { get; set; }
    public string? Fidelity { get; set; }
    public string? Kind { get; set; }
    public int? DeviceNumber { get; set; }
    public string? DiskImagePath { get; set; }
    public string? YamlPath { get; set; }
    public string? YamlInline { get; set; }
    public List<MultiSystemBusAttachment>? BusAttachments { get; set; }
}
