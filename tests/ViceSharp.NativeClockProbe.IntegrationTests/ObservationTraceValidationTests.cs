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
    [Trait("Category", "Integration")]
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
