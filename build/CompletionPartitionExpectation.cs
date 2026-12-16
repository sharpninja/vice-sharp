namespace ViceSharp.Build.Completion;

/// <summary>
/// One executable partition of a test project.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionPartitionExpectation(
    string Id,
    string ProjectPath,
    CompletionTestSelector Selector,
    bool IsPaid = false,
    int? FixedExpectedCount = null);
