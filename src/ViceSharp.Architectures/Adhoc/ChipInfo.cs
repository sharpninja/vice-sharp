using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class ChipInfo
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? Role { get; set; }
    public string? BaseAddress { get; set; }
    public string? IrqLine { get; set; }
    public string? NmiLine { get; set; }
    public int? CyclesPerLine { get; set; }
    public int? RasterLines { get; set; }
}
