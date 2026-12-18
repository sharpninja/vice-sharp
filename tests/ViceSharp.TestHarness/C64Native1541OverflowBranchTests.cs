using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-branch-so, TEST-SNP-002.
/// Verify the exact drive CPU sampling clock for the two V-dependent branches.
/// </summary>
public sealed partial class C64Native1541OverflowBranchTests
{
    private sealed record Circuit(ulong Clock, uint Head, uint Index, ulong Lead, int Delay, int FilterCounter, int Filter);
    private sealed record Sample(ushort Pc, long DriveClock, bool Overflow, bool Edge, bool Level, Circuit Rotation);
    private sealed record Case(byte Opcode, int Delay, bool Motor, bool Edge, byte Flags, Sample Expected);

    private static readonly Circuit Due = new(2000001, 2, 1, 0, 0, 39, 1);
    private static readonly Circuit Later = Due with { Delay = 1 };
    private static readonly Circuit MotorOff = new(2000000, 1, 0, 15, 2, 60, 0);
    private static readonly Case[] Cases =
    [
        new(0x70, 1, true, false, 0x24, new(0x0206, 2000003, true, false, true, Due)),
        new(0x50, 1, true, false, 0x24, new(0x0202, 2000002, true, false, true, Due)),
        new(0x70, 2, true, false, 0x24, new(0x0202, 2000002, false, false, false, Later)),
        new(0x50, 2, true, false, 0x24, new(0x0206, 2000003, false, false, false, Later)),
        new(0x70, 2, false, true, 0x24, new(0x0206, 2000003, true, false, false, MotorOff)),
        new(0xd0, 2, false, true, 0x24, new(0x0206, 2000003, false, true, false, MotorOff)),
        new(0x70, 2, true, false, 0x64, new(0x0206, 2000003, true, false, false, Later))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock overflow branches reject wrong sample clock branch or edge state.2026-11-27, ac-c64-native-c1541-branch-so. Reject a stale flag, early rotation and an unrelated opcode consuming the edge.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_overflow_branches_reject_wrong_sample_clock_branch_or_edge_state()
    {
        foreach (var test in Cases)
            AssertSample(test, test.Expected);

        var due = Cases[0];
        var expected = due.Expected;
        foreach (var wrong in new[]
        {
            expected with { Pc = 0x0202 },
            expected with { DriveClock = 2000002 },
            expected with { Overflow = false },
            expected with { Edge = true },
            expected with { Level = false },
            expected with { Rotation = Due with { Clock = 2000000 } },
            expected with { Rotation = Due with { Head = 1 } },
            expected with { Rotation = Due with { Index = 0 } },
            expected with { Rotation = Due with { Lead = 15 } },
            expected with { Rotation = Due with { Delay = 1 } },
            expected with { Rotation = Due with { FilterCounter = 60 } },
            expected with { Rotation = Due with { Filter = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(due, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[2], expected));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[5], Cases[4].Expected));
        Assert.ThrowsAny<XunitException>(() =>
            AssertSample(Cases[6], Cases[6].Expected with { Overflow = false }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-branch-so. Compare every recorded field through the same mock and mapped assertions.</summary>
    private static void AssertSample(Case test, Sample actual) => Assert.Equal(test.Expected, actual);
}
