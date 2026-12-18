using System.Text.Json;
using System.Text.Json.Serialization;
using ViceSharp.ViceCompatibility.SnapshotFixtures;
using static ViceSharp.VsfCompatibility.Tests.VsfSlice1ManifestAndResumeContractTests;

namespace ViceSharp.VsfCompatibility.Tests;

/// <summary>
/// PLAN-VSFLOCKSTEP-001 Slice 1 as amended (PLAN-NATIVERESTORE-001 D1 N21, N25; D5): the real-bound form of the
/// regeneration assertion. The committed candidate receipts (docs/receipts/native-vice/*/fixture-candidates, two
/// fresh-command runs per host written by GenerateNativeSnapshotFixtures) are handed to the identical contract
/// assertion AssertRegeneration; a blocked classification that is correct passes the contract and is then reported
/// here as BLOCKED by name (round 5 N14), never as a plain failure or a skip.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13, MEMORY-BESTPRACTICE-100 section 4: retain the existing documented requirement context, all assertion bodies and case inputs under separate integration compilation. No new requirement or acceptance claim.</remarks>
[global::Xunit.Trait("Category", "Integration")]
[Trait("Category", "VsfSlice1Real")]
public sealed class NativeViceSnapshotFixtureGeneratorTests
{
    internal static IEnumerable<string> CommittedCandidateReceipts()
    {
        var root = Path.Combine(VsfSlice1RealEvidence.RepoRoot, "docs", "receipts", "native-vice");
        if (!Directory.Exists(root)) return [];
        return Directory.EnumerateDirectories(root)
            .Select(d => Path.Combine(d, "fixture-candidates"))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*.candidate.json"))
            .OrderBy(p => p, StringComparer.Ordinal);
    }

    /// <summary>
    /// TR-VSFLOCKSTEP-RESUME-001 AC1 (real receipts); PLAN-NATIVERESTORE-001 D5, R12 B and R17 C.
    /// Use case: each published VIC-20 fixture has four retained fresh-command runs spanning the two required hosts.
    /// Acceptance: validate the approved cohort, with historical R12 attempts retained as historical evidence.
    /// 2026-11-23: bind the R17 contract to real receipts and require a published matching hash for each model.
    /// </summary>
    [Fact]
    public void Regeneration_IsByteDeterministic()
    {
        const ulong trigger = VsfSlice1PrerequisiteContractTests.XvicFixtureCheckpoint;
        var receipts = CommittedCandidateReceipts().Select(path => (Path: path, Candidate: FixturePublisher.LoadCandidate(path))).ToArray();
        Assert.True(receipts.Length > 0, "no committed candidate receipts under docs/receipts/native-vice/*/fixture-candidates");
        var blockers = FixtureBlockers.Load(VsfSlice1RealEvidence.BlockersPath);
        var manifest = ViceSnapshotStateTransferManifestTests.LoadManifest(VsfSlice1RealEvidence.ManifestPath);
        foreach (var fixtureId in new[] { "xvic-pal-unexpanded", "xvic-ntsc-unexpanded" })
        {
            var blocker = blockers.FirstOrDefault(b => string.Equals(b.FixtureId, fixtureId, StringComparison.Ordinal));
            if (blocker is not null)
                Assert.Fail(FixtureBlockers.Message(blocker));
            // The old 100,000 measurements remain available but belong to the superseded R12 cohort.
            var group = receipts.Where(r => string.Equals(r.Candidate.FixtureId, fixtureId, StringComparison.Ordinal) && r.Candidate.Trigger != 100_000).ToArray();
            Assert.Equal(4, group.Select(r => r.Candidate.CandidatePath).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(group, r => Assert.Equal(trigger, r.Candidate.MainCpuClock));
            var runs = group.Select(x => (Receipt: x.Candidate,
                Bytes: (byte[]?)File.ReadAllBytes(FixturePublisher.FindRetainedSnapshot(x.Path, x.Candidate) ??
                    throw new InvalidDataException($"Missing raw candidate beside {x.Path}")))).ToArray();
            AssertR17Regeneration([.. runs.Select(x => new GeneratorOutcome(x.Receipt.Host, x.Receipt.Trigger,
                x.Receipt.WriteClock, x.Receipt.WriterResult, x.Bytes, x.Receipt.CandidateSha256,
                false, false, x.Receipt.ExitCode, [.. x.Receipt.BlockedIds]))]);
            var comparison = SnapshotFixtureClassifier.ClassifyPinnedXvic(fixtureId, trigger, runs,
                ["LAB-OMARCHY", "PAYTON-LEGION2"], FixtureManifest.PinnedViceCommit);
            Assert.True(comparison.IsAccepted, string.Join("; ", comparison.Reasons));
            var entry = Assert.Single(manifest.Fixtures, f => f.Path.EndsWith("/ready-" + fixtureId + ".vsf", StringComparison.Ordinal));
            Assert.Equal(comparison.AcceptedSha256, entry.Sha256);
            Assert.Equal(entry.Sha256, VsfSlice1RealEvidence.Sha256Of(Path.Combine(VsfSlice1RealEvidence.RepoRoot, entry.Path)));
        }
    }
}
