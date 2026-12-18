using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>Mocks prove all assertions discriminate. These tests do not execute the C adapter.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class StdioAdapterContractTests
{
    [Theory]
    [MemberData(nameof(StdioAdapterFixtures.Cases), MemberType = typeof(StdioAdapterFixtures))]
    public void Correct_mock_passes_and_wrong_stdio_observations_are_rejected(string name)
    {
        var fixture = StdioAdapterFixtures.GetFixture(name);
        var expected = fixture.Expected;
        var correct = Substitute.For<StdioAdapterFixtures.IStdioAdapterProbe>();
        correct.Run(fixture.Input).Returns(expected);
        StdioAdapterFixtures.AssertAdapter(correct, name);
        correct.Received(1).Run(fixture.Input);

        var rejected = 0;
        void Reject(StdioAdapterFixtures.AdapterObservation observation)
        {
            var wrong = Substitute.For<StdioAdapterFixtures.IStdioAdapterProbe>();
            wrong.Run(fixture.Input).Returns(observation);
            Assert.ThrowsAny<XunitException>(() => StdioAdapterFixtures.AssertAdapter(wrong, name));
            wrong.Received(1).Run(fixture.Input);
            rejected++;
        }

        Reject(null!);
        Reject(expected with { ReturnedToNative = !expected.ReturnedToNative });
        Reject(expected with { ExitStatus = expected.ExitStatus is int status ? status ^ 1 : 71 });
        Reject(expected with { Events = null! });
        Reject(expected with { Events = [.. expected.Events, new("unexpected", "unexpected")] });
        for (var i = 0; i < expected.Events.Length; i++)
        {
            var changed = expected.Events.ToArray();
            changed[i] = changed[i] with { Operation = "wrong-operation" };
            Reject(expected with { Events = changed });
            changed = expected.Events.ToArray();
            changed[i] = changed[i] with { Stream = "wrong-stream" };
            Reject(expected with { Events = changed });
            changed = expected.Events.ToArray();
            changed[i] = changed[i] with { Value = changed[i].Value + "!" };
            Reject(expected with { Events = changed });
            Reject(expected with { Events = expected.Events.Where((_, index) => index != i).ToArray() });
            Reject(expected with { Events = [.. expected.Events.Take(i), expected.Events[i], .. expected.Events.Skip(i)] });
            if (i + 1 < expected.Events.Length)
            {
                changed = expected.Events.ToArray();
                (changed[i], changed[i + 1]) = (changed[i + 1], changed[i]);
                Reject(expected with { Events = changed });
            }
        }
        Assert.Equal(6 * expected.Events.Length + 4, rejected);
    }
}
