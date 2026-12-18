namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record MediaAttachmentDto(
    MediaSlot Slot,
    string FilePath,
    string DisplayName,
    bool IsAttached,
    bool IsReadOnly,
    bool AppliedToRuntime,
    string Error = "");
