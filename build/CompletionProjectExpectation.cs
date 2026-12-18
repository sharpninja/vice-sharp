namespace ViceSharp.Build.Completion;

/// <summary>
/// A repository project that must be reconciled by the completion manifest.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionProjectExpectation(
    string ProjectPath,
    CompletionProjectKind Kind);
