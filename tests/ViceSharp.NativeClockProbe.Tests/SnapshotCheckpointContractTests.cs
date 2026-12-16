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

    [Fact]
    public void Write_clock_is_the_measured_callback_clock_and_a_trap_is_registered_at_most_once()
    {
        foreach (var name in FixtureNames)
        {
            var f = GetFixture(name);
            var registrations = f.Expected.Count(l => l.StartsWith("trap-registered,", StringComparison.Ordinal));
            Assert.True(registrations <= 1);
            Assert.Equal("end," + registrations.ToString(CultureInfo.InvariantCulture), f.Expected[^1]);
            foreach (var line in f.Expected.Where(l => l.StartsWith("VICE_SNAP,checkpoint,", StringComparison.Ordinal)))
            {
                var parts = line.Split(',');
                Assert.Equal(f.Scenario.BoundaryClock.ToString(CultureInfo.InvariantCulture), parts[3]);
                Assert.True(ulong.Parse(parts[3], CultureInfo.InvariantCulture) >= ulong.Parse(parts[2], CultureInfo.InvariantCulture));
            }
            if (f.Scenario.WriteResult != 0 && registrations == 1)
                Assert.Contains(f.Expected, l => l.StartsWith("VICE_SNAP,checkpoint-fail,", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("unset")]
    [InlineData("exact-boundary")]
    [InlineData("delayed-by-interrupt")]
    [InlineData("write-fails-negative")]
    [InlineData("write-fails-positive")]
    [InlineData("once-only")]
    [InlineData("trigger-not-reached")]
    [InlineData("literal-100000")]
    [InlineData("malformed")]
    [InlineData("missing-path")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<ISnapshotCheckpointProbe>();
        correct.Run(Arg.Any<Scenario>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<ISnapshotCheckpointProbe>();
            wrong.Run(Arg.Any<Scenario>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(new(0, fixture.Expected[..^1]));
        Reject(new(0, [.. fixture.Expected, "trap-registered,100"]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var altered = fixture.Expected.ToArray();
            altered[i] = altered[i] + "0";
            Reject(new(0, altered));
        }
        if (fixture.Expected.Any(l => l.StartsWith("VICE_SNAP,checkpoint,", StringComparison.Ordinal)))
        {
            // A write clock equal to the trigger when the boundary was later would hide the delay (N22).
            var equated = fixture.Expected.Select(l => l.StartsWith("VICE_SNAP,checkpoint,", StringComparison.Ordinal) ? "VICE_SNAP,checkpoint,100,100" : l).ToArray();
            if (!fixture.Expected.SequenceEqual(equated, global::System.StringComparer.Ordinal)) Reject(new(0, equated));
            // A positive writer result reported as success must be rejected (N28).
            var successOnFail = fixture.Expected.Select(l => l.Replace("checkpoint-fail,100,100,1", "checkpoint,100,100", StringComparison.Ordinal)).ToArray();
            if (!fixture.Expected.SequenceEqual(successOnFail, global::System.StringComparer.Ordinal)) Reject(new(0, successOnFail));
        }
    }
}
