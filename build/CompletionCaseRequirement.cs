namespace ViceSharp.Build.Completion;

/// <summary>
/// A required discovered test method or data case. A method identity includes only that exact
/// method and its parenthesized theory cases, never another method with a similar name.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionCaseRequirement(
    string IdentityPrefix,
    int MinimumDiscoveredCases);
