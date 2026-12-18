namespace ViceSharp.Build.Completion;

/// <summary>
/// Final artifact provenance for the completion invocation.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionFinalArtifacts(
    string ProductBinaryHash,
    IReadOnlyDictionary<string, string> TestAssemblyHashes,
    IReadOnlyDictionary<string, string> NativeLibraryHashes,
    IReadOnlyList<CompletionFileEvidence> Files);
