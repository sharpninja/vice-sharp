namespace ViceSharp.Avalonia.Persistence;

/// <summary>Per-session runtime state: attached media + selected keyboard map.</summary>
/// <remarks>2026-12-12, FR-CFG-001 ac-01. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed record PersistedTransient(
    IReadOnlyList<PersistedAttachment> Attachments,
    string? KeyboardMapId,
    string? KeyboardMapSourcePath);
