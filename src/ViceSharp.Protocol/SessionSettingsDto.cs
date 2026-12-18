namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record SessionSettingsDto(
    string ProfileId,
    LimiterSettingsDto Limiter,
    DisplaySettingsDto Display,
    InputSettingsDto Input,
    AudioSettingsDto? Audio = null,
    ResourceSettingsDto? Resources = null,
    /// <summary>xvic -memory style VIC-20 expansion; empty when not VIC-20 or default unexpanded.</summary>
    string Vic20MemorySpec = "",
    /// <summary>Host directory for uIEC/fsdevice filesystem IEC unit (empty = detached).</summary>
    string FileSystemIecRootPath = "",
    /// <summary>IEC unit number for filesystem device (8-11). Default 9.</summary>
    int FileSystemIecUnit = 9,
    /// <summary>Attached VIC-20 expansion cart kind: none, fe3, ultimem, megacart.</summary>
    string Vic20ExpansionCartKind = "none",
    /// <summary>Write-back for FE3/Ultimem/Mega-Cart image.</summary>
    bool Vic20ExpansionWriteBack = false,
    /// <summary>Configuration preset id for the attached expansion cart.</summary>
    string Vic20ExpansionConfigPreset = "start");
