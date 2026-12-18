namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record SettingApplyDiagnosticDto(
    string Setting,
    SettingApplyScope Scope,
    bool AppliedLive,
    bool RestartRequired,
    string Message);
