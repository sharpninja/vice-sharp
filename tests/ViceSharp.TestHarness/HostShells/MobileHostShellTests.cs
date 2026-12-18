namespace ViceSharp.TestHarness.HostShells;

using System.IO;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

/// <summary>
/// PLATFORM-CROSS-001 Phase 1 closeout: assert that mobile host shell csproj
/// files exist and declare the expected target frameworks. Uses raw file
/// reads instead of reflecting into the assemblies, because the Android /
/// iOS targets may not load on the test runtime (which itself runs on plain
/// net10.0 on the Windows host).
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Read Android/iOS csproj metadata and assert target-framework and OutputType declarations without loading mobile runtime assemblies. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Project/build metadata convention tests are infrastructure under the explicit no-build/test-product-AC policy; these checks do not prove platform runtime support. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class MobileHostShellTests
{
    // Matches a <TargetFramework ...>...</TargetFramework> element regardless
    // of attributes (e.g. a Condition= for the workload-fallback toggle).
    /// <summary>Retain the existing TargetFrameworkElementPattern regex policy and source checks.</summary>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "TargetFrameworkElementPattern: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly Regex TargetFrameworkElementPattern =
        new(@"<TargetFramework(?<1>\s[^>]*)?>", RegexOptions.Compiled | RegexOptions.IgnoreCase | global::System.Text.RegularExpressions.RegexOptions.ExplicitCapture);

    /// <summary>Retain the existing OutputTypeElementPattern regex policy and source checks.</summary>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "OutputTypeElementPattern: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly Regex OutputTypeElementPattern =
        new(@"<OutputType(?<1>\s[^>]*)?>", RegexOptions.Compiled | RegexOptions.IgnoreCase | global::System.Text.RegularExpressions.RegexOptions.ExplicitCapture);

    private static string RepoRoot
    {
        get
        {
            // Walk up from the test binary location until we find the slnx.
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ViceSharp.slnx")))
            {
                dir = dir.Parent;
            }
            dir.Should().NotBeNull("the test harness must be able to locate ViceSharp.slnx by walking up from AppContext.BaseDirectory");
            return dir!.FullName;
        }
    }

    /// <summary>Read Android/iOS csproj metadata and assert target-framework and OutputType declarations without loading mobile runtime assemblies.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Read Android/iOS csproj metadata and assert target-framework and OutputType declarations without loading mobile runtime assemblies. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Project/build metadata convention tests are infrastructure under the explicit no-build/test-product-AC policy; these checks do not prove platform runtime support. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void AndroidHostShell_Csproj_DeclaresNet10Target()
    {
        var csprojPath = Path.Combine(RepoRoot, "src", "ViceSharp.Host.Android", "ViceSharp.Host.Android.csproj");
        File.Exists(csprojPath).Should().BeTrue($"the Android host shell csproj must exist at {csprojPath}");

        var contents = File.ReadAllText(csprojPath);
        TargetFrameworkElementPattern.IsMatch(contents).Should().BeTrue(
            "the Android csproj must declare a TargetFramework element (with or without a Condition attribute)");
        contents.Should().Contain("net10.0",
            "the Android csproj target framework must be net10.0 or a net10.0 RID such as net10.0-android");
        OutputTypeElementPattern.IsMatch(contents).Should().BeTrue(
            "the Android host shell must declare an OutputType (Exe for desktop fallback, or the platform default)");
    }

    /// <summary>Read Android/iOS csproj metadata and assert target-framework and OutputType declarations without loading mobile runtime assemblies.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Read Android/iOS csproj metadata and assert target-framework and OutputType declarations without loading mobile runtime assemblies. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Project/build metadata convention tests are infrastructure under the explicit no-build/test-product-AC policy; these checks do not prove platform runtime support. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void IosHostShell_Csproj_DeclaresNet10Target()
    {
        var csprojPath = Path.Combine(RepoRoot, "src", "ViceSharp.Host.iOS", "ViceSharp.Host.iOS.csproj");
        File.Exists(csprojPath).Should().BeTrue($"the iOS host shell csproj must exist at {csprojPath}");

        var contents = File.ReadAllText(csprojPath);
        TargetFrameworkElementPattern.IsMatch(contents).Should().BeTrue(
            "the iOS csproj must declare a TargetFramework element (with or without a Condition attribute)");
        contents.Should().Contain("net10.0",
            "the iOS csproj target framework must be net10.0 or a net10.0 RID such as net10.0-ios");
    }
}
