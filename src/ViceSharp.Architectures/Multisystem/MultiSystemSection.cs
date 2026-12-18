namespace ViceSharp.Architectures.Multisystem;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class MultiSystemSection
{
    public MultiSystemMachineSpec? Host { get; set; }
    public List<MultiSystemPeripheralSpec>? Peripherals { get; set; }
    public List<MultiSystemCartExtensionSpec>? CartExtensions { get; set; }
    public List<MultiSystemBusSpec>? Buses { get; set; }
}
