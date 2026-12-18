using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-a, TEST-SNP-002.
/// Match the mounted 1541 data port and the native media transition precedence.
/// </summary>
public sealed partial class C64Native1541MountedPortATests
{
    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-a. Full mapped sample retained by the stock debugger.</summary>
    private sealed record Sample(byte Port, byte Bus, byte Latch, uint HeadBit, uint Accumulator,
        int FilterCounter, int FilterState, bool Level, bool Edge, ulong Lead,
        ulong Attach, ulong Replace, uint ReadShift, int SoDelay);

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-a. Address, installed timestamps and expected output.</summary>
    private sealed record Case(ushort Address, ulong Attach, ulong Replace, Sample Expected);

    private static readonly Sample Rotated = new(0xbb, 0xbb, 0x4b, 2, 0, 39, 1, false, true, 14, 0, 0, 843, 16);
    private static readonly Sample Saved = new(0xb5, 0xb5, 0xa5, 1, 3142864, 60, 0, false, true, 13, 0, 0, 421, 0);
    private static readonly Sample Blank = Saved with { Port = 0xb0, Bus = 0xb0, Latch = 0 };
    private static readonly Case[] Cases =
    [
        new(0x1c01, 0, 0, Rotated),
        new(0x1c0f, 0, 0, Rotated),
        new(0x1c01, 1999999, 0, Blank with { Attach = 1999999 }),
        new(0x1c01, 200000, 0, Saved),
        new(0x1c01, 0, 800001, Blank with { Replace = 800001 }),
        new(0x1c01, 0, 800000, Saved),
        new(0x1c01, 200000, 800001, Saved with { Replace = 800001 })
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock port a rejects stale latch early rotation and incorrect transition or ready state.2026-11-27, ac-c64-native-c1541-gcr-port-a. Accept all stock rows and reject errors in results, clocking and precedence.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_port_a_rejects_stale_latch_early_rotation_and_incorrect_transition_or_ready_state()
    {
        foreach (var test in Cases)
            AssertSample(test, test.Expected);

        var stable = Cases[0];
        foreach (var wrong in new[]
        {
            Rotated with { Port = 0x4b },
            Rotated with { Bus = 0xa5 },
            Rotated with { Latch = 0xa5 },
            Rotated with { HeadBit = 1 },
            Rotated with { Accumulator = 3142864 },
            Rotated with { FilterCounter = 60 },
            Rotated with { FilterState = 0 },
            Rotated with { Level = true },
            Rotated with { Edge = false },
            Rotated with { Lead = 13 },
            Rotated with { ReadShift = 421 },
            Rotated with { SoDelay = 0 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(stable, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[2], Blank));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[3], Rotated));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[4], Blank));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[5], Rotated));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[6], Blank with { Replace = 800001 }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-a. Share exact stock comparisons with the real mapped access.</summary>
    private static void AssertSample(Case test, Sample sample) => Assert.Equal(test.Expected, sample);
}
