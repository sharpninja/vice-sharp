using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-OBSERVER-001 S4b: the VICE_OBS emitter (tools/immutable-vice/obs-emitter.c), the pure part of the
/// composition. Per CPU cycle it writes two step 1 lines (OBSERVATION-LINE-SLICE.md), PHI1 then PHI2, with the
/// half-cycle index 2n and 2n+1 for cycle index n since the emitter started, from one input record the machine
/// glue fills from VICE globals. Rules fixed here: PHI1 is idle with address 0 (the CPU is off the bus; contract
/// amendment A1) and the PHI1 data VICE exposes; AEC in PHI1 is low where the VIC owns PHI1 (x64sc) and high on
/// the VIC-20 (D15). 2026-11-24, Phase E A2: x64sc PHI2 AEC stays high during the
/// three VIC-II warning clocks and follows the actual pinned prefetch counter after resume;
/// a cycle without a CPU access is idle with
/// an empty data column, which the decoder fails closed as Missing:Data, never a guessed byte.
/// FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ObsEmitterContractTests
{

    [Fact]
    public void Every_expected_line_has_twelve_columns_and_the_step_1_prefix()
    {
        foreach (var name in FixtureNames)
            foreach (var line in GetFixture(name).Expected)
            {
                Assert.StartsWith("VICE_OBS,1,", line, StringComparison.Ordinal);
                Assert.Equal(12, line.Split(',').Length);
                Assert.DoesNotContain('\n', line);
            }
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("single-read")]
    [InlineData("write-then-dummy")]
    [InlineData("ba-low-four")]
    [InlineData("resumed-prefetch")]
    [InlineData("stolen-idle")]
    [InlineData("mask-and-bounds")]
    [InlineData("xvic-rules")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IObsEmitterProbe>();
        correct.Run(Arg.Any<Rules>(), Arg.Any<CycleInput[]>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<IObsEmitterProbe>();
            wrong.Run(Arg.Any<Rules>(), Arg.Any<CycleInput[]>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        Reject(new(0, [.. fixture.Expected, "VICE_OBS,1,99,PHI1,0,1,idle,0,0,0,0,0"]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var columns = fixture.Expected[i].Split(',');
            for (var c = 2; c < columns.Length; c++)
            {
                var corrupted = columns.ToArray();
                corrupted[c] = string.Equals(corrupted[c], "", global::System.StringComparison.Ordinal) ? "7" : (string.Equals(corrupted[c], "PHI1", global::System.StringComparison.Ordinal) ? "PHI2" : string.Equals(corrupted[c], "PHI2", global::System.StringComparison.Ordinal) ? "PHI1" : corrupted[c] + "1");
                var lines = fixture.Expected.ToArray();
                lines[i] = string.Join(',', corrupted);
                Reject(new(0, lines));
            }
            Reject(new(0, fixture.Expected.Where((_, index) => index != i).ToArray()));
            if (i + 1 < fixture.Expected.Length)
            {
                var reordered = fixture.Expected.ToArray();
                (reordered[i], reordered[i + 1]) = (reordered[i + 1], reordered[i]);
                Reject(new(0, reordered));
            }
        }
    }

    [Fact]
    public void Lenient_variants_of_the_rules_are_rejected()
    {
        void RejectVariant(string name, Func<string[], string[]> variant)
        {
            var lenient = Substitute.For<IObsEmitterProbe>();
            lenient.Run(Arg.Any<Rules>(), Arg.Any<CycleInput[]>()).Returns(new TraceResult(0, variant(GetFixture(name).Expected.ToArray())));
            Assert.ThrowsAny<XunitException>(() => AssertProbe(lenient, name));
        }
        // A guessed data byte on a stolen idle half-cycle is wrong: the column must stay empty.
        RejectVariant("stolen-idle", e => e.Select(l => l.Replace(",idle,0,,0,1,", ",idle,0,0,0,1,")).ToArray());
        // AEC must stay high on the third BA-low clock and go low at zero.
        RejectVariant("ba-low-four", e => e.Select((l, i) => i == 5 ? l.Replace("PHI2,1,0", "PHI2,0,0") : l).ToArray());
        RejectVariant("ba-low-four", e => e.Select((l, i) => i == 7 ? l.Replace("PHI2,0,0", "PHI2,1,0") : l).ToArray());
        RejectVariant("resumed-prefetch", e => e.Select((l, i) => i == 3 ? l.Replace("PHI2,0,0", "PHI2,1,0") : l).ToArray());
        // The VIC-20 rules must not borrow the C64 AEC behavior.
        RejectVariant("xvic-rules", e => e.Select(l => l.Replace("PHI1,1,0", "PHI1,0,0")).ToArray());
        // Half-cycle indices must be consecutive from zero.
        RejectVariant("write-then-dummy", e => e.Select(l => l.Replace("VICE_OBS,1,4,", "VICE_OBS,1,5,")).ToArray());
    }
}
