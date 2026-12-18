namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record KeyStateDto(
    string Key,
    bool IsPressed,
    bool AppliedToRuntime,
    string PhysicalKey = "",
    string Text = "",
    int Modifiers = 0);
