using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Shared, independent fixtures for the diagnostic stdio boundary, not native stdout retention.
/// FR-VICE-001 AC2/AC4; TR-VICE-ORACLE-001 AC2/AC3/AC5; TEST-VICE-001 AC2/AC4.
/// See STDIO-ADAPTER-SLICE.md for the mock-first order and mandatory real-binding gate.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public static class StdioAdapterFixtures
{
    public sealed record AdapterInput(ulong Clock = 7, int PublishResult = 12,
        int FlushResult = 0, int ReadResult = 99, int ErrorFlag = 0,
        int StopWriteResult = 18, int StopFlushResult = 0);

    /// <summary>Observed gate protocol interaction; not an emulator bus event.</summary>
    public sealed record StdioEvent(string Operation, string Stream, string Value = "");
    public sealed record AdapterObservation(bool ReturnedToNative, int? ExitStatus, StdioEvent[] Events);
    public sealed record AdapterFixture(AdapterInput Input, AdapterObservation Expected);
    public interface IStdioAdapterProbe { AdapterObservation Run(AdapterInput input); }

    public static IEnumerable<object[]> Cases => new[]
    {
        "continue-zero-write", "continue-positive-write", "maximum-clock", "unused-error-flag",
        "publish-negative", "publish-other-negative", "flush-negative", "flush-positive",
        "eof", "input-error-positive", "input-error-negative", "quit", "uppercase", "newline",
        "nul", "high-byte", "stop-write-failure", "stop-flush-failure", "stop-both-failures"
    }.Select(name => new object[] { name });

    /// <summary>Literal expectations derived from the approved gate protocol, never provider output.</summary>
    public static AdapterFixture GetFixture(string name) => name switch
    {
        "continue-zero-write" => CreateFixtureContinueZeroWrite(),
        "continue-positive-write" => CreateFixtureContinuePositiveWrite(),
        "maximum-clock" => CreateFixtureMaximumClock(),
        "unused-error-flag" => CreateFixtureUnusedErrorFlag(),
        "publish-negative" => CreateFixturePublishNegative(),
        "publish-other-negative" => CreateFixturePublishOtherNegative(),
        "flush-negative" => CreateFixtureFlushNegative(),
        "flush-positive" => CreateFixtureFlushPositive(),
        "eof" => CreateFixtureEof(),
        "input-error-positive" => CreateFixtureInputErrorPositive(),
        "input-error-negative" => CreateFixtureInputErrorNegative(),
        "quit" => CreateFixtureQuit(),
        "uppercase" => CreateFixtureUppercase(),
        "newline" => CreateFixtureNewline(),
        "nul" => CreateFixtureNul(),
        "high-byte" => CreateFixtureHighByte(),
        "stop-write-failure" => CreateFixtureStopWriteFailure(),
        "stop-flush-failure" => CreateFixtureStopFlushFailure(),
        "stop-both-failures" => CreateFixtureStopBothFailures(),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>Reuse without weakening when binding these same fixtures to the real adapter.</summary>
    public static void AssertAdapter(IStdioAdapterProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var actual = probe.Run(fixture.Input);
        Assert.NotNull(actual);
        Assert.Equal(fixture.Expected.ReturnedToNative, actual.ReturnedToNative);
        Assert.Equal(fixture.Expected.ExitStatus, actual.ExitStatus);
        Assert.NotNull(actual.Events);
        Assert.Equal(fixture.Expected.Events, actual.Events);
    }

    /// <summary>2026-12-12: Preserve the literal 'continue-zero-write' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureContinueZeroWrite() => new(new(Clock: 0, PublishResult: 0), new(true, null,
            [new("fprintf", "stderr", "VICE_GATE,0\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("return", "native")]));

    /// <summary>2026-12-12: Preserve the literal 'continue-positive-write' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureContinuePositiveWrite() => new(new(PublishResult: 123), new(true, null,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("return", "native")]));

    /// <summary>2026-12-12: Preserve the literal 'maximum-clock' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureMaximumClock() => new(new(Clock: ulong.MaxValue), new(true, null,
            [new("fprintf", "stderr", "VICE_GATE,18446744073709551615\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("return", "native")]));

    /// <summary>2026-12-12: Preserve the literal 'unused-error-flag' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureUnusedErrorFlag() => new(new(ErrorFlag: 1), new(true, null,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("return", "native")]));

    /// <summary>2026-12-12: Preserve the literal 'publish-negative' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixturePublishNegative() => new(new(PublishResult: -1), new(false, 64,
            [new("fprintf", "stderr", "VICE_GATE,7\n"),
             new("fprintf", "stderr", "VICE_GATE_STOP,64\n"), new("fflush", "stderr"),
             new("_Exit", "process", "64")]));

    /// <summary>2026-12-12: Preserve the literal 'publish-other-negative' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixturePublishOtherNegative() => new(new(PublishResult: -7), new(false, 64,
            [new("fprintf", "stderr", "VICE_GATE,7\n"),
             new("fprintf", "stderr", "VICE_GATE_STOP,64\n"), new("fflush", "stderr"),
             new("_Exit", "process", "64")]));

    /// <summary>2026-12-12: Preserve the literal 'flush-negative' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureFlushNegative() => new(new(FlushResult: -1), new(false, 65,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fprintf", "stderr", "VICE_GATE_STOP,65\n"), new("fflush", "stderr"),
             new("_Exit", "process", "65")]));

    /// <summary>2026-12-12: Preserve the literal 'flush-positive' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureFlushPositive() => new(new(FlushResult: 1), new(false, 65,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fprintf", "stderr", "VICE_GATE_STOP,65\n"), new("fflush", "stderr"),
             new("_Exit", "process", "65")]));

    /// <summary>2026-12-12: Preserve the literal 'eof' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureEof() => new(new(ReadResult: -1), new(false, 66,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("ferror", "stdin"),
             new("fprintf", "stderr", "VICE_GATE_STOP,66\n"), new("fflush", "stderr"),
             new("_Exit", "process", "66")]));

    /// <summary>2026-12-12: Preserve the literal 'input-error-positive' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureInputErrorPositive() => new(new(ReadResult: -1, ErrorFlag: 1), new(false, 70,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("ferror", "stdin"),
             new("fprintf", "stderr", "VICE_GATE_STOP,70\n"), new("fflush", "stderr"),
             new("_Exit", "process", "70")]));

    /// <summary>2026-12-12: Preserve the literal 'input-error-negative' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureInputErrorNegative() => new(new(ReadResult: -1, ErrorFlag: -7), new(false, 70,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("ferror", "stdin"),
             new("fprintf", "stderr", "VICE_GATE_STOP,70\n"), new("fflush", "stderr"),
             new("_Exit", "process", "70")]));

    /// <summary>2026-12-12: Preserve the literal 'quit' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureQuit() => new(new(ReadResult: 113), new(false, 67,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,67\n"),
             new("fflush", "stderr"), new("_Exit", "process", "67")]));

    /// <summary>2026-12-12: Preserve the literal 'uppercase' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureUppercase() => new(new(ReadResult: 67), new(false, 68,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,68\n"),
             new("fflush", "stderr"), new("_Exit", "process", "68")]));

    /// <summary>2026-12-12: Preserve the literal 'newline' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureNewline() => new(new(ReadResult: 10), new(false, 68,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,68\n"),
             new("fflush", "stderr"), new("_Exit", "process", "68")]));

    /// <summary>2026-12-12: Preserve the literal 'nul' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureNul() => new(new(ReadResult: 0), new(false, 68,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,68\n"),
             new("fflush", "stderr"), new("_Exit", "process", "68")]));

    /// <summary>2026-12-12: Preserve the literal 'high-byte' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureHighByte() => new(new(ReadResult: 255), new(false, 68,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,68\n"),
             new("fflush", "stderr"), new("_Exit", "process", "68")]));

    /// <summary>2026-12-12: Preserve the literal 'stop-write-failure' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureStopWriteFailure() => new(new(ReadResult: -1, StopWriteResult: -1), new(false, 66,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("ferror", "stdin"),
             new("fprintf", "stderr", "VICE_GATE_STOP,66\n"), new("fflush", "stderr"),
             new("_Exit", "process", "66")]));

    /// <summary>2026-12-12: Preserve the literal 'stop-flush-failure' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureStopFlushFailure() => new(new(ReadResult: 113, StopFlushResult: 1), new(false, 67,
            [new("fprintf", "stderr", "VICE_GATE,7\n"), new("fflush", "stderr"),
             new("fgetc", "stdin"), new("fprintf", "stderr", "VICE_GATE_STOP,67\n"),
             new("fflush", "stderr"), new("_Exit", "process", "67")]));

    /// <summary>2026-12-12: Preserve the literal 'stop-both-failures' fixture and its existing contract assertions.</summary>
    private static AdapterFixture CreateFixtureStopBothFailures() => new(new(PublishResult: -1, StopWriteResult: -2, StopFlushResult: -1),
            new(false, 64,
            [new("fprintf", "stderr", "VICE_GATE,7\n"),
             new("fprintf", "stderr", "VICE_GATE_STOP,64\n"), new("fflush", "stderr"),
             new("_Exit", "process", "64")]));
}
