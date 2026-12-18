namespace ViceSharp.Build.Completion;

/// <summary>
/// Typed evidence from one launched application validation pass.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionLiveRuntimeEvidence(
    string Id,
    string InvocationId,
    string ProductBinaryHash,
    bool HasProcessIdentity,
    bool HasDebugAttachSession,
    bool HasRemoteControlCapabilities,
    bool HasDraftAcceptedActiveState,
    bool HasRuntimeObservedEffects,
    bool HasReadyGeometryClockPacingWarp,
    bool HasScreenshotsAndHashes);
