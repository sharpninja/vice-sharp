namespace ViceSharp.Build.Completion;

/// <summary>
/// Serializable selector metadata for a test partition. The runner retains <see cref="Filter"/>
/// as its VSTest argument; this validator selects cases using the normalized category/identity
/// fields and reconciles them with complete parsed TRX identities, without interpreting VSTest syntax.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record CompletionTestSelector(
    string Filter,
    string? RequiredCategory = null,
    IReadOnlyList<string>? ExcludedCategories = null,
    IReadOnlyList<string>? ExcludedIdentities = null,
    string? IncludedIdentityPrefix = null);
