using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-NATIVERESTORE-001 D1, decision R12 (literal checkpoint cycle) with N15, N21, N22, N28.
/// tools/immutable-vice/snapshot-checkpoint.c is armed only by VICESHARP_SNAPSHOT_AT=&lt;trigger&gt;:&lt;path&gt;. When the gate
/// clock first reaches the trigger it registers one trap through the pinned public API
/// interrupt_maincpu_trigger_trap (interrupt.h 305); the pinned core runs the trap at the next instruction boundary
/// whose copied pending mask includes it (6510dtvcore.c 354 to 412, 1758 to 1763), which can be later than the
/// trigger (a dispatched interrupt, a stolen-cycle run). The callback calls machine_write_snapshot (machine.h 145)
/// and emits checkpoint,&lt;trigger&gt;,&lt;write clock&gt; with the clock measured inside the callback, never equated to the
/// trigger; every nonzero writer result, including the +1 of vic20-snapshot.c 99 to 102, is checkpoint-fail with
/// the code. Nothing re-arms; unset or malformed configuration never registers a trap. Mock-first.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class SnapshotCheckpointContractTests
{
    /// <summary>Spec is the raw VICESHARP_SNAPSHOT_AT value or null for unset; the driver advances the clock from Start to End, and the fake core dispatches the registered trap at BoundaryClock.</summary>
    public sealed record Scenario(string? Spec, ulong Start, ulong End, ulong BoundaryClock, int WriteResult);
    public sealed record TraceResult(int ExitCode, string[] Lines);
    public sealed record Fixture(Scenario Scenario, string[] Expected);

    public interface ISnapshotCheckpointProbe
    {
        TraceResult Run(Scenario scenario);
    }

    public static Fixture GetFixture(string name) => name switch
    {
        "unset" => new(new(null, 90, 110, 100, 0), ["end,0"]),
        "exact-boundary" => new(new("100:out.vsf", 90, 110, 100, 0),
            ["trap-registered,100", "write,out.vsf", "VICE_SNAP,checkpoint,100,100", "end,1"]),
        "delayed-by-interrupt" => new(new("100:out.vsf", 90, 110, 107, 0),
            ["trap-registered,100", "write,out.vsf", "VICE_SNAP,checkpoint,100,107", "end,1"]),
        "write-fails-negative" => new(new("100:out.vsf", 90, 110, 100, -1),
            ["trap-registered,100", "write,out.vsf", "VICE_SNAP,checkpoint-fail,100,100,-1", "end,1"]),
        "write-fails-positive" => new(new("100:out.vsf", 90, 110, 100, 1),
            ["trap-registered,100", "write,out.vsf", "VICE_SNAP,checkpoint-fail,100,100,1", "end,1"]),
        "once-only" => new(new("100:out.vsf", 90, 400, 100, 0),
            ["trap-registered,100", "write,out.vsf", "VICE_SNAP,checkpoint,100,100", "end,1"]),
        "trigger-not-reached" => new(new("500:out.vsf", 1, 100, 50, 0), ["end,0"]),
        "literal-100000" => new(new("100000:fixture.vsf", 99990, 100010, 100000, 0),
            ["trap-registered,100000", "write,fixture.vsf", "VICE_SNAP,checkpoint,100000,100000", "end,1"]),
        "malformed" => new(new("abc", 90, 110, 100, 0), ["VICE_SNAP,checkpoint-fail,0,0,-2", "end,0"]),
        "missing-path" => new(new("100:", 90, 110, 100, 0), ["VICE_SNAP,checkpoint-fail,0,0,-2", "end,0"]),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public static readonly string[] FixtureNames = ["unset", "exact-boundary", "delayed-by-interrupt", "write-fails-negative", "write-fails-positive", "once-only", "trigger-not-reached", "literal-100000", "malformed", "missing-path"];

    internal static void AssertProbe(ISnapshotCheckpointProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var actual = probe.Run(fixture.Scenario);
        Assert.NotNull(actual);
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(fixture.Expected, actual.Lines);
    }
}
