using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class MachineInfo
{
    public string? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string VideoStandard { get; set; } = string.Empty;
    public long MasterClockHz { get; set; }
    public string ResetVector { get; set; } = "0xFFFC";
}
