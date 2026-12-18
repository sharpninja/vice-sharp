namespace ViceSharp.Build.Completion;

/// <summary>
/// One partition execution retained from an earlier completion invocation.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionPriorPartitionExecution(
    string InvocationId,
    string PartitionId);
