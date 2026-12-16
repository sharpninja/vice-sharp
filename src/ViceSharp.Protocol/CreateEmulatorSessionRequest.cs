namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record CreateEmulatorSessionRequest(
    string ArchitectureId = "minimal",
    string DisplayName = "",
    bool TrueDrive = false,
    int TrueDriveDevice = 8,
    string TrueDriveDiskImagePath = "",
    /// <summary>xvic -memory style VIC-20 expansion (none/3k/8k/16k/24k/all or 0,1,2,3,5 / 04,20,40,60,a0). Ignored for non-VIC-20.</summary>
    string Vic20MemorySpec = "");
