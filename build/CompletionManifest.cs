namespace ViceSharp.Build.Completion;

/// <summary>
/// The machine-readable completion contract.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionManifest(
    IReadOnlyList<CompletionProjectExpectation> Projects,
    IReadOnlyList<CompletionPartitionExpectation> Partitions,
    IReadOnlyList<CompletionMethodDisposition> MethodDispositions,
    IReadOnlyList<CompletionCaseRequirement> CaseRequirements,
    IReadOnlyList<CompletionArtifactRequirement> ArtifactRequirements,
    IReadOnlyList<CompletionEvidenceRequirement> EvidenceRequirements);
