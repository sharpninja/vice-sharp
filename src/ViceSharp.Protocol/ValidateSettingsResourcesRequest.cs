namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record ValidateSettingsResourcesRequest(
    string SessionId,
    LimiterSettingsDto? Limiter = null,
    DisplaySettingsDto? Display = null,
    InputSettingsDto? Input = null,
    AudioSettingsDto? Audio = null,
    ResourceSettingsDto? Resources = null);
