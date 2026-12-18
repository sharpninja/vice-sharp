using System.Text.Json;
using ViceSharp.ViceCompatibility;
using ViceSharp.ViceCompatibility.SnapshotFixtures;
using static ViceSharp.VsfCompatibility.Tests.VsfSlice1PrerequisiteContractTests;

namespace ViceSharp.VsfCompatibility.Tests;

/// <summary>
/// PLAN-VSFLOCKSTEP-001 Slice 1 real-bound build tests: the builder's inventory receipt proves generated files
/// stay outside native/vice and the pinned tree hashes unchanged after the build. TEST-VICE-001 AC1, AC2;
/// TR-VICE-ORACLE-001 AC1, AC2.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13, MEMORY-BESTPRACTICE-100 section 4: retain the existing documented requirement context, all assertion bodies and case inputs under separate integration compilation. No new requirement or acceptance claim.</remarks>
[global::Xunit.Trait("Category", "Integration")]
[Trait("Category", "VsfSlice1Real")]
public sealed class ImmutableViceBuildTests
{
    private static readonly NativeViceSnapshotPrerequisiteTests.RealPrerequisiteProvider Real = new();

    [Fact]
    public void BuildInputsOutputsAndGeneratedFiles_StayOutsideNativeVice() => AssertMaterialization(Real.GetMaterialization());

    [Fact]
    public void PinnedSourceTree_IsIdenticalBeforeAndAfterBuild()
    {
        var m = Real.GetMaterialization();
        AssertMaterialization(m);
        var inventory = VsfSlice1RealEvidence.LatestReceipt("inventory")!;
        using var doc = VsfSlice1RealEvidence.ReadJson(inventory);
        Assert.True(doc.RootElement.GetProperty("OriginalFilesUnchanged").GetBoolean(), "the Inventory stage must report the original files unchanged");
    }
}
