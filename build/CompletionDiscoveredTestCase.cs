namespace ViceSharp.Build.Completion;

/// <summary>
/// One discovered test case with its project and category metadata.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionDiscoveredTestCase(
    string Identity,
    string ProjectPath,
    IReadOnlyList<string> Categories);
