using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-OBSERVER-001 S4a: VIC-II stolen cycles made visible. vicii_steal_cycles (viciisc/vicii-cycle.c 628 to 636)
/// loops "maincpu_clk++; ba_low = vicii_cycle();" inside its own object, so neither the per-cycle hook nor the gate
/// sees stolen cycles. The wrapper intercepts the cross-object call from the CPU core (mainc64cpu.c 118) and
/// executes the same three statements itself, calling vicii_cycle cross-object so every stolen cycle reaches the
/// hook with the stolen flag set; the flag is clear again when control returns to the core.
/// FR-VICE-001 AC2/AC4, TR-VICE-ORACLE-001 AC2/AC3/AC5, TEST-VICE-001 AC2/AC4.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class StealCyclesContractTests
{
    /// <summary>Clock before the steal and the BA values the VIC double returns per inner cycle (the last must be 0, which ends the loop).</summary>
    public sealed record StealInput(ulong StartClock, int[] BaSequence);
    public sealed record TraceEvent(string Kind, ulong Clock, int Ba, int Stolen);
    public sealed record TraceResult(int ExitCode, TraceEvent[] Events);
    public sealed record Fixture(StealInput Input, TraceEvent[] Expected);

    public interface IStealProbe
    {
        TraceResult Run(StealInput input);
    }

    private static TraceEvent[] Expect(ulong start, params int[] ba)
    {
        var events = new List<TraceEvent>();
        for (var i = 0; i < ba.Length; i++)
        {
            var clock = start + (ulong)i + 1;
            events.Add(new("real", clock, ba[i], 0));
            events.Add(new("observe", clock, ba[i], 1));
        }
        events.Add(new("end", start + (ulong)ba.Length, 0, 0));
        return [.. events];
    }

    public static Fixture GetFixture(string name) => name switch
    {
        "one" => new(new(10, [0]), Expect(10, 0)),
        "three" => new(new(100, [1, 1, 0]), Expect(100, 1, 1, 0)),
        "forty" => new(new(5000, [.. Enumerable.Repeat(1, 39), 0]), Expect(5000, [.. Enumerable.Repeat(1, 39), 0])),
        "flags-mixed" => new(new(7, [3, 1, 2, 0]), Expect(7, 3, 1, 2, 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    internal static void AssertProbe(IStealProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var actual = probe.Run(fixture.Input);
        Assert.NotNull(actual);
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(fixture.Expected, actual.Events);
    }
}
