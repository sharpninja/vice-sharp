using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first assertions for the x64sc per-cycle seam. The x64sc CPU core's CLK_INC (c64cpusc.c 47 to 51)
/// increments maincpu_clk and then ORs the int returned by vicii_cycle() into maincpu_ba_low_flags, so the
/// wrapper must forward the real call unchanged, observe the clock after it, publish the returned BA flags for
/// the adapter (the core has not ORed them in yet when the hook runs), and return them untouched.
/// FR-VICE-001 AC2/AC4, TR-VICE-ORACLE-001 AC2/AC3/AC5, TEST-VICE-001 AC2/AC4. PLAN-OBSERVER-001 S2b prerequisite.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ClockHookX64scContractTests
{
    public sealed record CycleInput(ulong Before, ulong AfterReal, int BaFlags);
    public sealed record TraceEvent(string Kind, ulong Clock, int Ba);
    public sealed record TraceResult(int ExitCode, TraceEvent[] Events);
    public sealed record Fixture(CycleInput[] Inputs, TraceEvent[] Expected);

    public interface IX64scClockProbe
    {
        TraceResult Run(CycleInput[] inputs);
    }

    public static Fixture GetFixture(string name) => name switch
    {
        "empty" => new([], []),
        "zero" => new([new(0, 0, 0)], [new("real", 0, 0), new("observe", 0, 0), new("end", 0, 0)]),
        "ba-low" => new([new(7, 11, 1)], [new("real", 7, 1), new("observe", 11, 1), new("end", 11, 1)]),
        "ba-mixed" => new([new(3, 4, 0), new(4, 5, 2), new(5, 6, 3)],
            [new("real", 3, 0), new("observe", 4, 0), new("end", 4, 0),
             new("real", 4, 2), new("observe", 5, 2), new("end", 5, 2),
             new("real", 5, 3), new("observe", 6, 3), new("end", 6, 3)]),
        "bounds" => new([new(ulong.MaxValue, 0, int.MaxValue)],
            [new("real", ulong.MaxValue, int.MaxValue), new("observe", 0, int.MaxValue), new("end", 0, int.MaxValue)]),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    internal static void AssertProbe(IX64scClockProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var input = fixture.Inputs.ToArray();
        var actual = probe.Run(input);
        Assert.NotNull(actual);
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(fixture.Expected, actual.Events);
        Assert.Equal(fixture.Inputs, input);
    }
}
