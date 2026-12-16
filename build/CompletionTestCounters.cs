namespace ViceSharp.Build.Completion;

/// <summary>
/// Normalized TRX counters.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionTestCounters(
    int Total,
    int Executed,
    int Passed,
    int Failed,
    int Skipped,
    int Aborted,
    int Error,
    int Timeout,
    int NotExecuted,
    int Inconclusive);
