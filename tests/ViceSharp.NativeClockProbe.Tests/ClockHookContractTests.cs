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

    [Theory]
    [InlineData("empty")]
    [InlineData("zero")]
    [InlineData("native-change")]
    [InlineData("bounds")]
    [InlineData("nonmonotonic")]
    [InlineData("repeated")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IClockProbe>();
        correct.Run(Arg.Any<CycleInput[]>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);
        correct.Received(1).Run(Arg.Any<CycleInput[]>());

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<IClockProbe>();
            wrong.Run(Arg.Any<CycleInput[]>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        Reject(new(0, [.. fixture.Expected, new("unexpected", 123)]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var wrongClock = fixture.Expected.ToArray();
            wrongClock[i] = wrongClock[i] with { Clock = wrongClock[i].Clock ^ 1UL };
            Reject(new(0, wrongClock));
            var wrongKind = fixture.Expected.ToArray();
            wrongKind[i] = wrongKind[i] with { Kind = "wrong-phase" };
            Reject(new(0, wrongKind));
            Reject(new(0, fixture.Expected.Where((_, index) => index != i).ToArray()));
            Reject(new(0, [.. fixture.Expected.Take(i), fixture.Expected[i], .. fixture.Expected.Skip(i)]));
            if (i + 1 < fixture.Expected.Length)
            {
                var reordered = fixture.Expected.ToArray();
                (reordered[i], reordered[i + 1]) = (reordered[i + 1], reordered[i]);
                Reject(new(0, reordered));
            }
        }

        if (fixture.Inputs.Length != 0)
        {
            var mutating = Substitute.For<IClockProbe>();
            mutating.Run(Arg.Any<CycleInput[]>()).Returns(call =>
            {
                var input = call.Arg<CycleInput[]>();
                input[0] = input[0] with { Before = input[0].Before ^ 1UL };
                return new TraceResult(0, fixture.Expected.ToArray());
            });
            Assert.ThrowsAny<XunitException>(() => AssertProbe(mutating, name));
        }
    }
}
