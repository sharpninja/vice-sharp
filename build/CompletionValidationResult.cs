namespace ViceSharp.Build.Completion;

/// <summary>
/// Result of validating a completion manifest and its retained evidence.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionValidationResult(IReadOnlyList<CompletionValidationIssue> Issues)
{
    internal bool IsValid => Issues.Count == 0;
}
