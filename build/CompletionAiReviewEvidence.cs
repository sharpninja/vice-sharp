namespace ViceSharp.Build.Completion;

/// <summary>
/// Durable evidence for one hostile AI review.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionAiReviewEvidence(
    string Id,
    string InvocationId,
    string Model,
    string Effort,
    string Status,
    CompletionFileEvidence Artifact,
    string Verdict);
