using System.Text.Json;
using System.Text.Json.Serialization;
using ViceSharp.ViceCompatibility.SnapshotFixtures;
using static ViceSharp.VsfCompatibility.Tests.VsfSlice1ManifestAndResumeContractTests;

namespace ViceSharp.VsfCompatibility.Tests;

/// <summary>
/// PLAN-VSFLOCKSTEP-001 Slice 1 as amended (PLAN-NATIVERESTORE-001 D1 N12, D5): the real-bound form of the schema-1
/// per-line ledger assertion. The committed manifest docs/requirements/oracles/vice-vsf-state-transfer-manifest.json
/// (written by native/New-VsfStateTransferManifest.ps1 from the pinned sources) is handed to the identical contract
/// assertion AssertManifest. Translation at the seam (documented, never weakening): the manifest's module entries are
/// the reader units of the pinned machine read orders (c64-snapshot.c 121 to 136, vic20-snapshot.c 129 to 140), each
/// listing the VSF modules it consumes in "snapshotModules"; the coverage set handed to the assertion is computed from
/// the real fixture files by mapping every module of every listed fixture to its unit, and a module without a unit
/// fails here before the contract runs. TR-VSFLOCKSTEP-RESUME-001 AC1; TEST-VSFLOCKSTEP-001.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13, MEMORY-BESTPRACTICE-100 section 4: retain the existing documented requirement context, all assertion bodies and case inputs under separate integration compilation. No new requirement or acceptance claim.</remarks>
[global::Xunit.Trait("Category", "Integration")]
[Trait("Category", "VsfSlice1Real")]
public sealed partial class ViceSnapshotStateTransferManifestTests
{
    /// <summary>One reader unit as written by the manifest script: the unit name plus the VSF modules it consumes ("NAME:major.minor[ (condition)]").</summary>
    public sealed record UnitEntry(string Machine, string Name, string[] SnapshotModules);
    /// <summary>The unit view of the manifest file (the fields the contract record does not carry).</summary>
    public sealed record UnitManifest(UnitEntry[] Modules);

    [JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(Manifest))]
    [JsonSerializable(typeof(UnitManifest))]
    internal sealed partial class ManifestJsonContext : JsonSerializerContext;

    internal static Manifest LoadManifest(string path) =>
        JsonSerializer.Deserialize(File.ReadAllBytes(path), ManifestJsonContext.Default.Manifest) ?? throw new InvalidOperationException("manifest did not deserialize: " + path);

    internal static UnitManifest LoadUnits(string path) =>
        JsonSerializer.Deserialize(File.ReadAllBytes(path), ManifestJsonContext.Default.UnitManifest) ?? throw new InvalidOperationException("manifest did not deserialize: " + path);

    /// <summary>Module names of a VSF in file order (pinned snapshot.c framing: 58-byte current header, 22-byte module headers, inclusive little-endian lengths).</summary>
    internal static string[] ModuleNames(byte[] vsf)
    {
        // snapshot.c: 19-byte magic, two version bytes, 16-byte machine name, then the optional 21-byte VICE version block.
        var offset = vsf.Length >= 50 && string.Equals(System.Text.Encoding.ASCII.GetString(vsf, 37, 12), "VICE Version", global::System.StringComparison.Ordinal) ? 58 : 37;
        var names = new List<string>();
        while (offset + 22 <= vsf.Length)
        {
            names.Add(System.Text.Encoding.ASCII.GetString(vsf, offset, 16).TrimEnd('\0'));
            var length = BitConverter.ToUInt32(vsf, offset + 18);
            if (length < 22) throw new InvalidOperationException("module length below the header size at offset " + offset);
            offset += (int)length;
        }
        return [.. names];
    }

    /// <summary>
    /// TR-VSFLOCKSTEP-RESUME-001 AC1 (real manifest); PLAN-NATIVERESTORE-001 D5.
    /// Use case: the committed manifest pins every deterministic module of both machines in the pinned restore order.
    /// Acceptance: the contract assertion passes on the file; every module of every listed fixture file maps to exactly
    /// one unit of its machine; the fixture hashes in the manifest equal the files on disk.
    /// </summary>
    [Fact]
    public void Manifest_CoversEveryDeterministicModule()
    {
        var path = VsfSlice1RealEvidence.ManifestPath;
        Assert.True(File.Exists(path), "manifest missing: " + path);
        var manifest = LoadManifest(path);
        var units = LoadUnits(path).Modules;
        var covered = new List<string>();
        foreach (var fixture in manifest.Fixtures)
        {
            var file = Path.Combine(VsfSlice1RealEvidence.RepoRoot, fixture.Path.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(file), "fixture file missing: " + file);
            Assert.Equal(fixture.Sha256, VsfSlice1RealEvidence.Sha256Of(file));
            Assert.Equal(fixture.Length, new FileInfo(file).Length);
            foreach (var module in ModuleNames(File.ReadAllBytes(file)))
            {
                var owners = units.Where(u => string.Equals(u.Machine, fixture.Machine, global::System.StringComparison.Ordinal) && u.SnapshotModules.Any(s => s.StartsWith(module + ":", StringComparison.Ordinal))).ToArray();
                Assert.True(owners.Length == 1, $"module {module} of {fixture.Path} is covered by {owners.Length} units of {fixture.Machine}; exactly one is required");
                covered.Add(owners[0].Name);
            }
        }
        Assert.NotEmpty(covered);
        AssertManifest(manifest, [.. covered.Distinct(global::System.StringComparer.Ordinal)]);
        // Both machines are present and the xvic read order is pinned too (vic20-snapshot.c 129 to 140).
        var xvic = manifest.Modules.Where(e => string.Equals(e.Machine, "xvic", global::System.StringComparison.Ordinal)).OrderBy(e => e.RestoreOrder).Select(e => e.Name).ToArray();
        Assert.Equal(["MAINCPU", "VIC20", "VIC-I", "VIA1", "VIA2", "DRIVE8", "DRIVE9", "DRIVE10", "DRIVE11", "FSDRIVE", "EVENT", "TAPEPORT", "KEYBOARD", "JOYPORT1", "USERPORT"], xvic);
    }
}
