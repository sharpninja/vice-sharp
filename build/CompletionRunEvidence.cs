namespace ViceSharp.Build.Completion;

/// <summary>
/// All evidence submitted for one CompletionTest invocation.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionRunEvidence(
    string InvocationId,
    CompletionFinalArtifacts FinalArtifacts,
    IReadOnlyList<CompletionDiscoveryEvidence> Discoveries,
    IReadOnlyList<CompletionTestPartitionEvidence> TestPartitions,
    IReadOnlyList<CompletionCommandEvidence> Commands,
    IReadOnlyList<CompletionLiveRuntimeEvidence> LiveRuntimePasses,
    IReadOnlyList<CompletionAiReviewEvidence> AiReviews,
    IReadOnlyList<CompletionPriorPartitionExecution> PriorPartitionExecutions);
