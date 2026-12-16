namespace ViceSharp.TestHarness.Xbox;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
/// <summary>TEST-TESTGATE-009: inspect active Category=Xbox repository sources with the shared pure scanner.</summary>
/// <remarks>2026-12-13: Global rule 4.3 moves only filesystem inspection to integration. Preserve every original assertion, add active integration-source coverage, and exclude the retained deployment-test original.</remarks>
[Trait("Category", "Xbox")]
[Trait("Category", "Integration")]
public sealed class XboxRepositoryConventionTests
{
    /// <summary>The Category=Xbox test home, relative to the repo root.</summary>
    private static readonly string XboxHomeRelativeDir =
        Path.Combine("tests", "ViceSharp.TestHarness", "Xbox");

    /// <summary>The whole test harness, relative to the repo root (for the widened scan).</summary>
    private static readonly string TestHarnessRelativeDir =
        Path.Combine("tests", "ViceSharp.TestHarness");

    /// <summary>Matches the <c>[Trait("Category","Xbox")]</c> marker with flexible whitespace.</summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002 (existing criteria: ac-01). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "XboxCategoryTraitMarker: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly Regex XboxCategoryTraitMarker = new(
        @"\[\s*Trait\s*\(\s*""Category""\s*,\s*""Xbox""\s*\)\s*\]",
        RegexOptions.Compiled);

    /// <summary>
    /// FR-TESTGATE-002 / FR-TESTGATE-003, TR-XBOXTOPO-003, TEST-TESTGATE-009.
    /// Use case: a <c>--filter Category=Xbox</c> run is the off-console proof of the
    /// console program; it must never report <c>Skipped&gt;0</c> for an environment
    /// reason, or that proof is silently hollowed out.
    /// Acceptance: no source file in the Category=Xbox scope (the Xbox home plus every
    /// widened <c>[Trait("Category","Xbox")]</c> file) contains a real <c>[ViceFact]</c>,
    /// <c>[ViceTheory]</c>, <c>Assert.Skip</c>, <c>Assert.SkipUnless</c>, or
    /// <c>Assert.SkipWhen</c>.
    /// </summary>
    [Fact]
    public void EveryXboxCategoryTestFile_UsesNoEnvironmentSkipConstruct()
    {
        var repoRoot = RepoRoot;
        var files = EnumerateXboxCategoryTestSources(repoRoot).ToArray();

        // Non-vacuity + scope proof.
        Assert.True(
            files.Length >= 30,
            $"Expected the Category=Xbox scan to reach many files, found {files.Length}.");

        // The designated home is scanned...
        Assert.Contains(
            files,
            f => string.Equals(Path.GetFileName(f), "XboxAotLinkTests.cs", StringComparison.Ordinal));

        // ...this convention test scans itself (self-coverage)...
        Assert.Contains(
            files,
            f => string.Equals(Path.GetFileName(f), "XboxTestConventionTests.cs", StringComparison.Ordinal));

        // ...and the widened scan reaches a Category=Xbox test OUTSIDE the home folder
        // (proves the union is really wider than tests/.../Xbox/).
        Assert.Contains(
            files,
            f => string.Equals(Path.GetFileName(f), "XboxUwpHeadShellTests.cs", StringComparison.Ordinal)
                && !f.Replace('\\', '/').Contains("/Xbox/", StringComparison.Ordinal));

        Assert.Contains(files, f => string.Equals(Path.GetFileName(f), "XboxRepositoryConventionTests.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => string.Equals(Path.GetFileName(f), "XboxLocalDeployTargetTests.cs", StringComparison.Ordinal)
            && f.Replace('\\', '/').Contains("/ViceSharp.Host.IntegrationTests/", StringComparison.Ordinal));
        var violations = new List<string>();
        foreach (var file in files)
        {
            foreach (var name in ScanFile(file))
                violations.Add($"{Path.GetRelativePath(repoRoot, file)} -> {name}");
        }

        Assert.True(
            violations.Count == 0,
            "Category=Xbox test files must never use an environment-gated skip construct "
            + "([ViceFact]/[ViceTheory]/Assert.Skip*); otherwise a --filter Category=Xbox run "
            + "could report Skipped>0 for an environment reason and break the S35 zero-skip guard:\n  "
            + string.Join("\n  ", violations));
    }

    /// <summary>
    /// Enumerates the Category=Xbox source scope: the whole Xbox home folder plus every
    /// widened <c>[Trait("Category","Xbox")]</c> file elsewhere in the harness, deduped.
    /// </summary>
    private static IEnumerable<string> EnumerateXboxCategoryTestSources(string repoRoot)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1) The designated Category=Xbox test home: every .cs under tests/.../Xbox/.
        var homeDir = Path.Combine(repoRoot, XboxHomeRelativeDir);
        if (!Directory.Exists(homeDir))
            throw new DirectoryNotFoundException($"Xbox test home not found: '{homeDir}'.");

        foreach (var file in Directory.EnumerateFiles(homeDir, "*.cs", SearchOption.AllDirectories))
        {
            if (IsBuildArtifact(file) || IsRetainedOriginal(file, repoRoot))
                continue;
            if (seen.Add(Path.GetFullPath(file)))
                yield return file;
        }

        // 2) Widened: any .cs anywhere under the harness that declares the
        //    [Trait("Category","Xbox")] marker (e.g. the HostShells Xbox tests).
        var harnessDir = Path.Combine(repoRoot, TestHarnessRelativeDir);
        foreach (var file in new[] { harnessDir, Path.Combine(repoRoot, "tests", "ViceSharp.Host.IntegrationTests") }.SelectMany(root => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)))
        {
            if (IsBuildArtifact(file) || IsRetainedOriginal(file, repoRoot))
                continue;

            var full = Path.GetFullPath(file);
            if (seen.Contains(full))
                continue;

            if (XboxCategoryTraitMarker.IsMatch(File.ReadAllText(file)) && seen.Add(full))
                yield return file;
        }
    }

    private static bool IsBuildArtifact(string path)
    {
        // Match an /obj/ or /bin/ path segment under either separator.
        return path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || path.Contains($"{Path.AltDirectorySeparatorChar}obj{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal)
            || path.Contains($"{Path.AltDirectorySeparatorChar}bin{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> ScanFile(string path) => XboxSkipSourceScanner.ScanText(File.ReadAllText(path));

    private static string RepoRoot
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ViceSharp.slnx")))
                directory = directory.Parent;

            if (directory is null)
                throw new InvalidOperationException("Could not locate repository root (ViceSharp.slnx).");

            return directory.FullName;
        }
    }

    /// <summary>Excludes the retained original that no longer participates in Harness compilation.</summary>
    /// <param name="path">An enumerated source path.</param>
    /// <param name="repoRoot">The runtime checkout root.</param>
    /// <returns>True only for the retained deployment-test source.</returns>
    private static bool IsRetainedOriginal(string path, string repoRoot) => string.Equals(Path.GetFullPath(path),
        Path.Combine(repoRoot, "tests", "ViceSharp.TestHarness", "Xbox", "XboxLocalDeployTargetTests.cs"), StringComparison.OrdinalIgnoreCase);
}
