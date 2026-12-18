namespace ViceSharp.Build.Completion;

/// <summary>
/// Test discovery evidence tied to a final test assembly and product binaries.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionDiscoveryEvidence(
    string ProjectPath,
    string InvocationId,
    string TestAssemblyHash,
    string ProductBinaryHash,
    IReadOnlyDictionary<string, string> NativeLibraryHashes,
    IReadOnlyList<CompletionDiscoveredTestCase> Cases);
