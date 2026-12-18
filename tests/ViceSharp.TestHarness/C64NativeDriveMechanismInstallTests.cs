using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install and TEST-SNP-002.
/// Match the empty 1541 mechanism and the first mapped VIA2 read after a fresh restore.
/// </summary>
public sealed partial class C64NativeDriveMechanismInstallTests
{
    private sealed record Boundary(
        long HostClock, long DriveClock, long HostExecuted, long DriveExecuted, int HalfTrack,
        bool LedOn, bool MotorOn, bool ByteReadyLevel, bool ByteReadyEdge, byte PortBOutput, byte BusLatch);

    private sealed record PortRead(ushort Address, Boundary Before, byte Value, Boundary After);

    // Stock x64sc pinned to cc67418c, at the first mapped read after each undump.
    private static readonly Boundary StockInstalled = new(5391, 5468, 0, 0, 36, true, true, true, false, 0xff, 0x03);
    private static readonly PortRead StockPortA =
        new(0x1c01, StockInstalled, 0x11, StockInstalled with { ByteReadyLevel = false, BusLatch = 0x11 });
    private static readonly PortRead StockPortB =
        new(0x1c00, StockInstalled, 0xff, StockInstalled with { ByteReadyLevel = false, BusLatch = 0xff });

    /// <summary>Compare the restored state, address, byte and the state after the mapped access.</summary>
    private static void AssertPortReads(PortRead[] actual) => Assert.Equal(new[] { StockPortA, StockPortB }, actual);

    /// <summary>
    /// Use case: Native install preserves empty mechanism and first port reads.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install and TEST-SNP-002.
    /// Exercise each mapped VIA2 read as the first operation on the freshly restored drive.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_install_preserves_empty_mechanism_and_first_port_reads() =>
        AssertPortReads(await ReadRestoredPortsAsync());

    /// <summary>
    /// Use case: Mechanism install mock rejects reset state and wrong port reads.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install.
    /// Reject reset mechanism values, omitted restores, and any read that changes the wrong state.
    /// </summary>
    [Fact]
    public void Mechanism_install_mock_rejects_reset_state_and_wrong_port_reads()
    {
        PortRead[] actual =
        [
            StockPortA with { Before = StockInstalled with { }, After = StockPortA.After with { } },
            StockPortB with { Before = StockInstalled with { }, After = StockPortB.After with { } }
        ];
        AssertPortReads(actual);
        Assert.Throws<EqualException>(() => AssertPortReads([actual[0]]));
        Assert.Throws<EqualException>(() => AssertPortReads([actual[1], actual[0]]));
        Reject(0, StockPortA with { Value = 0xff });
        Reject(1, StockPortB with { Value = 0xef });
        Reject(1, StockPortB with { Before = StockPortA.After });

        foreach (var wrong in new[]
        {
            StockInstalled with { HostClock = 5392 },
            StockInstalled with { DriveClock = 5469 },
            StockInstalled with { HostExecuted = 1 },
            StockInstalled with { DriveExecuted = 1 },
            StockInstalled with { HalfTrack = 35 },
            StockInstalled with { LedOn = false },
            StockInstalled with { MotorOn = false },
            StockInstalled with { ByteReadyLevel = false },
            StockInstalled with { ByteReadyEdge = true },
            StockInstalled with { PortBOutput = 0xfb },
            StockInstalled with { BusLatch = 0xff }
        })
            Reject(0, StockPortA with { Before = wrong });

        foreach (var wrong in new[]
        {
            StockPortA.After with { HostClock = 5392 },
            StockPortA.After with { DriveClock = 5469 },
            StockPortA.After with { HostExecuted = 1 },
            StockPortA.After with { DriveExecuted = 1 },
            StockPortA.After with { ByteReadyLevel = true },
            StockPortA.After with { ByteReadyEdge = true },
            StockPortA.After with { BusLatch = 0x03 }
        })
            Reject(0, StockPortA with { After = wrong });

        void Reject(int index, PortRead wrong)
        {
            var changed = (PortRead[])actual.Clone();
            changed[index] = wrong;
            Assert.Throws<EqualException>(() => AssertPortReads(changed));
        }
    }
}
