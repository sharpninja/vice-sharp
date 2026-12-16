using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export and TEST-SNP-002.
/// Verify the paused 1541 mechanism independently of the runtime implementation.
/// </summary>
public sealed partial class C64NativeDriveMechanismSnapshotTests
{
    private sealed record MechanismSample(
        int Unit, ulong DriveClock, int HalfTrack, uint Side, bool LedOn, byte ByteReadyMask,
        bool ByteReadyLevel, bool ByteReadyEdge, uint HeadOffset, bool HasGcrImage,
        bool HasP64Image, bool ReadMode, byte GcrRead, ulong SavedRotationClock,
        ulong SavedRotationAccumulator, bool HasImage, uint TrackLength);

    private sealed record PausedLoad(ulong HostClock, MechanismSample? Mechanism);

    // Pinned x64sc at sound_snapshot_finish, with unit 8 enabled and no media.
    private static readonly MechanismSample StockMechanism = new(
        8, 5468, 36, 0, true, 0x04, true, false, 0, false, false, false, 0x11, 3407, 460492, false, 0);

    private static readonly PausedLoad StockActive = new(5391, StockMechanism);
    private static readonly PausedLoad StockDisabled = new(1003, null);

    /// <summary>Check both paused reads in each lease and the intervening disabled unit.</summary>
    private static void AssertStockLoads(PausedLoad[] actual) =>
        Assert.Equal(
            new[] { StockActive, StockActive, StockDisabled, StockDisabled, StockActive, StockActive },
            actual);

    /// <summary>
    /// Use case: Native lease exports the paused drive mechanism without advancing.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export and TEST-SNP-002.
    /// Check the paired drive and host observations through repeated native exports and lease reuse.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_lease_exports_the_paused_drive_mechanism_without_advancing() =>
        AssertStockLoads(await ReadStockNativeLoadsAsync());

    /// <summary>
    /// Use case: Mechanism export mock rejects altered fields and stale state.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
    /// Reject every altered field, host or drive stepping, missing active state, and stale disabled state.
    /// </summary>
    [Fact]
    public void Mechanism_export_mock_rejects_altered_fields_and_stale_state()
    {
        PausedLoad[] actual =
        [
            StockActive with { Mechanism = StockMechanism with { } },
            StockActive with { Mechanism = StockMechanism with { } },
            StockDisabled with { },
            StockDisabled with { },
            StockActive with { Mechanism = StockMechanism with { } },
            StockActive with { Mechanism = StockMechanism with { } }
        ];
        AssertStockLoads(actual);

        Reject(1, StockActive with { HostClock = 5392 });
        Reject(0, StockActive with { Mechanism = null });
        Reject(2, StockDisabled with { Mechanism = StockMechanism });
        Reject(5, StockActive with { Mechanism = null });
        foreach (var wrong in new[]
        {
            StockMechanism with { Unit = 9 },
            StockMechanism with { DriveClock = 5469 },
            StockMechanism with { HalfTrack = 35 },
            StockMechanism with { Side = 1 },
            StockMechanism with { LedOn = false },
            StockMechanism with { ByteReadyMask = 0 },
            StockMechanism with { ByteReadyMask = 0x06 },
            StockMechanism with { ByteReadyLevel = false },
            StockMechanism with { ByteReadyEdge = true },
            StockMechanism with { HeadOffset = 1 },
            StockMechanism with { HasGcrImage = true },
            StockMechanism with { HasP64Image = true },
            StockMechanism with { ReadMode = true },
            StockMechanism with { GcrRead = 0 },
            StockMechanism with { SavedRotationClock = 5468 },
            StockMechanism with { SavedRotationAccumulator = 0 },
            StockMechanism with { HasImage = true },
            StockMechanism with { TrackLength = 1 }
        })
            Reject(1, StockActive with { Mechanism = wrong });

        void Reject(int index, PausedLoad wrong)
        {
            var corrupted = (PausedLoad[])actual.Clone();
            corrupted[index] = wrong;
            Assert.Throws<EqualException>(() => AssertStockLoads(corrupted));
        }
    }
}
