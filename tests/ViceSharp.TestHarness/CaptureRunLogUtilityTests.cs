namespace ViceSharp.TestHarness;

using ViceSharp.Core;
using Xunit;

/// <summary>
/// TR-LOCKSTEP-VSF-001. Operator utility: capture a baseline native (x64sc)
/// CPU run log from a VICE snapshot, driven entirely by environment variables
/// so baselines can be (re)captured on demand without code edits:
/// VICESHARP_CAPTURE_VSF (snapshot path), VICESHARP_CAPTURE_SECONDS (PAL
/// seconds; or VICESHARP_CAPTURE_CYCLES for an exact cycle count),
/// VICESHARP_CAPTURE_OUT (output .cpulog path). Skips cleanly when unset, so
/// the suite carries no hidden work.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: TR-LOCKSTEP-VSF-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Environment-driven operator utility that creates a native CPU baseline log at a requested cycle count; idle configuration skips rather than silently generating work. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Build/test evidence-generation infrastructure. The no-product-AC policy applies; TR-LOCKSTEP-VSF-001 is consumer context only. This utility is not an acceptance gate and was not executed. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
[Collection("NativeVice")]
public sealed class CaptureRunLogUtilityTests
{
    private const double PalClockHz = 985248.0;

    /// <summary>
    /// FR: n/a (operator tooling), TR: TR-LOCKSTEP-VSF-001.
    /// Use case: produce the baseline VICE run log for a demo snapshot (e.g.
    /// Pieces of Light intro) that SnapshotRunLogParityTests replays managed
    /// runs against.
    /// Acceptance: with the VICESHARP_CAPTURE_* variables set, the utility
    /// resumes the snapshot on the native shim, records exactly the requested
    /// number of per-cycle entries, saves a v1 cpulog to the requested path
    /// and reports its size; without them it skips.
    /// </summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: TR-LOCKSTEP-VSF-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Environment-driven operator utility that creates a native CPU baseline log at a requested cycle count; idle configuration skips rather than silently generating work. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Build/test evidence-generation infrastructure. The no-product-AC policy applies; TR-LOCKSTEP-VSF-001 is consumer context only. This utility is not an acceptance gate and was not executed. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [ViceFact]
    [Trait("Category", "ShimLegacy")]
    public void CaptureBaselineRunLog_FromEnvironment()
    {
        var vsf = Environment.GetEnvironmentVariable("VICESHARP_CAPTURE_VSF");
        var outPath = Environment.GetEnvironmentVariable("VICESHARP_CAPTURE_OUT");
        var seconds = Environment.GetEnvironmentVariable("VICESHARP_CAPTURE_SECONDS");
        var cyclesRaw = Environment.GetEnvironmentVariable("VICESHARP_CAPTURE_CYCLES");

        if (string.IsNullOrWhiteSpace(vsf) || string.IsNullOrWhiteSpace(outPath)
            || (string.IsNullOrWhiteSpace(seconds) && string.IsNullOrWhiteSpace(cyclesRaw)))
        {
            Assert.Skip("Capture utility idle: set VICESHARP_CAPTURE_VSF, VICESHARP_CAPTURE_OUT and VICESHARP_CAPTURE_SECONDS (or _CYCLES).");
        }

        Assert.True(File.Exists(vsf), $"snapshot not found: {vsf}");

        var cycles = !string.IsNullOrWhiteSpace(cyclesRaw)
            ? int.Parse(cyclesRaw, global::System.Globalization.CultureInfo.CurrentCulture)
            : checked((int)Math.Round(double.Parse(seconds!, global::System.Globalization.CultureInfo.CurrentCulture) * PalClockHz));

        LockstepValidator.SaveNativeRunLog(vsf!, cycles, outPath!);

        Assert.True(File.Exists(outPath), $"capture did not produce {outPath}");
        var info = new FileInfo(outPath!);
        Assert.True(info.Length > 0, "capture produced an empty log");
    }
}
