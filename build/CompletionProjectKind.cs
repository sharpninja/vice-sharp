namespace ViceSharp.Build.Completion;

/// <summary>
/// Describes whether a discovered project contributes executable tests.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal enum CompletionProjectKind
{
    Test,
    NonTest,
}
