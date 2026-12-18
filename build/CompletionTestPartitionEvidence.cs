namespace ViceSharp.Build.Completion;

/// <summary>
/// Evidence for one test partition.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionTestPartitionEvidence(
    string PartitionId,
    string InvocationId,
    string TestAssemblyHash,
    string ProductBinaryHash,
    IReadOnlyDictionary<string, string> NativeLibraryHashes,
    CompletionFileEvidence Trx,
    CompletionFileEvidence StandardOutput,
    CompletionFileEvidence DiagnosticLog,
    CompletionTestCounters Counters,
    IReadOnlyList<string> ExecutedCaseIdentities,
    int ExitCode,
    CompletionFileEvidence StandardError);
