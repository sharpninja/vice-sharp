namespace ViceSharp.Build.Completion;

/// <summary>
/// File evidence retained by a completion run.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionFileEvidence(
    string Path,
    bool Exists,
    long Length,
    bool IsValid,
    bool IsLoadable,
    string Hash);
