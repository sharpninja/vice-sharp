using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-seek, TEST-SNP-002.
/// Verify the mounted 1541 coil, motor, speed-zone and head-order observations.
/// </summary>
public sealed partial class C64Native1541MountedSeekTests
{
    private sealed record HeadPosition(int HalfTrack, int Bytes, uint Bit);
    private sealed record Lines(byte ReadyMask, bool Led, bool ReadyLevel, bool ReadyEdge, bool Overflow);
    private sealed record Circuit(ulong Clock, uint Accumulator, uint Index, ulong Lead,
        int SpeedZone, int Reload, int FilterCounter, int FilterState);
    private sealed record Sample(byte Bus, byte PortPins, HeadPosition Head, Lines Pins, Circuit Phase, bool TracksPreserved);
    private sealed record Case(byte PreviousPins, byte Value, HeadPosition Start, bool PendingEdge, Sample Expected);

    private static readonly Circuit Rotated = new(2000000, 0, 6, 0, 0, 0, 61, 0);
    private static readonly Circuit MotorStarted = new(2000000, 3142864, 0, 15, 0, 0, 60, 0);
    private static readonly Lines Running = new(6, false, false, false, false);
    private static readonly Case[] Cases =
    [
        // Existing rotation happens before the new track length and zone are selected.
        new(7, 108, new(49, 7142, 35001), false,
            new(108, 108, new(50, 6666, 32669), Running with { Led = true },
                Rotated with { SpeedZone = 3, Reload = 3 }, true)),
        // Motor start adds a second move for adjacent coils.
        new(3, 4, new(49, 7142, 35001), false,
            new(4, 4, new(51, 6666, 32668), Running, MotorStarted, true)),
        // Motor start also accepts opposite coils in the extra-step branch.
        new(3, 5, new(49, 7142, 35001), false,
            new(5, 5, new(51, 6666, 32668), Running, MotorStarted, true)),
        // Opposite coils do not move the head while the motor remains on.
        new(7, 5, new(49, 7142, 35001), false,
            new(5, 5, new(49, 7142, 35002), Running, Rotated, true)),
        new(7, 3, new(49, 7142, 35001), true,
            new(3, 3, new(49, 7142, 35002), Running with { ReadyMask = 2, Overflow = true }, Rotated, true)),
        new(6, 7, new(84, 6250, 25000), false,
            new(7, 7, new(84, 6250, 25001), Running, Rotated, true)),
        new(4, 7, new(2, 7692, 4360), false,
            new(7, 7, new(2, 7692, 4361), Running, Rotated, true)),
        new(7, 4, new(49, 0, 0), false,
            new(4, 4, new(50, 6666, 0), Running, Rotated, true))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock mounted seek rejects wrong geometry coils and phase order.2026-11-27, ac-c64-native-c1541-gcr-seek. Accept all stock rows and reject loss of state or wrong operation order.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_mounted_seek_rejects_wrong_geometry_coils_and_phase_order()
    {
        foreach (var test in Cases)
            AssertSample(test, test.Expected);

        var seek = Cases[0];
        var expected = seek.Expected;
        foreach (var wrong in new[]
        {
            expected with { Bus = 7 },
            expected with { PortPins = 7 },
            expected with { Head = expected.Head with { HalfTrack = 49 } },
            expected with { Head = expected.Head with { Bytes = 7142 } },
            expected with { Head = expected.Head with { Bit = 32668 } },
            expected with { Pins = expected.Pins with { Led = false } },
            expected with { Pins = expected.Pins with { ReadyMask = 2 } },
            expected with { Pins = expected.Pins with { ReadyLevel = true } },
            expected with { Pins = expected.Pins with { ReadyEdge = true } },
            expected with { Pins = expected.Pins with { Overflow = true } },
            expected with { Phase = expected.Phase with { Clock = 1999999 } },
            expected with { Phase = expected.Phase with { SpeedZone = 0 } },
            expected with { Phase = expected.Phase with { Reload = 0 } },
            expected with { Phase = expected.Phase with { Accumulator = 3142864 } },
            expected with { Phase = expected.Phase with { Lead = 15 } },
            expected with { Phase = expected.Phase with { Index = 5 } },
            expected with { Phase = expected.Phase with { FilterCounter = 60 } },
            expected with { Phase = expected.Phase with { FilterState = 1 } },
            expected with { TracksPreserved = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(seek, wrong));

        var started = Cases[1];
        Assert.ThrowsAny<XunitException>(() => AssertSample(started, started.Expected with { Head = seek.Expected.Head }));
        var stopped = Cases[4];
        Assert.ThrowsAny<XunitException>(() =>
            AssertSample(stopped, stopped.Expected with { Pins = stopped.Expected.Pins with { Overflow = false, ReadyEdge = true } }));
        var empty = Cases[7];
        Assert.ThrowsAny<XunitException>(() =>
            AssertSample(empty, empty.Expected with { Head = empty.Expected.Head with { Bit = 1 } }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-seek. Share the same stock assertions with the real mapped write.</summary>
    private static void AssertSample(Case test, Sample actual) => Assert.Equal(test.Expected, actual);
}
