using YamlDotNet.Serialization;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
[YamlSerializable]
public sealed class SystemCoreInfo
{
    public string Board { get; set; } = string.Empty;
    public string BusPolicy { get; set; } = string.Empty;
    public string AddressDecoderPolicy { get; set; } = string.Empty;
    public bool KeyboardConnected { get; set; }
    public bool TapePortConnected { get; set; }
    public bool IecBusConnected { get; set; }
    public bool Cia2Connected { get; set; }
    public bool CartridgeBootExpected { get; set; }
}
