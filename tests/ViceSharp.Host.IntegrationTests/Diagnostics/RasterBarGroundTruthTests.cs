using System;
using System.Collections.Generic;
using System.IO;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// FR/TR/TEST: FR-VICII-RASTER-001 / TR-LOCKSTEP-VSF-001 / TEST-RASTERBAR-GT-001.
///
/// Ground-truth raster-bar schedule capture for the "Pieces of Light" demo segment.
/// Resumes a user-staged x64sc .vsf (the PROUDLY-PRESENT screen, where the $1229
/// stable-raster bar engine is live) into the embedded VICE shim - the authoritative
/// reference the user pointed at ("the raster bars are correctly aligned in VICE") -
/// and records, for every VIC border/background colour write the CPU performs, the
/// raster line and in-line cycle at which it lands.
///
/// This is the reference schedule the managed core must reproduce. It deliberately
/// detects writes by opcode at the program counter (STA $D020 = 8D 20 D0,
/// STA $D021 = 8D 21 D0) rather than by a hard-coded handler address, so it captures
/// EVERY bar write regardless of which IRQ source (raster vs CIA timer) drove it -
/// the "two different IRQ sources" the user suspected.
///
/// Snapshot-gated: skips cleanly when the shim or the staged .vsf is absent, so it
/// never runs in CI without the fixture present.
/// </summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
/// <remarks>2026-12-13, TR-LOCKSTEP-VSF-001/ac-01. Physically separate the retained native/ROM diagnostics from unit tests; preserve all cases, assertions and legacy quarantine. Explicit runtime fixture/output configuration replaces workstation fallbacks; no product behavior or acceptance change.</remarks>
[Trait("Category", "Integration")]
[Trait("Category", "Diagnostic")]
[Collection("NativeVice")]
public sealed class RasterBarGroundTruthTests
{
    private const string ModelSelector = "c64";

    // ~3 PAL frames at 63 cycles x 312 lines = 19656 cycles/frame. Enough to catch
    // several complete passes of the 31-bar engine.
    private const long MaxCycles = 4 * 19656;

    private static readonly string[] SnapshotCandidates =
    LegacyDiagnosticFixtures.GetSnapshotCandidates();

    private readonly ITestOutputHelper _output;

