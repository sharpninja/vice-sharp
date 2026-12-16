namespace ViceSharp.TestHarness.Xbox;
using System.Collections.Generic;
using Xunit;
/// <summary>TEST-TESTGATE-009: pure positive and negative controls for the Xbox skip-construct scanner.</summary>
/// <remarks>2026-12-13: Preserve the original scanner assertions while repository inspection is integration-owned under global rule 4.3. No product acceptance change.</remarks>
[Trait("Category", "Xbox")]
public sealed class XboxTestConventionTests
{

    /// <summary>
    /// TEST-TESTGATE-009 (scanner non-vacuity + precision guard). The zero-skip audit is
    /// only trustworthy if the scanner actually FLAGS a real skip construct AND IGNORES
    /// the same tokens when they appear in comments, string literals, or benign
    /// identifiers. This is the positive control that keeps
    /// <c>EveryXboxCategoryTestFile_UsesNoEnvironmentSkipConstruct</c> from being
    /// vacuously green.
    /// </summary>
    [Fact]
    public void Scanner_FlagsRealSkipConstructs_ButIgnoresCommentsStringsAndBenignCalls()
    {
        // Real, code-level skip constructs -> MUST be flagged.
        Assert.NotEmpty(ScanText("[ViceFact] public void M() { }"));
        Assert.NotEmpty(ScanText("[ViceFact(Skip = \"x\")] public void M() { }"));
        Assert.NotEmpty(ScanText("[ViceTheory] public void M(int x) { }"));
        Assert.NotEmpty(ScanText("Assert.Skip(\"no native shim\");"));
        Assert.NotEmpty(ScanText("Assert.SkipUnless(ViceNative.IsAvailable, \"x\");"));
        Assert.NotEmpty(ScanText("Assert.SkipWhen(ci, \"x\");"));

        // Benign: the banned tokens only inside a line comment, xml-doc comment, block
        // comment, or string literal (regular + verbatim) -> MUST be ignored. These are
        // exactly the shapes present in the real Category=Xbox files.
        Assert.Empty(ScanText("// convention: no [ViceFact], no Assert.Skip"));
        Assert.Empty(ScanText("/// plain [Fact] - NO [ViceFact] and NO Assert.Skip"));
        Assert.Empty(ScanText("/* [ViceTheory] and Assert.SkipUnless mentioned */"));
        Assert.Empty(ScanText("var s = \"[ViceFact] Assert.Skip(x)\";"));
        Assert.Empty(ScanText("var v = @\"[ViceTheory] Assert.SkipWhen(c)\";"));

        // Benign: a LINQ Skip has no Assert. prefix and must NOT match.
        Assert.Empty(ScanText("var xs = items.Skip(1).Take(2);"));
        // Benign: a plain [Fact] is the whole point and must NOT match.
        Assert.Empty(ScanText("[Fact] public void M() { }"));
    }

    private static IReadOnlyList<string> ScanText(string source) => XboxSkipSourceScanner.ScanText(source);
}
