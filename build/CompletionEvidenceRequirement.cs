namespace ViceSharp.Build.Completion;

/// <summary>
/// A required non-test evidence entry.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionEvidenceRequirement(
    string Id,
    CompletionEvidenceKind Kind);
