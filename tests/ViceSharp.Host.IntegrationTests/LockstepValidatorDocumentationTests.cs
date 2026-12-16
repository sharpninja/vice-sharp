using System.Text.RegularExpressions;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// PLAN-NATIVERESTORE-001 D5 (F10): the class summary of <see cref="LockstepValidator"/> must describe what the class
/// does today (an IViceNative, register and CIA based validator bound to the retired shim, ShimLegacy until Phase E
/// item 1). 2026-11-24, TEST-VICE-001 ac-04: describe both record comparators
/// and keep their scope distinct from machine-to-observer binding.
/// XmlDocsConventionTests scans attributed test methods only, so this test reads the source file itself.
/// </summary>
/// <remarks>2026-12-12, TEST-VICE-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
/// <remarks>2026-12-13: Global rule 4.3 classification repair. Own the real checkout/source-file documentation assertion; preserve its GeneratedRegex and complete helper/test bodies. Existing member requirement context, assertions and case identities are retained; no product AC change.</remarks>
/// <remarks>2026-12-13, TEST-VICE-001 ac-04: allow intervening single-line dated XML remarks when locating the class summary; retain every summary assertion.</remarks>
[Trait("Category", "Integration")]
public sealed partial class LockstepValidatorDocumentationTests
{
    [GeneratedRegex(@"/// <summary>\s*(?<body>(?:///.*\n)+?)\s*/// </summary>\s*(?:/// <remarks>[^\n]*</remarks>\s*)*public sealed partial class LockstepValidator\b", global::System.Text.RegularExpressions.RegexOptions.None, -1)]
    private static partial Regex ClassSummary();

    private static string ReadClassSummary()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "ViceSharp.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        var path = Path.Combine(root.FullName, "tests", "ViceSharp.TestHarness", "LockstepValidator.cs");
        var match = ClassSummary().Match(File.ReadAllText(path).Replace("\r\n", "\n"));
        Assert.True(match.Success, "class summary of LockstepValidator not found in " + path);
        return string.Join(' ', match.Groups["body"].Value.Split('\n').Select(l => l.Trim().TrimStart('/').Trim()));
    }

    /// <summary>
    /// TR-CYCLE-001 AC4 context, PLAN-NATIVERESTORE-001 D5 (comparator XML docs).
    /// Use case: a reader of the class summary learns the current binding and status of the validator.
    /// Acceptance: the summary names the retired shim binding, the IViceNative, register and CIA comparison, the
    /// ShimLegacy category, both record comparators and the pending Phase E
    /// machine-to-observer binding.
    /// </summary>
    [Fact]
    public void ClassSummary_DescribesTheRetiredShimBindingAndNotTheFutureComparator()
    {
        var summary = ReadClassSummary();
        foreach (var required in new[] { "retired VICE shim", "IViceNative", "CPU registers and CIA state", "ShimLegacy",
                     "Phase E", "half-cycle comparator", "CompareHalfCycleStates", "CompareC64ObserverRecords" })
            Assert.Contains(required, summary, StringComparison.Ordinal);
        Assert.DoesNotContain("cycle accurate validator comparing ViceSharp against original VICE", summary, StringComparison.Ordinal);
        Assert.Contains("still requires the Phase E binding", summary, StringComparison.Ordinal);
    }
}
