using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-OBSERVER-001 slice S2a: the bus adapter that carries the observer's events to the host ahead of the
/// gate record for the same cycle, without modifying the retained gate adapter (gate-observer.c bytes preserved):
/// tools/immutable-vice/bus-adapter.c wraps vice_sharp_observe_clock (a cross-object call from clock-observer.c),
/// runs the observer's per-cycle hook first, then the real gate; its sink writes "VICE_BUS,&lt;kind&gt;,&lt;detail&gt;\n"
/// to stderr, the stream the gate already publishes on and flushes before reading stdin. A sink write failure stops
/// with status 72 (VICE_BUS_STOP,72) without returning to native code. FR-VICE-001 AC2/AC4, TR-VICE-ORACLE-001
/// AC2/AC3/AC5, TEST-VICE-001 AC2/AC4. Output-channel choice is plan item 6 (operator-confirm item 3).
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public static class BusAdapterFixtures
{
    public sealed record AdapterCase(string Name, bool Wait, string Input, bool CloseStderr, bool Resume = false);
    public sealed record AdapterExpected(int[] ExitCodes, string? Stderr, string? Stdout, string? ForbiddenStdout = null);
    public sealed record AdapterObservation(int ExitCode, string? Stderr, string Stdout);
    public interface IBusAdapterProbe { AdapterObservation Run(AdapterCase c); }

    public static string Nl => RealStdioFixtures.Nl;

    // S4b: with VICESHARP_BUS_RAW=1 the raw access line stays; the adapter then composes the two VICE_OBS
    // lines of the cycle (the test glue obs-fields-double.c reports x64sc rules, BA high, mask 0, no PHI1
    // value, not stolen) and only then runs the real gate adapter, so every line of a cycle precedes its gate record.
    private static string Cycle(int clock) =>
        $"VICE_BUS,access,read,4660,145,{clock}{Nl}VICE_BUS,cycle,{clock}{Nl}" +
        $"VICE_OBS,1,{(clock - 7) * 2},PHI1,0,1,idle,0,,0,0,{clock}{Nl}VICE_OBS,1,{(clock - 7) * 2 + 1},PHI2,1,1,read,4660,145,0,0,{clock}{Nl}" +
        $"VICE_GATE,{clock}{Nl}";
    private static string Init => $"VICE_BUS,repatch,514,1{Nl}";

    // PLAN-NATIVERESTORE-001 D5 resume boundary (LAB-OMARCHY 2026-10-21T06:43, raw trace lines 15205770 to 15205780):
    // an access pending when the snapshot resume record is written belongs to the pre-load world. It is reported
    // as VICE_BUS,preload and never attributed to a cycle; the opcode fetch at the restored PC that follows in the
    // same slot is the cycle's access (not "extra").
    private static string ResumeCycle(int clock) =>
        $"VICE_BUS,access,read,4660,145,{clock}{Nl}VICE_BUS,preload,read,4660,145{Nl}VICE_SNAP,resume,{clock},0,0,0,0,4661,32{Nl}" +
        $"VICE_BUS,access,read,4661,144,{clock}{Nl}VICE_BUS,cycle,{clock}{Nl}" +
        $"VICE_OBS,1,{(clock - 7) * 2},PHI1,0,1,idle,0,,0,0,{clock}{Nl}VICE_OBS,1,{(clock - 7) * 2 + 1},PHI2,1,1,read,4661,144,0,0,{clock}{Nl}" +
        $"VICE_GATE,{clock}{Nl}";

    public static IEnumerable<object[]> Cases => new[]
    {
        "continue-both", "continue-then-quit", "eof-first", "broken-stderr", "resume-boundary"
    }.Select(n => new object[] { n });

    public static (AdapterCase Case, AdapterExpected Expected) Get(string name) => name switch
    {
        "continue-both" => (new(name, false, "cc", false),
            new([0], Init + Cycle(7) + Cycle(8), $"init,0{Nl}NATIVE_AFTER,7{Nl}NATIVE_AFTER,8{Nl}")),
        "continue-then-quit" => (new(name, false, "cq", false),
            new([67], Init + Cycle(7) + Cycle(8) + $"VICE_GATE_STOP,67{Nl}", null, "NATIVE_AFTER,8")),
        "eof-first" => (new(name, false, "", false),
            new([66], Init + Cycle(7) + $"VICE_GATE_STOP,66{Nl}", null, "NATIVE_AFTER")),
        // The first sink write (repatch after the rebuild) hits the closed pipe: stop 72, nothing returns to native.
        "broken-stderr" => (new(name, true, "cc", true), new([72], null, null, "NATIVE_AFTER")),
        "resume-boundary" => (new(name, false, "cc", false, Resume: true),
            new([0], Init + Cycle(7) + ResumeCycle(8), $"init,0{Nl}NATIVE_AFTER,7{Nl}NATIVE_AFTER,8{Nl}")),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public static void AssertAdapter(IBusAdapterProbe probe, string name)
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
