namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record UpdateSettingsRequest(
    string SessionId,
    LimiterSettingsDto? Limiter = null,
    DisplaySettingsDto? Display = null,
    InputSettingsDto? Input = null,
    string ProfileId = "",
    bool RestartSession = false,
    AudioSettingsDto? Audio = null,
    ResourceSettingsDto? Resources = null,
    /// <summary>xvic -memory style VIC-20 expansion; null means leave unchanged.</summary>
    string? Vic20MemorySpec = null,
    string? FileSystemIecRootPath = null,
    int? FileSystemIecUnit = null,
    string? Vic20ExpansionCartKind = null,
    bool? Vic20ExpansionWriteBack = null,
    string? Vic20ExpansionConfigPreset = null,
    /// <summary>
    /// When display changes, including the palette, take effect.
    /// "frame" means the next frame boundary rather than mid-frame.
    /// </summary>
    string ApplyAt = "frame");
