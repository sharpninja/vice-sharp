using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-NATIVERESTORE-001 D1, decision R11 B (native register observer at the resume boundary) and N02, N04.
/// tools/immutable-vice/snapshot-observer.c wraps maincpu_snapshot_read_module (mainc64cpu.c 934, mainviccpu.c 756;
/// called cross-object from c64-snapshot.c 121 and vic20-snapshot.c 129) and machine_read_snapshot (machine.h 148;
/// called cross-object from autostart.c 887). After the real CPU-module read succeeds it emits one record with the
/// clock and the loaded register file, with the status byte recomposed exactly as mos6510.h 116 to 136 does
/// (MOS6510_REGS_GET_STATUS: p | (n &amp; 0x80) | P_UNUSED | (zero ? P_ZERO : 0), zero being !z); on failure it emits
/// resume-fail with the code and no register record. After the real whole-snapshot read it emits load with the
/// result, and on success the effective drive resources (N05), so a failure after a successful MAINCPU read is
/// observable as resume followed by load,-1. The real functions are called exactly once and their results returned
/// unchanged. TR-VSFLOCKSTEP-RESUME-001 AC1; FR-VICE-001 AC2/AC4.
/// </summary>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class SnapshotObserverContractTests
{

    [Theory]
    [InlineData(0x20, 0x80, 1, 0xA0)]
    [InlineData(0x00, 0x00, 0, 0x22)]
    [InlineData(0x7D, 0xFF, 0, 0xFF)]
    [InlineData(0x01, 0x7F, 1, 0x21)]
    public void Status_recomposition_matches_the_pinned_macro(byte p, byte n, byte z, byte expected)
    {
        Assert.Equal(expected, Status(p, n, z));
    }

    [Theory]
    [InlineData("approved")]
    [InlineData("zero-flag-set")]
    [InlineData("all-flags")]
    [InlineData("wide")]
    [InlineData("cpu-read-fails")]
    [InlineData("later-module-fails")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<ISnapshotObserverProbe>();
        correct.Run(Arg.Any<Scenario>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<ISnapshotObserverProbe>();
            wrong.Run(Arg.Any<Scenario>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(72, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        Reject(new(0, fixture.Expected[..^1]));
        Reject(new(0, [.. fixture.Expected, "VICE_SNAP,load,0"]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var altered = fixture.Expected.ToArray();
            altered[i] = altered[i] + "0";
            Reject(new(0, altered));
            var reordered = fixture.Expected.ToArray();
            if (i > 0) { (reordered[i], reordered[i - 1]) = (reordered[i - 1], reordered[i]); Reject(new(0, reordered)); }
        }
    }

    [Fact]
    public void A_failed_cpu_read_never_carries_a_register_record_and_a_failed_load_never_carries_drives()
    {
        foreach (var name in FixtureNames)
        {
            var f = GetFixture(name);
            if (f.Scenario.ReadResult != 0) Assert.DoesNotContain(f.Expected, l => l.StartsWith("VICE_SNAP,resume,", StringComparison.Ordinal));
            if (f.Scenario.LoadResult != 0) Assert.DoesNotContain(f.Expected, l => l.StartsWith("VICE_SNAP,drives,", StringComparison.Ordinal));
            Assert.Equal("ret," + f.Scenario.ReadResult.ToString(CultureInfo.InvariantCulture) + "," + f.Scenario.LoadResult.ToString(CultureInfo.InvariantCulture), f.Expected[^1]);
        }
    }
}
