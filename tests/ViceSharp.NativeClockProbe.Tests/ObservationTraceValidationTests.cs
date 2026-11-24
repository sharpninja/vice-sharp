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
public sealed class ObservationTraceValidationTests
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
                    if (r.Phase == "PHI1") phi1++; else phi2++;
                }

                if (r.StolenCycle) stolen++;
                if (r.HalfCycle > maxHalf) maxHalf = r.HalfCycle;
                var expectedPhase = expectedHalf % 2 == 0 ? "PHI1" : "PHI2";
                if (r.HalfCycle != expectedHalf || r.Phase != expectedPhase || (r.Phase == "PHI1" && r.Access != "idle"))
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

    [Fact]
    public void Embedded_sample_validates_with_one_tolerated_idle_missing_data()
    {
        var s = Validate("sample", Sample.Split('\n'));
        Assert.Equal(6, s.ObsLines);
        Assert.Equal(5, s.Records);
        Assert.Equal(1, s.IdlePhi2MissingData);
        Assert.Equal(0, s.OtherErrors);
        Assert.Equal(0, s.SequenceFaults);
        Assert.Equal(2, s.Stolen);
        Assert.Equal(5, s.MaxHalfCycle);
    }

    [Fact]
    public void Sample_faults_are_detected()
    {
        var malformed = Validate("m", Sample.Replace("read,65532", "fetch,65532").Split('\n'));
        Assert.Equal(1, malformed.OtherErrors);
        Assert.StartsWith("Malformed:Access", malformed.FirstOtherError);
        // A skipped index faults the line that skipped and the line after it (which no longer follows the skipped one).
        var skipped = Validate("s", Sample.Replace("VICE_OBS,1,4,", "VICE_OBS,1,6,").Split('\n'));
        Assert.Equal(2, skipped.SequenceFaults);
        var phi1Read = Validate("p", Sample.Replace("PHI1,0,1,idle,0,17", "PHI1,0,1,read,0,17").Split('\n'));
        Assert.Equal(1, phi1Read.SequenceFaults);
        var missingClock = Validate("c", Sample.Replace("write,53280,7,2,0,22", "write,53280,7,2,0,").Split('\n'));
        Assert.Equal(1, missingClock.OtherErrors);
        Assert.StartsWith("Missing:Clock", missingClock.FirstOtherError);
    }

    /// <summary>
    /// 2026-11-24, TEST-VICE-001 ac-04. An absent idle PHI2 byte must not
    /// bypass validation of the interrupt mask, stolen bit, or native clock.
    /// </summary>
    public static TheoryData<string, string> IdleRowControls => new()
    {
        { "VICE_OBS,1,3,PHI2,1,0,idle,0,,0,1,21", "" },
        { "VICE_OBS,1,3,PHI2,1,0,idle,0,,128,1,21", "Malformed:InterruptMask" },
        { "VICE_OBS,1,3,PHI2,1,0,idle,0,,0,2,21", "Malformed:StolenCycle" },
        { "VICE_OBS,1,3,PHI2,1,0,idle,0,,0,1,", "Missing:Clock" }
    };

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Prove the idle-row assertion against independent summaries.</summary>
    [Theory]
    [MemberData(nameof(IdleRowControls))]
    public void Idle_row_assertions_reject_bypassed_fields(string row, string expectedError)
    {
        var correct = expectedError.Length == 0
            ? new IdleRowResult(1, 0, null)
            : new IdleRowResult(0, 1, expectedError + " | " + row);
        AssertIdleRow(expectedError, row, correct);
        Assert.ThrowsAny<XunitException>(() => AssertIdleRow(expectedError, row,
            correct with { OtherErrors = correct.OtherErrors + 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertIdleRow(expectedError, row,
            correct with { FirstOtherError = "wrong field" }));
    }

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Bind the same idle-row controls to the trace decoder.</summary>
    [Theory]
    [MemberData(nameof(IdleRowControls))]
    public void Idle_row_validation_checks_fields_after_missing_data(string row, string expectedError)
    {
        var trace = Sample.Replace("VICE_OBS,1,3,PHI2,1,0,idle,0,,0,1,21", row, StringComparison.Ordinal);
        var result = Validate("idle-control", trace.Split('\n'));
        AssertIdleRow(expectedError, row, new(result.IdlePhi2MissingData, result.OtherErrors, result.FirstOtherError));
    }

    private sealed record IdleRowResult(long IdleMissingData, long OtherErrors, string? FirstOtherError);

    private static void AssertIdleRow(string expectedError, string row, IdleRowResult result)
    {
        if (expectedError.Length == 0)
        {
            Assert.Equal(1, result.IdleMissingData);
            Assert.Equal(0, result.OtherErrors);
            Assert.Null(result.FirstOtherError);
        }
        else
        {
            Assert.Equal(0, result.IdleMissingData);
            Assert.Equal(1, result.OtherErrors);
            Assert.Equal(expectedError + " | " + row, result.FirstOtherError);
        }
    }

    public static IEnumerable<object?[]> TraceFiles
    {
        get
        {
            // An explicit file list first (the runner names the gated traces; a stock run has no observer and
            // therefore no VICE_OBS lines), then a directory, then the embedded sample.
            var list = Environment.GetEnvironmentVariable("VICESHARP_OBS_TRACE_FILES");
            if (!string.IsNullOrEmpty(list))
            {
                var named = list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(File.Exists).ToArray();
                if (named.Length > 0) return named.Select(f => new object[] { f });
            }
            var dir = Environment.GetEnvironmentVariable("VICESHARP_OBS_TRACE_DIR");
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                var files = Directory.GetFiles(dir, "*.stderr").OrderBy(f => f, StringComparer.Ordinal).ToArray();
                if (files.Length > 0) return files.Select(f => new object[] { f });
            }
            return [[null]];
        }
    }

    /// <summary>
    /// PLAN-NATIVERESTORE-001 R16, 2026-11-23. Use a stable display identity for
    /// the built-in sample and validate external traces at their supplied paths.
    /// Both paths retain counts and reject framing, field and sequence errors.
    /// </summary>
    [Theory]
    [MemberData(nameof(TraceFiles))]
    public void Trace_file_validates_and_its_summary_is_retained(string? file)
    {
        if (file is null)
        {
            file = Path.Combine(AppContext.BaseDirectory, "obs-trace-sample.stderr");
            File.WriteAllText(file, Sample);
        }
        var summary = Validate(file, File.ReadLines(file));
        File.WriteAllText(file + ".obs-validation.json", JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));
        Assert.True(summary.ObsLines > 0, "no VICE_OBS lines in " + file);
        Assert.True(summary.OtherErrors == 0, $"{file}: {summary.OtherErrors} decode errors, first: {summary.FirstOtherError}");
        Assert.True(summary.SequenceFaults == 0, $"{file}: {summary.SequenceFaults} sequence faults, first: {summary.FirstSequenceFault}");
        // Every cycle has one PHI1 record and one PHI2 line, the latter either decoded or the tolerated idle-missing form.
        Assert.Equal(summary.Phi1, summary.Phi2 + summary.IdlePhi2MissingData);
    }
}
