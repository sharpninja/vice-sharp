namespace ViceSharp.Build.Completion;

/// <summary>
/// Evidence for a build, publish, or audit command.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionCommandEvidence(
    string Id,
    string InvocationId,
    int ExitCode,
    CompletionFileEvidence StandardOutput,
    CompletionFileEvidence StandardError,
    CompletionFileEvidence? OutputArtifact,
    CompletionTestCounters? TestCounters);
