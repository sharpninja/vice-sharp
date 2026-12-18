namespace ViceSharp.Avalonia.Persistence;

/// <summary>One attached medium to re-apply on startup.</summary>
/// <remarks>2026-12-12, FR-CFG-001 ac-01. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed record PersistedAttachment(
    string Slot,
    string FilePath,
    bool IsReadOnly,
    bool TrueDrive);
