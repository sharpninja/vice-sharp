using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first assertions for the external vic_cycle forwarding seam, not VICE parity.
/// FR-VICE-001 AC2/AC4, TR-VICE-ORACLE-001 AC2/AC3/AC5, TEST-VICE-001 AC2/AC4.
/// The real-call double may change clock state; the observer must see that state.
/// </summary>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ClockHookContractTests
{
    public sealed record CycleInput(ulong Before, ulong AfterReal);
    public sealed record TraceEvent(string Kind, ulong Clock);
    public sealed record TraceResult(int ExitCode, TraceEvent[] Events);
    public sealed record Fixture(CycleInput[] Inputs, TraceEvent[] Expected);

    /// <summary>Same seam and assertions for mocks and the later compiled C fixture.</summary>
    public interface IClockProbe
    {
        TraceResult Run(CycleInput[] inputs);
    }

    /// <summary>Literal expectations precede the wrapper implementation.</summary>
    public static Fixture GetFixture(string name) => name switch
    {
        "empty" => new([], []),
        "zero" => new([new(0, 0)], [new("real", 0), new("observe", 0), new("end", 0)]),
        "native-change" => new([new(7, 11)], [new("real", 7), new("observe", 11), new("end", 11)]),
        "bounds" => new([new(0, ulong.MaxValue), new(ulong.MaxValue, 0), new(ulong.MaxValue, ulong.MaxValue)],
            [new("real", 0), new("observe", ulong.MaxValue), new("end", ulong.MaxValue),
             new("real", ulong.MaxValue), new("observe", 0), new("end", 0),
             new("real", ulong.MaxValue), new("observe", ulong.MaxValue), new("end", ulong.MaxValue)]),
        "nonmonotonic" => new([new(9, 3), new(2, 5)],
            [new("real", 9), new("observe", 3), new("end", 3),
             new("real", 2), new("observe", 5), new("end", 5)]),
        "repeated" => new([new(4, 4), new(4, 4)],
            [new("real", 4), new("observe", 4), new("end", 4),
             new("real", 4), new("observe", 4), new("end", 4)]),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>Exact event order proves forwarding, observation ordering and preserved state.</summary>
    internal static void AssertProbe(IClockProbe probe, string name)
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
