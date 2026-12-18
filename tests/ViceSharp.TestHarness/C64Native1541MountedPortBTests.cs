using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-b and TEST-SNP-002.
/// Verify the mounted head and the first stable VIA2 Port B read through the native restore bridge.
/// </summary>
public sealed partial class C64Native1541MountedPortBTests
{
    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. The paused drive state immediately after installation.</summary>
    private sealed record Installed(bool ClocksMatch, int HalfTrack, uint HeadBit, bool? ReadOnly, bool TracksMatch);

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. The mapped access and the physical effects observed by stock VICE.</summary>
    private sealed record Read(byte Port, byte Bus, uint HeadBit, uint Accumulator, int FilterCounter,
        int FilterState, int FilterLastState, bool Level, bool Edge, ulong Lead);

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. Controlled mounted state from the three pinned PRB rows.</summary>
    private sealed record Case(uint HeadBit, bool ReadOnly, uint ReadShift, byte Ddrb, Read After)
    {
        public Installed Before => new(true, 36, HeadBit, ReadOnly, true);
    }

    private static readonly Case[] Cases =
    [
        new(57135, true, 0, 0, new(0xef, 0xef, 0, 0, 61, 0, 0, false, true, 14)),
        new(1, false, 0, 0, new(0xff, 0xff, 2, 0, 39, 1, 0, false, true, 14)),
        new(1, true, 1023, 0x20, new(0x4f, 0x4f, 2, 0, 39, 1, 0, false, true, 14))
    ];

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. Rejection must precede the target reset.</summary>
    private sealed record Rejected(ViceSnapshotErrorCode Code, bool HostUntouched, bool DriveUntouched);

    private static readonly Rejected BeforeReset = new(ViceSnapshotErrorCode.ManagedValidationFailed, true, true);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock mounted port b rejects lost state incorrect bus bits or late rejection.2026-11-27, ac-c64-native-c1541-gcr-port-b. Validate the scripted observations and the rejection boundaries before implementation.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_mounted_port_b_rejects_lost_state_incorrect_bus_bits_or_late_rejection()
    {
        foreach (var read in Cases)
            AssertMountedRead(read, read.Before, read.After);
        AssertRejected(BeforeReset);

        var flux = Cases[1];
        var expected = flux.After;
        foreach (var wrong in new[]
        {
            expected with { Port = 0xef },
            expected with { Bus = 0xef },
            expected with { HeadBit = 1 },
            expected with { Accumulator = 1 },
            expected with { FilterCounter = 61 },
            expected with { FilterState = 0 },
            expected with { FilterLastState = 1 },
            expected with { Level = true },
            expected with { Edge = false },
            expected with { Lead = 13 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertMountedRead(flux, flux.Before, wrong));

        var before = flux.Before;
        foreach (var wrong in new[]
        {
            before with { ClocksMatch = false },
            before with { HalfTrack = 35 },
            before with { HeadBit = 0 },
            before with { ReadOnly = null },
            before with { TracksMatch = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertMountedRead(flux, wrong, expected));

        Assert.ThrowsAny<XunitException>(() => AssertRejected(BeforeReset with { HostUntouched = false }));
        Assert.ThrowsAny<XunitException>(() => AssertRejected(BeforeReset with { DriveUntouched = false }));
        Assert.ThrowsAny<XunitException>(() => AssertRejected(BeforeReset with { Code = ViceSnapshotErrorCode.StateExportFailed }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. Share the exact stock assertions with the product binding.</summary>
    private static void AssertMountedRead(Case read, Installed before, Read after)
    {
        Assert.Equal(read.Before, before);
        Assert.Equal(read.After, after);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. Detect any mutation on malformed continuation state.</summary>
    private static void AssertRejected(Rejected actual) => Assert.Equal(BeforeReset, actual);
}
