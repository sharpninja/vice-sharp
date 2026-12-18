using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Phase C step 2 real-stdio contract: the unmodified adapter on real pipes (Fixtures/stdio-real-driver.c).
/// Expected stderr bytes and exit statuses come from the gate protocol in STDIO-ADAPTER-SLICE.md; the C runtime's
/// text-mode line ending is part of the expectation (CRLF under the Windows MSVCRT, LF elsewhere), never normalized.
/// Native stdout after a gate stop is measured, not asserted (C11 7.22.4.5 leaves flushing on _Exit
/// implementation-defined); the measurement is written to the evidence folder.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public static class RealStdioFixtures
{
    public sealed record RealCase(string Name, bool Wait, string Input, bool CloseStderr);
    /// <summary>
    /// Stderr null means the test closed the pipe and observes only the exit status. ExitCodes lists every status
    /// the protocol allows for the case; ForbiddenStdout, when set, must not appear (it proves no return to native).
    /// </summary>
    public sealed record RealExpected(int[] ExitCodes, string? Stderr, string? Stdout, string? ForbiddenStdout = null);
    public sealed record RealObservation(int ExitCode, string? Stderr, string Stdout);
    public interface IRealStdioProbe { RealObservation Run(RealCase c); }

    public static string Nl => OperatingSystem.IsWindows() ? "\r\n" : "\n";

    public static IEnumerable<object[]> Cases => new[]
    {
        "continue-both", "continue-then-quit", "eof-first", "uppercase-first", "broken-stderr"
    }.Select(n => new object[] { n });

    public static (RealCase Case, RealExpected Expected) Get(string name) => name switch
    {
        "continue-both" => (new(name, false, "cc", false), new([0], $"VICE_GATE,7{Nl}VICE_GATE,8{Nl}",
            $"NATIVE_BEFORE{Nl}NATIVE_AFTER,7{Nl}NATIVE_AFTER,8{Nl}")),
        "continue-then-quit" => (new(name, false, "cq", false), new([67], $"VICE_GATE,7{Nl}VICE_GATE,8{Nl}VICE_GATE_STOP,67{Nl}", null)),
        "eof-first" => (new(name, false, "", false), new([66], $"VICE_GATE,7{Nl}VICE_GATE_STOP,66{Nl}", null)),
        "uppercase-first" => (new(name, false, "C", false), new([68], $"VICE_GATE,7{Nl}VICE_GATE_STOP,68{Nl}", null)),
        // Publication to a closed stderr must fail closed: the protocol stops with 64 when fprintf reports the
        // failure and 65 when the C runtime buffers it and fflush reports it (observed 65 under the Windows MSVCRT,
        // 2026-10-19). Either way execution never returns to native, so no NATIVE_AFTER line may appear.
        "broken-stderr" => (new(name, true, "gc", true), new([64, 65], null, null, "NATIVE_AFTER")),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>Shared assertion for mocks and the real process. Stdout is asserted only where Expected.Stdout is set.</summary>
    public static void AssertReal(IRealStdioProbe probe, string name)
    {
        var (c, e) = Get(name);
        var actual = probe.Run(c);
        Assert.NotNull(actual);
        Assert.Contains(actual.ExitCode, e.ExitCodes);
        Assert.Equal(e.Stderr, actual.Stderr);
        if (e.Stdout is not null) Assert.Equal(e.Stdout, actual.Stdout);
        if (e.ForbiddenStdout is not null) Assert.DoesNotContain(e.ForbiddenStdout, actual.Stdout, StringComparison.Ordinal);
    }
}
