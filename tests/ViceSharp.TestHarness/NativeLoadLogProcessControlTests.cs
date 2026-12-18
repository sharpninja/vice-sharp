using System.Diagnostics;
using System.Reflection;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// PLAN-NATIVERESTORE-001 D2 load detector, fresh-process controls (round 4 N11; round 5 N16); TR-VICE-ORACLE-001
/// AC2 and AC4. Each scenario runs the probe console in a new process with VICESHARP_NATIVE_LOAD_LOG pointing at a
/// fresh file, so the once-per-process resolvers are observed cold. Positive controls (xvic first, x64 first, alias
/// and fallback probing, a failing load) must show their attempts in their own logs; the managed fake and the empty
/// scenario must leave the log empty; an unwritable log fails the process loudly. These assertions are host
/// independent: a host that carries a real library records resolved and loaded or failed lines, a host without one
/// records unresolved lines.
/// </summary>
/// <remarks>2026-12-12: TR-VICE-ORACLE-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class NativeLoadLogProcessControlTests
{
    /// <summary>
    /// 2026-11-26, TR-VICE-ORACLE-001 ac-02/ac-04. Locate the companion
    /// probe beside the executing checkout when the assembly came from another host.
    /// </summary>
    private static string ProbePath()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var sourceDirectory = TestHarnessSource.FindDirectory();
        var configuration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? "Debug";
        var path = Path.GetFullPath(Path.Combine(sourceDirectory, "..", "..", "tools", "ViceSharp.NativeLoadProbe", "bin", configuration, "net10.0", "ViceSharp.NativeLoadProbe.dll"));
        Assert.True(File.Exists(path), $"probe not built: {path}");
        return path;
    }

    private static (int ExitCode, string[] Log, string StdOut, string StdErr) RunProbe(string scenario, string? logPath = null)
    {
        logPath ??= Path.Combine(Path.GetTempPath(), "vicesharp-load-log-" + Guid.NewGuid().ToString("N") + ".log");
        // Like the Nuke Test target (round 4 N11), the launcher creates the empty log before the process starts, so
        // "exists and is empty" is a statement about the process, never about whether the audit type was touched.
        File.WriteAllText(logPath, string.Empty);
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(ProbePath());
        start.ArgumentList.Add(scenario);
        start.Environment["VICESHARP_NATIVE_LOAD_LOG"] = logPath;
        start.Environment.Remove("VICESHARP_ROM_PATH");
        start.Environment.Remove("VICE_DATA_PATH");
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(120_000), "probe did not exit");
        var log = File.Exists(logPath) ? File.ReadAllLines(logPath) : null;
        if (File.Exists(logPath))
            File.Delete(logPath);
        Assert.NotNull(log);
        return (process.ExitCode, log, stdout, stderr);
    }

    private static readonly string[] ProbeOutcomes = ["resolved", "unresolved"];
    private static readonly string[] LoadOutcomes = ["loaded", "failed"];

    private static (string Library, string Path, string Outcome) Parse(string line)
    {
        var parts = line.Split(',');
        Assert.Equal(3, parts.Length);
        return (parts[0], parts[1], parts[2]);
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC2; PLAN-NATIVERESTORE-001 D2 round 4 N11.
    /// Use case: a process that never touches the bindings is the baseline every positive control is compared to.
    /// Acceptance: the probe's empty scenario exits 0 and leaves the pre-created log empty.
    /// </summary>
    [Fact]
    public void EmptyScenario_LeavesAnEmptyLog()
    {
        var (exit, log, _, _) = RunProbe("none");
        Assert.Equal(0, exit);
        Assert.Empty(log);
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC2; PLAN-NATIVERESTORE-001 D2 R6 (a managed fake is not a consumer).
    /// Use case: tests that step a managed IViceNative double stay selected in the ordinary gate and must not log.
    /// Acceptance: the managed-fake scenario steps 1000 times, exits 0, and leaves the log empty.
    /// </summary>
    [Fact]
    public void ManagedFake_StaysSilent()
    {
        var (exit, log, stdout, _) = RunProbe("managed-fake");
        Assert.Equal(0, exit);
        Assert.Contains("managed fake stepped 1000", stdout);
        Assert.Empty(log);
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 7 N24 (availability probes are in scope).
    /// Use case: IsAvailable of either binding, in either order, is an attempt the log must show.
    /// Acceptance: a fresh process records exactly one probe line per library in call order, each with a resolved
    /// path when and only when the outcome is resolved.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="first">The existing first input.</param>
    /// <param name="second">The existing second input.</param>
    /// <remarks>2026-12-12: TR-VICE-ORACLE-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-12, TR-VICE-ORACLE-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    [Theory]
    [InlineData("x64-first", "vice_x64", "vice_xvic")]
    [InlineData("xvic-first", "vice_xvic", "vice_x64")]
    public void AvailabilityProbes_AreRecordedOncePerLibraryInCallOrder(string scenario, string first, string second)
    {
        var (exit, log, _, stderr) = RunProbe(scenario);
        Assert.True(exit == 0, stderr);
        Assert.Equal(2, log.Length);
        var a = Parse(log[0]);
        var b = Parse(log[1]);
        Assert.Equal(first, a.Library);
        Assert.Equal(second, b.Library);
        Assert.Contains(a.Outcome, ProbeOutcomes, global::System.StringComparer.Ordinal);
        Assert.Contains(b.Outcome, ProbeOutcomes, global::System.StringComparer.Ordinal);
        Assert.Equal(string.Equals(a.Outcome, "resolved", global::System.StringComparison.Ordinal), !string.Equals(a.Path, "none", global::System.StringComparison.Ordinal));
        Assert.Equal(string.Equals(b.Outcome, "resolved", global::System.StringComparison.Ordinal), !string.Equals(b.Path, "none", global::System.StringComparison.Ordinal));
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 4 N11 (alias and fallback probing, failing load).
    /// Use case: a library file that resolves but cannot load, including the vice-shim alias, must be visible as
    /// resolve then failure rather than disappearing into a DllNotFoundException.
    /// Acceptance: the scenario exits 2 (expected load failure) and the log holds a resolved line whose path names
    /// the planted file followed by a failed line with the same path.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="library">The existing library input.</param>
    /// <param name="fileStem">The existing fileStem input.</param>
    /// <remarks>2026-12-12: TR-VICE-ORACLE-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-12, TR-VICE-ORACLE-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    [Theory]
    [InlineData("failing-load", "vice_x64", "vice_x64")]
    [InlineData("failing-load-xvic", "vice_xvic", "vice_xvic")]
    [InlineData("alias", "vice_x64", "vice-shim")]
    public void FailingLoad_RecordsTheResolvedPathThenTheFailure(string scenario, string library, string fileStem)
    {
        var (exit, log, stdout, stderr) = RunProbe(scenario);
        Assert.True(exit == 2, $"exit {exit}; stdout {stdout}; stderr {stderr}");
        var probe = log.Select(Parse).First(l => string.Equals(l.Library, library, global::System.StringComparison.Ordinal) && ProbeOutcomes.Contains(l.Outcome, global::System.StringComparer.Ordinal));
        Assert.Equal("resolved", probe.Outcome);
        Assert.Contains(fileStem, probe.Path);
        var load = log.Select(Parse).Single(l => string.Equals(l.Library, library, global::System.StringComparison.Ordinal) && LoadOutcomes.Contains(l.Outcome, global::System.StringComparer.Ordinal));
        Assert.Equal("failed", load.Outcome);
        Assert.Equal(probe.Path, load.Path);
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 4 N11 (unwritable log fails loudly).
    /// Use case: a gate pointed at an unwritable log must fail the native attempt, never pass silently.
    /// Acceptance: with the variable naming a file in a missing directory, the x64-first scenario exits nonzero and
    /// its stderr names VICESHARP_NATIVE_LOAD_LOG; no log file exists afterwards.
    /// </summary>
    [Fact]
    public void UnwritableLog_FailsTheProcessLoudly()
    {
        var unwritable = Path.Combine(Path.GetTempPath(), "vicesharp-missing-" + Guid.NewGuid().ToString("N"), "sub", "audit.log");
        var (exit, _, stderr) = RunProbeExpectingNoLog("x64-first", unwritable);
        Assert.NotEqual(0, exit);
        Assert.Contains("VICESHARP_NATIVE_LOAD_LOG", stderr);
    }

    private static (int ExitCode, string StdOut, string StdErr) RunProbeExpectingNoLog(string scenario, string logPath)
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(ProbePath());
        start.ArgumentList.Add(scenario);
        start.Environment["VICESHARP_NATIVE_LOAD_LOG"] = logPath;
        start.Environment.Remove("VICESHARP_ROM_PATH");
        start.Environment.Remove("VICE_DATA_PATH");
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(120_000), "probe did not exit");
        Assert.False(File.Exists(logPath));
        return (process.ExitCode, stdout, stderr);
    }
}
