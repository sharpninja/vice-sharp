namespace ViceSharp.TestHarness;

using System.IO;
using System.Linq;
using ViceSharp.Architectures.Adhoc;
using Xunit;

/// <summary>
/// BRANDING/MACHINE-DEFS-001: there is one machine-definition YAML per C64
/// variant under docs/samples/machines/, each pinning a single specific ROM
/// set, the variant's specific chips, its PAL/NTSC selection, and its bus /
/// system-core config. These assert every generated definition is schema-valid
/// (loads via AdhocMachineYamlLoader) and that the set is complete.
///
/// Files are produced by C64MachineDefinitionWriter from C64MachineProfiles
/// via ViceSharp.Console --export-machines docs/samples/machines.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-CFG-001, TR-SYSTEM-CORE-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Inventory all 14 C64 profile sample YAML files and load each blueprint to check a nonempty machine name and positive master clock. Current effective canonical context: TR-SYSTEM-CORE-001/ac-02. Scope: Schema/sample inventory supports profile-driven system-core data. It does not verify every chip, ROM identity, exact native clock or lockstep profile. No TR-SYSTEM-CORE-001 mapping row exists in the effective 504 mappings; preserve that mapping gap without fabricating an edge. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class C64VariantMachineDefinitionsTests
{
    private static string MachinesDirectory => Path.Combine(RepoRoot, "docs", "samples", "machines");

    public static TheoryData<string> VariantFiles()
    {
        var data = new TheoryData<string>();
        foreach (var path in Directory.EnumerateFiles(MachinesDirectory, "*.machine.yaml").OrderBy(p => p, System.StringComparer.Ordinal))
            data.Add(Path.GetFileName(path));
        return data;
    }

    /// <summary>
    /// FR-CFG-001, TR-SYSTEM-CORE-001.
    /// Use case: Sample machine YAML files must be present for every C64 variant.
    /// Acceptance: The machine sample file set equals the expected 14 profile files.
    /// </summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-CFG-001, TR-SYSTEM-CORE-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Inventory all 14 C64 profile sample YAML files and load each blueprint to check a nonempty machine name and positive master clock. Current effective canonical context: TR-SYSTEM-CORE-001/ac-02. Scope: Schema/sample inventory supports profile-driven system-core data. It does not verify every chip, ROM identity, exact native clock or lockstep profile. No TR-SYSTEM-CORE-001 mapping row exists in the effective 504 mappings; preserve that mapping gap without fabricating an edge. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks><para>2026-12-12, TR-SYSTEM-CORE-001/ac-02: match the nullable filename projection with Comparer&lt;string?&gt;.Default. Keep the expected non-nullable sequence comparer and default null ordering. Default string comparison continues to observe CurrentCulture when deferred sorting performs each comparison; no captured StringComparer or compatibility suppression is introduced. Assertions, inputs and the earlier bounded profile-inventory context are unchanged; this maintenance makes no acceptance claim.</para></remarks>
    [Fact]
    public void EveryC64Variant_HasAMachineDefinition()
    {
        var files = Directory.EnumerateFiles(MachinesDirectory, "*.machine.yaml")
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

        // The 14 variants in C64MachineProfiles.All.
        string[] expected =
        [
            "c64.machine", "c64c.machine", "c64old.machine", "ntsc.machine", "newntsc.machine",
            "oldntsc.machine", "paln.machine", "sx64pal.machine", "sx64ntsc.machine",
            "pet64pal.machine", "pet64ntsc.machine", "ultimax.machine", "c64gs.machine", "c64jap.machine",
        ];

        Assert.Equal(expected.OrderBy(s => s, global::System.Collections.Generic.Comparer<string>.Default), files.OrderBy(s => s, global::System.Collections.Generic.Comparer<string?>.Default));
    }

    /// <summary>
    /// FR-CFG-001, TR-SYSTEM-CORE-001.
    /// Use case: Each checked-in variant machine YAML must load as an ad-hoc machine.
    /// Acceptance: Loader returns a blueprint with a non-empty name and positive clock.
    /// </summary>
    /// <param name="fileName">The existing fileName input to VariantDefinition_LoadsAndDescribesAMachine; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Inventory all 14 C64 profile sample YAML files and load each blueprint to check a nonempty machine name and positive master clock. Current effective canonical context: TR-SYSTEM-CORE-001/ac-02. Scope: Schema/sample inventory supports profile-driven system-core data. It does not verify every chip, ROM identity, exact native clock or lockstep profile. No TR-SYSTEM-CORE-001 mapping row exists in the effective 504 mappings; preserve that mapping gap without fabricating an edge. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Theory]
    [MemberData(nameof(VariantFiles))]
    public void VariantDefinition_LoadsAndDescribesAMachine(string fileName)
    {
        var loader = new AdhocMachineYamlLoader();

        var blueprint = loader.LoadFromFile(Path.Combine(MachinesDirectory, fileName));

        Assert.NotNull(blueprint);
        Assert.False(string.IsNullOrWhiteSpace(blueprint.Descriptor.MachineName));
        Assert.True(blueprint.Descriptor.MasterClockHz > 0);
    }

    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ViceSharp.slnx")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            return dir!.FullName;
        }
    }
}
