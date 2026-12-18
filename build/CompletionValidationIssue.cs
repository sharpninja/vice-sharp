namespace ViceSharp.Build.Completion;

/// <summary>
/// One completion-manifest defect.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionValidationIssue(string Code, string Message);
