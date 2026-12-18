using Xunit;

namespace ViceSharp.Build.Tests.NativeRestore;

/// <summary>
/// PLAN-NATIVERESTORE-001 D2: the shared ordinary selector excludes ShimLegacy and VsfSlice1Real while keeping the
/// contract category selected (R6, N08, N20), and the TRX classification behind NativeSnapshotCompatibilityTest
/// reports BLOCKED as a third outcome, never counts skipped as passing, and treats zero selected cases as
/// nonpassing (N14).
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Retain the isolated filter/host portion without filesystem setup; environment cases and original fixture lifetimes are in the separate integration project. Build-tool maintenance; no new product acceptance criterion.</remarks>
public sealed class NativeRestoreGateTests
{

    /// <summary>
    /// Use case: publish fixtures only after measuring both lab hosts.
    /// Acceptance: PLAN-NATIVERESTORE-001 D5b/R17 requires two named hosts regardless of the receipts supplied.
    /// 2026-11-23: check the default and reject overrides that omit either host or repeat just one.
    /// </summary>
    [Fact]
    public void FixturePublication_RequiresBothLabHosts()
    {
        Assert.Equal(new[] { "LAB-OMARCHY", "PAYTON-LEGION2" },
            global::Build.ResolveFixtureRequiredHosts(global::Build.DefaultFixtureRequiredHosts));
        Assert.Equal(new[] { "PAYTON-LEGION2", "lab-omarchy" },
            global::Build.ResolveFixtureRequiredHosts(" PAYTON-LEGION2 , lab-omarchy,LAb-OMARCHY "));
        Assert.Throws<ArgumentException>(() => global::Build.ResolveFixtureRequiredHosts("LAB-OMARCHY,lab-omarchy"));
        Assert.Throws<ArgumentException>(() => global::Build.ResolveFixtureRequiredHosts("PAYTON-LEGION2"));
    }

    [Fact]
    public void OrdinaryTestFilter_ExcludesShimLegacyAndVsfSlice1Real_AndKeepsEveryEarlierExclusion()
    {
        var terms = global::Build.OrdinaryTestFilter.Split('&');
        Assert.Contains("Category!=ShimLegacy", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=VsfSlice1Real", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=Determinism", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=AiReview", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=ParityPending", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=ParityLegacy", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=Integration", terms, global::System.StringComparer.Ordinal);
        Assert.Contains("Category!=Diagnostic", terms, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain(terms, t => t.Contains("VsfSlice1Contract", StringComparison.Ordinal));
        Assert.Equal(terms.Length, terms.Distinct(global::System.StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(true, false, "Host!=Linux", "Host!=Windows")]
    [InlineData(false, true, "Host!=Windows", "Host!=Linux")]
    public void OrdinaryTestFilter_SelectsOnlyTheCurrentHost(bool windows, bool linux, string required, string excluded)
    {
        var terms = global::Build.OrdinaryTestFilterFor(windows, linux).Split('&');
        Assert.Contains(required, terms, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain(excluded, terms, global::System.StringComparer.Ordinal);
    }
}
