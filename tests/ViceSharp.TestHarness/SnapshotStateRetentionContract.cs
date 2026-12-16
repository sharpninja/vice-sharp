using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-12, FR-SNP-002/ac-9: shared, provider-independent assertions for
/// previous managed snapshot-state release. These assertions impose no heap-size
/// or performance budget and do not claim to measure native process-static memory.
/// </summary>
/// <remarks>2026-12-12, FR-SNP-002 ac-9. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
internal static class SnapshotStateRetentionContract
{
    internal const int Repetitions = 8;

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Required separately observed ownership roots.</summary>
    internal static IReadOnlyList<string> RequiredRoots { get; } =
        ["prepared", "state", "state.Ram", "rollback", "rollback.payload"];

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. One object identity observed after collection.
    /// CurrentOwnerPath is admissible only for a zero-length array whose identity
    /// the provider also finds in the current restore graph.
    /// </summary>
    internal sealed record ObjectLiveness(string Path, string TypeName, int? ArrayLength,
        bool IsAlive, string? CurrentOwnerPath = null);

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Preserve the capture inventory independently
    /// of the measured rows so omitted or duplicated observations fail closed.
    /// </summary>
    internal sealed record ReleaseObservation(IReadOnlyList<string> CapturedPaths,
        IReadOnlyList<ObjectLiveness> Objects, IReadOnlyList<string> CurrentPaths);

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Prove restore happened while the same live receiver remained registered.</summary>
    internal sealed record RestoreObservation(string Profile, int Iteration, ulong Generation,
        bool SameMachine, bool SameRegisteredSession, IReadOnlyList<string> CapturedPaths);

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Prevent an empty measurement or a destroyed
    /// receiver from masquerading as release after a real repeated restore.
    /// </summary>
    internal static void AssertRestored(string profile, int iteration, RestoreObservation actual)
    {
        Assert.Equal(profile, actual.Profile);
        Assert.Equal(iteration, actual.Iteration);
        Assert.Equal((ulong)(iteration + 1), actual.Generation);
        Assert.True(actual.SameMachine, "The current machine must remain alive.");
        Assert.True(actual.SameRegisteredSession, "The same session must remain registered.");
        foreach (string root in RequiredRoots)
            Assert.Contains(root, actual.CapturedPaths, global::System.StringComparer.Ordinal);
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Every exclusively previous owned object must
    /// be unreachable. Only an empty array proven shared with the current graph
    /// is exempt; neither roots nor nonempty buffers qualify for that exemption.
    /// </summary>
    internal static void AssertReleased(ReleaseObservation actual)
    {
        Assert.NotEmpty(actual.CapturedPaths);
        Assert.Equal(actual.CapturedPaths.Count, actual.CapturedPaths.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal<string>(actual.CapturedPaths, actual.Objects.Select(value => value.Path), global::System.StringComparer.Ordinal);
        foreach (string root in RequiredRoots)
            Assert.Contains(root, actual.CapturedPaths, global::System.StringComparer.Ordinal);
        foreach (var value in actual.Objects)
            AssertObjectReleased(value, actual.CurrentPaths);
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Report the exact retained object rather than total-heap noise.</summary>
    private static void AssertObjectReleased(ObjectLiveness value, IReadOnlyList<string> currentPaths)
    {
        Assert.False(string.IsNullOrWhiteSpace(value.TypeName));
        if (!value.IsAlive)
        {
            Assert.Null(value.CurrentOwnerPath);
            return;
        }

        Assert.True(value.ArrayLength == 0 && value.CurrentOwnerPath is not null,
            FormattableString.Invariant($"Previous object remains reachable: {value.Path} ({value.TypeName}, length {value.ArrayLength})."));
        Assert.DoesNotContain(value.Path, RequiredRoots, global::System.StringComparer.Ordinal);
        Assert.NotNull(value.CurrentOwnerPath);
        Assert.Contains(value.CurrentOwnerPath, currentPaths, global::System.StringComparer.Ordinal);
    }
}
