namespace ViceSharp.Build.Completion;

/// <summary>
/// Describes the evidence contract for a non-test completion step.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal enum CompletionEvidenceKind
{
    Command,
    LiveRuntime,
    AiReview,
}
