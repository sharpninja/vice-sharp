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
}
