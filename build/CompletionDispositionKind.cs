namespace ViceSharp.Build.Completion;

/// <summary>
/// Describes why a discovered test identity is not executed by a completion partition.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal enum CompletionDispositionKind
{
    IntentionalManual,
    Unresolved,
}