    public RasterBarGroundTruthTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// FR: FR-VICII-RASTER-001, TR: TR-LOCKSTEP-VSF-001, TEST: TEST-RASTERBAR-GT-001.
    /// Use case: capture the authoritative raster-bar schedule - resume the user-staged
    /// Pieces-of-Light .vsf in the embedded VICE shim and record, for every STA $D020 /
    /// STA $D021 the CPU reaches (rising-edge opcode detection at the PC, so writes from
    /// EVERY IRQ source are caught), the raster line and in-line cycle where it lands,
    /// over ~4 PAL frames.
    /// Acceptance: the .vsf resumes with rc 0, and the captured colour-write schedule is
    /// non-empty (an empty schedule means the live demo state did not resume, not a
    /// passing no-op); the schedule is written to artifacts/rastercmp/groundtruth-bars.txt.
    /// Skips when the shim or the staged .vsf is absent.
    /// </summary>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void GroundTruth_RasterBarSchedule_FromUserSnapshot()
    {
        if (!ViceNative.IsAvailable)
        {
            Assert.Skip(ViceNative.AvailabilityMessage);
            return;
        }

        var vsf = Array.Find(SnapshotCandidates, File.Exists);
        if (vsf is null)
        {
            Assert.Skip("Staged demo .vsf snapshot not present.");
            return;
        }

        using var native = ViceNative.CreateInstance(ModelSelector);
        native.Reset();
        var rc = native.ReadSnapshot(vsf);
        var err = ViceNative.SnapshotLastError();
        Assert.True(rc == 0,
            $"Staged demo .vsf must resume in the shim; rc={rc}, snapshot_last_error={err}.");

        var entry = (ushort)(native.PeekRam(0x0314) | (native.PeekRam(0x0315) << 8));
        var vic = native.GetVicState();
        _output.WriteLine(
            $"resumed rc={rc} err={err}; CINV $0314 -> ${entry:X4}; " +
            $"start VIC line=${vic.RasterLine:X3} cyc={vic.RasterCycle} bad={vic.BadLine}");
        _output.WriteLine("---- ground-truth colour-write schedule (VICE shim) ----");
        _output.WriteLine("idx  reg     PC    X   color  rasterLine  inLineCycle  dCycle");

        var samples = CaptureGroundTruthSamples(native);

        var lines = new List<string>
        {
            $"# ground-truth raster-bar schedule (VICE shim) from {Path.GetFileName(vsf)}",
            $"# CINV $0314 -> ${entry:X4}; start line=${vic.RasterLine:X3} cyc={vic.RasterCycle}",
            "idx\treg\tPC\tX\tcolor\trasterLine\tinLineCycle\tdCycle",
        };

        for (var i = 0; i < samples.Count; i++)
        {
            var smp = samples[i];
            var row =
                $"{i}\t$D0{smp.Register:X2}\t{smp.Pc:X4}\t{smp.X:X2}\t{smp.Color:X2}\t" +
                $"{smp.RasterLine}\t{smp.InLineCycle}\t{smp.DeltaCycle}";
            lines.Add(row);
            _output.WriteLine(row);
        }

        _output.WriteLine($"---- total colour writes captured: {samples.Count} over {MaxCycles} cycles ----");

        TryWriteArtifact("groundtruth-bars.txt", lines);

        // The bar engine must actually run in this snapshot; an empty schedule means
        // the snapshot did not resume into the live demo state (the real failure to
        // surface), not a passing no-op.
        Assert.NotEmpty(samples);
    }

    private void TryWriteArtifact(string fileName, IEnumerable<string> lines)
    {
        try
        {
            var outDir = LegacyDiagnosticFixtures.GetOutputDirectory();
            Directory.CreateDirectory(outDir);
            var path = Path.Combine(outDir, fileName);
            File.WriteAllLines(path, lines);
            _output.WriteLine($"wrote {path}");
            return;
        }
        catch (Exception ex)
        {
            _output.WriteLine($"artifact write skipped: {ex.Message}");
        }
    }

    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Sample(
        byte Register,
        ushort Pc,
        byte X,
        byte Color,
        ushort RasterLine,
        byte InLineCycle,
        long NativeCycle,
        long DeltaCycle);

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static List<Sample> CaptureGroundTruthSamples(IViceNative native)
    {

        var samples = new List<Sample>(256);
        bool wasAtStore = false;
        long prevCycle = 0;

        for (long i = 0; i < MaxCycles; i++)
        {
            native.Step();
            var s = native.GetState();

            // Rising-edge detect: capture once when the PC first lands on a
            // STA $D020 / STA $D021 instruction, not on every master cycle the
            // multi-cycle store occupies.
            var op = native.PeekRam(s.PC);
            var lo = native.PeekRam((ushort)(s.PC + 1));
            var hi = native.PeekRam((ushort)(s.PC + 2));
            var isBorderStore = op == 0x8D && hi == 0xD0 && (lo == 0x20 || lo == 0x21);

            if (isBorderStore && !wasAtStore)
            {
                var v = native.GetVicState();
                samples.Add(new Sample(
                    Register: lo,
                    Pc: s.PC,
                    X: s.X,
                    Color: s.A,
                    RasterLine: v.RasterLine,
                    InLineCycle: v.RasterCycle,
                    NativeCycle: s.Cycle,
                    DeltaCycle: s.Cycle - prevCycle));
                prevCycle = s.Cycle;
            }

            wasAtStore = isBorderStore;
        }

        return samples;
    }
}
