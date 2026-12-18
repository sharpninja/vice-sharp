namespace ViceSharp.Build.Completion;

/// <summary>
/// An exact test-method disposition outside executable product coverage.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionMethodDisposition(
    string TestIdentity,
    CompletionDispositionKind Kind,
    bool IsExactMethod,
    string Reason);
