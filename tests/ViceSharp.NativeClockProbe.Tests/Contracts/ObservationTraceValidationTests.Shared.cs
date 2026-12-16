using System.Text.Json;
using ViceSharp.Tests.Shared;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-OBSERVER-001 S4c: validates whole VICE_OBS traces (the stderr of a gated observer run) with the real
/// observation decoder. A PHI2 idle record with no CPU access can have an absent data byte.
/// These records are counted and all their other fields are validated. Half-cycle indices must be consecutive from 0
/// alternating PHI1, PHI2, and PHI1 must always be idle. With VICESHARP_OBS_TRACE_FILES (semicolon-separated gated
/// traces, the runner's route) or VICESHARP_OBS_TRACE_DIR set, every named or *.stderr
/// file there is validated and a summary JSON is written beside it; without it, an embedded sample keeps the
/// case executable (never skipped). FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// 2026-11-24, TEST-VICE-001 ac-04. Validate later fields even when a PHI2 idle data byte is absent.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ObservationTraceValidationTests
{
    public sealed record TraceSummary(string File, long ObsLines, long Records, long Phi1, long Phi2, long IdlePhi2MissingData,
        long OtherErrors, string? FirstOtherError, long SequenceFaults, string? FirstSequenceFault, long Stolen, long MaxHalfCycle);

    internal static TraceSummary Validate(string file, IEnumerable<string> rawLines)
    {
        long obs = 0, records = 0, phi1 = 0, phi2 = 0, idleMissing = 0, other = 0, seqFaults = 0, stolen = 0, maxHalf = -1;
        string? firstOther = null, firstSeq = null;
        long expectedHalf = 0;
        foreach (var raw in rawLines)
        {
            if (!raw.StartsWith("VICE_OBS,", StringComparison.Ordinal)) continue;
            obs++;
            var line = raw.TrimEnd('\r') + "\n";
            var decode = ObservationLineCodec.Decode(line, allowMissingIdlePhi2Data: true);
            if (decode.Record is { } r)
            {
                if (r.Data is null)
                    idleMissing++;
                else
                {
                    records++;
                    if (string.Equals(r.Phase, "PHI1", global::System.StringComparison.Ordinal)) phi1++; else phi2++;
                }

                if (r.StolenCycle) stolen++;
                if (r.HalfCycle > maxHalf) maxHalf = r.HalfCycle;
                var expectedPhase = expectedHalf % 2 == 0 ? "PHI1" : "PHI2";
                if (r.HalfCycle != expectedHalf || !string.Equals(r.Phase, expectedPhase, global::System.StringComparison.Ordinal) || (string.Equals(r.Phase, "PHI1", global::System.StringComparison.Ordinal) && !string.Equals(r.Access, "idle", global::System.StringComparison.Ordinal)))
                {
                    seqFaults++;
                    firstSeq ??= raw;
                }
                expectedHalf = r.HalfCycle + 1;
            }
            else
            {
                other++;
                firstOther ??= decode.Error + " | " + raw;
            }
        }
        return new(file, obs, records, phi1, phi2, idleMissing, other, firstOther, seqFaults, firstSeq, stolen, maxHalf);
    }

    private const string Sample =
        "VICE_BUS,repatch,514,1\nVICE_OBS,1,0,PHI1,0,1,idle,0,17,0,0,20\nVICE_OBS,1,1,PHI2,1,1,read,65532,226,0,0,20\nVICE_GATE,20\n" +
        "VICE_OBS,1,2,PHI1,0,0,idle,0,18,0,1,21\nVICE_OBS,1,3,PHI2,1,0,idle,0,,0,1,21\nVICE_GATE,21\n" +
        "VICE_OBS,1,4,PHI1,0,1,idle,0,19,2,0,22\nVICE_OBS,1,5,PHI2,1,1,write,53280,7,2,0,22\nVICE_GATE,22\n";
}
