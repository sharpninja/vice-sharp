using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MountedWriteTests
{
    /// <summary>
    /// Use case: Native mapped writes rotate before replacing the latch.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-write, TEST-SNP-002.
    /// Exercise the stock 1541 track through the real mapped VIA, preserving the source and rollback state.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_mapped_writes_rotate_before_replacing_the_latch()
    {
        const long sourceClock = 2_000_000;
        const int trackSlot = 36 - 2;
        var stock = await C64Native1541MountedPortBTests.CaptureMountedStateAsync(TestContext.Current.CancellationToken);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(stock.Continuation!.DriveCpus).Mechanism);
        Assert.True(raw.ReadOnly);
        var sourceTrack = raw.GcrTracks[trackSlot];
        Assert.Equal(7142, sourceTrack.Length);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), static candidate => candidate.BaseAddress == 0x1c00);
        clock.AdoptElapsedCycles(sourceClock);

        foreach (var test in Cases)
        {
            via.Write(0x1c03, 0xf0);
            via.Write(0x1c01, 0xa5);
            var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 15, 1, test.SoDelay, 60, 0, 0, 0);
            var phase = new C64Native1541RotationContinuation(sourceClock - 1, test.EmptyTrack ? 3199999u : 3142864u,
                0, 0, test.BitCount, 421, test.PreviousShift, true, 0, 0, 0, 30000, 0, 0xa6, circuit);
            var tracks = test.EmptyTrack ? raw.GcrTracks.SetItem(trackSlot, []) : raw.GcrTracks;
            mechanism.RestoreNativeMechanism(raw with
            {
                HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = test.Head, TrackLength = test.EmptyTrack ? 0u : 7142u,
                GcrRead = 0xa5, ReadMode = test.ReadMode, ByteReadyMask = test.ReadyMask, ByteReadyLevel = true,
                ByteReadyEdge = false, Rotation = phase, GcrTracks = tracks
            }, test.ReadyMask);
            var before = mechanism.CaptureCheckpoint();
            int byteOffset = (int)(test.Head >> 3);
            byte start = sourceTrack[byteOffset];
            bus.Write(test.Address, test.Value);
            var observed = mechanism.CaptureCheckpoint();
            var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(observed.NativeRotation);
            var updated = live.Phase;
            var active = live.GcrTracks[trackSlot];
            byte after = active.IsEmpty ? sourceTrack[byteOffset] : active[byteOffset];
            AssertSample(test, new Sample(bus.LastBusValue, updated.WriteLatch, Assert.IsType<byte>(observed.NativeGcrReadLatch),
                observed.ByteReadyLevel, observed.ByteReadyEdge, new Surface(start, after, live.GcrDirtyTrack, live.HeadOffset, active.IsEmpty),
                new Rotation(updated.Clock, updated.Accumulator, updated.ReadShift, updated.WriteShift, updated.BitCount,
                    updated.Circuit.Ue7, updated.Circuit.Uf4, updated.Circuit.Index, updated.Circuit.Lead, updated.Circuit.SoDelay)));
            Assert.Equal(start, sourceTrack[byteOffset]);
            Assert.Equal(sourceClock, clock.TotalCycles);

            mechanism.RestoreCheckpoint(before);
            var rollback = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(mechanism.CaptureCheckpoint().NativeRotation);
            Assert.Equal(before.NativeRotation, rollback);
            if (!test.EmptyTrack)
                Assert.Equal(start, rollback.GcrTracks[trackSlot][byteOffset]);
        }
    }
}
