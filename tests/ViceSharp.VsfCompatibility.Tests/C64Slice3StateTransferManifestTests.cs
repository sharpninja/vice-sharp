using System.Text.Json;
using System.Text.Json.Serialization;
using ViceSharp.ViceCompatibility.SnapshotFixtures;
using static ViceSharp.VsfCompatibility.Tests.VsfSlice1ManifestAndResumeContractTests;

namespace ViceSharp.VsfCompatibility.Tests;

/// <summary>
/// 2026-11-27, PLAN-VSFLOCKSTEP-001 Slice 3 and TR-LOCKSTEP-VSF-001.
/// Verify that the fixture ledger names the real C64 state-transfer bindings and media fixtures.
/// Slice 1 separately verifies the bytes and native module ownership of each listed file.
/// </summary>
[Trait("Category", "VsfSlice3Real")]
[Trait("Category", "Integration")]
public sealed class C64Slice3StateTransferManifestTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001 and TEST-SNP-002.
    /// Use case: Account for every mandatory C64 unit in the cumulative gate.
    /// Acceptance: Every mandatory C64 reader unit names its managed mapping without a pending placeholder.
    /// </summary>
    [Fact]
    public void C64_manifest_has_no_pending_mandatory_transfer_units()
    {
        using var document = VsfSlice1RealEvidence.ReadJson(VsfSlice1RealEvidence.ManifestPath);
        var units = document.RootElement.GetProperty("modules").EnumerateArray()
            .Where(unit => string.Equals(unit.GetProperty("machine").GetString(), "x64sc", StringComparison.Ordinal) &&
                unit.GetProperty("mandatory").GetBoolean())
            .ToArray();
        Assert.NotEmpty(units);
        var pending = units.Where(unit =>
            !HasMapping(unit.GetProperty("managedRecord").GetString()) ||
            !HasMapping(unit.GetProperty("managedAdapter").GetString()))
            .Select(unit => unit.GetProperty("name").GetString())
            .ToArray();
        Assert.True(pending.Length == 0, "BLOCKED: C64 manifest transfer mappings are still pending for " + string.Join(", ", pending));

        static bool HasMapping(string? mapping) =>
            !string.IsNullOrWhiteSpace(mapping) && !mapping.StartsWith("pending:", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001 and TEST-SNP-002.
    /// Use case: Run Slice 3 with recorded C64 expansion, tape and mounted disk fixtures.
    /// Acceptance: The ledger records the pinned fixture's raw hash, launch, ROMs and saved module.
    /// </summary>
    [Theory]
    [InlineData("REU1764")]
    [InlineData("TAPE")]
    [InlineData("GCRIMAGE0")]
    public void C64_manifest_records_each_required_media_fixture(string module)
    {
        using var document = VsfSlice1RealEvidence.ReadJson(VsfSlice1RealEvidence.ManifestPath);
        var fixtures = document.RootElement.GetProperty("fixtures").EnumerateArray()
            .Where(fixture => string.Equals(fixture.GetProperty("machine").GetString(), "x64sc", StringComparison.Ordinal) &&
                fixture.TryGetProperty("modules", out var modules) &&
                modules.EnumerateArray().Any(value => value.GetString()!.StartsWith(module + ":", StringComparison.Ordinal)))
            .ToArray();
        Assert.True(fixtures.Length != 0, $"BLOCKED: No C64 fixture with {module} is recorded in the manifest.");
        foreach (var fixture in fixtures)
        {
            Assert.False(string.IsNullOrWhiteSpace(fixture.GetProperty("command").GetString()));
            Assert.NotEmpty(fixture.GetProperty("romHashes").EnumerateArray());
            Assert.Equal(64, fixture.GetProperty("sha256").GetString()!.Length);
        }
    }
}
