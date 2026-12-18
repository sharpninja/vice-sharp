using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-status-so, TEST-SNP-002.
/// Verify drive PHP and CLV sampling with a PLP control.
/// </summary>
public sealed partial class C64Native1541OverflowStatusTests
{
    private sealed record Rotation(ulong Clock, uint Head, uint Index, ulong Lead, int Delay, int FilterCounter, int Filter);
    private sealed record Sample(ushort Pc, long Clock, byte StackPointer, byte Stack, bool Overflow, bool Edge, bool Level, Rotation Phase);
    private sealed record Case(byte Opcode, byte Flags, int Delay, bool Motor, bool Edge, Sample Expected);

    private static readonly Rotation Due = new(2000002, 2, 17, 0, 0, 55, 1);
    private static readonly Rotation Later = Due with { Delay = 1 };
    private static readonly Rotation MotorOff = new(2000000, 1, 0, 15, 18, 60, 0);
    private static readonly Case[] Cases =
    [
        new(0x08, 0x24, 17, true, false, new(0x0201, 2000003, 254, 0x74, true, false, true, Due)),
        new(0x08, 0x24, 18, true, false, new(0x0201, 2000003, 254, 0x34, false, false, false, Later)),
        new(0x08, 0x24, 18, false, true, new(0x0201, 2000003, 254, 0x74, true, false, false, MotorOff)),
        new(0xb8, 0x64, 17, true, false, new(0x0201, 2000002, 255, 0x24, false, false, true, Due)),
        new(0xb8, 0x64, 18, true, false, new(0x0201, 2000002, 255, 0x24, false, false, false, Later)),
        new(0xb8, 0x64, 18, false, true, new(0x0201, 2000002, 255, 0x24, false, false, false, MotorOff)),
        new(0xb8, 0x24, 18, true, true, new(0x0201, 2000002, 255, 0x24, false, false, false, Later)),
        new(0x28, 0x64, 18, false, true, new(0x0201, 2000004, 255, 0x24, false, true, false, MotorOff))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive status rejects wrong stack or overflow phase.2026-11-27, ac-c64-native-c1541-status-so. Detect stale stacked V, incorrect edge ownership and clock shifts.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_status_rejects_wrong_stack_or_overflow_phase()
    {
        foreach (var test in Cases)
            AssertSample(test, test.Expected);

        var php = Cases[0];
        var a = php.Expected;
        foreach (var wrong in new[]
        {
            a with { Pc = 0x0202 },
            a with { Clock = 2000002 },
            a with { StackPointer = 255 },
            a with { Stack = 0x34 },
            a with { Overflow = false },
            a with { Edge = true },
            a with { Level = false },
            a with { Phase = Due with { Clock = 2000001 } },
            a with { Phase = Due with { Head = 1 } },
            a with { Phase = Due with { Index = 16 } },
            a with { Phase = Due with { Lead = 15 } },
            a with { Phase = Due with { Delay = 1 } },
            a with { Phase = Due with { FilterCounter = 60 } },
            a with { Phase = Due with { Filter = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(php, wrong));

        var clv = Cases[6];
        Assert.ThrowsAny<XunitException>(() => AssertSample(clv, clv.Expected with { Edge = true }));
        var plp = Cases[7];
        Assert.ThrowsAny<XunitException>(() => AssertSample(plp, plp.Expected with { Edge = false }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-status-so. Compare the independently measured stack and circuit values.</summary>
    private static void AssertSample(Case test, Sample actual) => Assert.Equal(test.Expected, actual);
}
