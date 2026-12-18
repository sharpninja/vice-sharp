namespace ViceSharp.Build.Completion;

/// <summary>
/// A required file or binary used by completion validation.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionArtifactRequirement(
    string Id,
    string Path,
    bool MustBeNonEmpty,
    bool MustBeLoadable);
