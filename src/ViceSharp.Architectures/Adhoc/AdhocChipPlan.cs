using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class AdhocChipPlan
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required AdhocChipType Type { get; init; }
    public DeviceRole? Role { get; init; }
    public ushort? BaseAddress { get; init; }
    public string? IrqLineId { get; init; }
    public string? NmiLineId { get; init; }
}
