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

    [Theory]
    [InlineData("empty")]
    [InlineData("zero")]
    [InlineData("ba-low")]
    [InlineData("ba-mixed")]
    [InlineData("bounds")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IX64scClockProbe>();
        correct.Run(Arg.Any<CycleInput[]>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<IX64scClockProbe>();
            wrong.Run(Arg.Any<CycleInput[]>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        Reject(new(0, [.. fixture.Expected, new("end", 0, 0)]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var wrongClock = fixture.Expected.ToArray();
            wrongClock[i] = wrongClock[i] with { Clock = wrongClock[i].Clock ^ 1UL };
            Reject(new(0, wrongClock));
            var wrongBa = fixture.Expected.ToArray();
            wrongBa[i] = wrongBa[i] with { Ba = wrongBa[i].Ba ^ 1 };
            Reject(new(0, wrongBa));
            var wrongKind = fixture.Expected.ToArray();
            wrongKind[i] = wrongKind[i] with { Kind = "wrong-phase" };
            Reject(new(0, wrongKind));
            Reject(new(0, fixture.Expected.Where((_, index) => index != i).ToArray()));
            if (i + 1 < fixture.Expected.Length)
            {
                var reordered = fixture.Expected.ToArray();
                (reordered[i], reordered[i + 1]) = (reordered[i + 1], reordered[i]);
                Reject(new(0, reordered));
            }
        }
    }
}
