using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export and TEST-SNP-002.
/// Protect live 1541 rotation state against replacement by the values saved in the VSF.
/// </summary>
public sealed partial class C64NativeDriveRotationSnapshotTests
{
    private sealed record RotationSample(ulong Clock, uint Accumulator, int Frequency, int SpeedZone,
        int BitCount, uint ReadShift, byte WriteShift, bool Complex, ulong AttachClock, ulong DetachClock,
        ulong AttachDetachClock);
    private sealed record DriveSample(int Unit, ulong Clock, ulong SavedClock, ulong SavedAccumulator, RotationSample Rotation);
    private sealed record LoadSample(ulong HostClock, DriveSample? Drive);

    // Pinned sound_snapshot_finish in separate stock processes for the two checkpoints.
    private static readonly RotationSample EarlyRotation = new(3407, 460492, 0, 3, 6, 0, 0, false, 0, 0, 0);
    private static readonly RotationSample FreshPendingRotation = new(5468, 613704, 0, 3, 0, 0, 0, false, 0, 0, 0);
    private static readonly RotationSample PendingRotation =
        FreshPendingRotation with { Complex = true, ReadShift = 0x222, WriteShift = 0x55 };
    private static readonly DriveSample PendingDrive = new(8, 5468, 3407, 460492, PendingRotation);
    private static readonly DriveSample EarlyDrive = new(8, 3407, 3212, 460552, EarlyRotation);
    private static readonly LoadSample Early = new(3360, EarlyDrive);
    private static readonly LoadSample Disabled = new(1003, null);
    private static readonly LoadSample Pending = new(5391, PendingDrive);
    private static readonly LoadSample FreshPending = new(5391, PendingDrive with { Rotation = FreshPendingRotation });

    /// <summary>Check two invariant reads per lease and both independently captured active fixtures.</summary>
    private static void AssertStockRotation(LoadSample[] actual) =>
        Assert.Equal(new[] { Early, Early, Disabled, Disabled, Pending, Pending }, actual);

    /// <summary>Check the same pending fixture in a separate native process.</summary>
    private static void AssertFreshPendingRotation(LoadSample[] actual) =>
        Assert.Equal(new[] { FreshPending, FreshPending }, actual);

    /// <summary>
    /// Use case: Native lease exports live rotation separately from saved anchors.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export and TEST-SNP-002.
    /// Match both independent stock checkpoints through the real runtime leases.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_lease_exports_live_rotation_separately_from_saved_anchors() =>
        AssertStockRotation(await ReadNativeRotationAsync());

    /// <summary>
    /// Use case: Native first lease exports simple pending rotation.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
    /// Confirm that a fresh VICE process takes the simple rotation branch for the same fixture.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_first_lease_exports_simple_pending_rotation() =>
        AssertFreshPendingRotation(await ReadFixture(PendingFixture, PendingFixtureHash));

    /// <summary>
    /// Use case: Rotation export mock rejects incorrect live fields and saved anchor substitution.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
    /// Reject substitutions of saved and live fields, phase loss, advancement and stale disabled data.
    /// </summary>
    [Fact]
    public void Rotation_export_mock_rejects_incorrect_live_fields_and_saved_anchor_substitution()
    {
        LoadSample[] actual =
        [
            Early with { }, Early with { },
            Disabled with { }, Disabled with { },
            Pending with { Drive = PendingDrive with { Rotation = PendingRotation with { } } },
            Pending with { Drive = PendingDrive with { Rotation = PendingRotation with { } } }
        ];
        AssertStockRotation(actual);
        AssertFreshPendingRotation([FreshPending with { }, FreshPending with { }]);
        Assert.Throws<EqualException>(() => AssertFreshPendingRotation([Pending, Pending]));
        Assert.Throws<EqualException>(() => AssertFreshPendingRotation([FreshPending]));
        Reject(5, FreshPending);
        Reject(0, Early with { Drive = EarlyDrive with { SavedClock = 3407 } });
        Reject(0, Early with { Drive = EarlyDrive with { SavedAccumulator = 460492 } });
        Reject(0, Early with { Drive = Early.Drive! with { Rotation = EarlyRotation with { BitCount = 0 } } });
        Reject(2, Disabled with { Drive = PendingDrive });
        Reject(4, Pending with { Drive = null });
        Reject(5, Pending with { HostClock = 5392 });
        foreach (var wrong in new[]
        {
            PendingDrive with { Unit = 9 },
            PendingDrive with { Clock = 5469 },
            PendingDrive with { SavedClock = 5468 },
            PendingDrive with { SavedAccumulator = 613704 },
            PendingDrive with { Rotation = EarlyRotation }
        })
            Reject(5, Pending with { Drive = wrong });
        foreach (var wrong in new[]
        {
            PendingRotation with { Clock = 3407 },
            PendingRotation with { Accumulator = 460492 },
            PendingRotation with { Frequency = 1 },
            PendingRotation with { SpeedZone = 0 },
            PendingRotation with { BitCount = 6 },
            PendingRotation with { ReadShift = 0 },
            PendingRotation with { WriteShift = 0 },
            PendingRotation with { Complex = false },
            PendingRotation with { AttachClock = 5467 },
            PendingRotation with { DetachClock = 5467 },
            PendingRotation with { AttachDetachClock = 5467 }
        })
            Reject(5, Pending with { Drive = PendingDrive with { Rotation = wrong } });

        void Reject(int index, LoadSample wrong)
        {
            var changed = (LoadSample[])actual.Clone();
            changed[index] = wrong;
            Assert.Throws<EqualException>(() => AssertStockRotation(changed));
        }
    }
}
