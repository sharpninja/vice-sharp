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

    [Theory]
    [InlineData("one")]
    [InlineData("three")]
    [InlineData("forty")]
    [InlineData("flags-mixed")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IStealProbe>();
        correct.Run(Arg.Any<StealInput>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<IStealProbe>();
            wrong.Run(Arg.Any<StealInput>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        // The real loop hidden from the hook: only "real" lines and the end, no "observe" per stolen cycle.
        Reject(new(0, fixture.Expected.Where(e => !string.Equals(e.Kind, "observe", global::System.StringComparison.Ordinal)).ToArray()));
        // Stolen flag not set, or still set after the steal returns.
        Reject(new(0, fixture.Expected.Select(e => e with { Stolen = 0 }).ToArray()));
        Reject(new(0, fixture.Expected.Select(e => string.Equals(e.Kind, "end", global::System.StringComparison.Ordinal) ? e with { Stolen = 1 } : e).ToArray()));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var wrongClock = fixture.Expected.ToArray();
            wrongClock[i] = wrongClock[i] with { Clock = wrongClock[i].Clock ^ 1UL };
            Reject(new(0, wrongClock));
            var wrongBa = fixture.Expected.ToArray();
            wrongBa[i] = wrongBa[i] with { Ba = wrongBa[i].Ba ^ 1 };
            Reject(new(0, wrongBa));
            Reject(new(0, fixture.Expected.Where((_, index) => index != i).ToArray()));
        }
    }
}
