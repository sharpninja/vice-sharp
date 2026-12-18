using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first fail-closed external cycle permission contract. See GATE-SLICE.md.
/// FR-VICE-001 AC2/AC4; TR-VICE-ORACLE-001 AC2/AC3/AC5; TEST-VICE-001 AC2/AC4.
/// Correct and deliberately wrong providers exercise identical result/order assertions.
/// </summary>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ClockGateContractTests
{

    [Theory]
    [MemberData(nameof(Cases))]
    public void Correct_mock_passes_and_every_wrong_gate_result_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IGateProbe>();
        correct.Run(fixture.Input).Returns(new GateResult(fixture.Status, fixture.Events));
        AssertGate(correct, name);
        correct.Received(1).Run(fixture.Input);

        void Reject(GateResult result)
        {
            var wrong = Substitute.For<IGateProbe>();
            wrong.Run(fixture.Input).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertGate(wrong, name));
        }

        Reject(null!);
        Reject(new(fixture.Status ^ 1, fixture.Events));
        Reject(new(fixture.Status, null!));
        Reject(new(fixture.Status, [.. fixture.Events, new("unexpected", 0)]));
        for (var i = 0; i < fixture.Events.Length; i++)
        {
            var changed = fixture.Events.ToArray();
            changed[i] = changed[i] with { Value = changed[i].Value ^ 1UL };
            Reject(new(fixture.Status, changed));
            changed = fixture.Events.ToArray();
            changed[i] = changed[i] with { Kind = "wrong-phase" };
            Reject(new(fixture.Status, changed));
            Reject(new(fixture.Status, fixture.Events.Where((_, index) => index != i).ToArray()));
            Reject(new(fixture.Status, [.. fixture.Events.Take(i), fixture.Events[i], .. fixture.Events.Skip(i)]));
            if (i + 1 < fixture.Events.Length)
            {
                changed = fixture.Events.ToArray();
                (changed[i], changed[i + 1]) = (changed[i + 1], changed[i]);
                Reject(new(fixture.Status, changed));
            }
        }
    }
}
