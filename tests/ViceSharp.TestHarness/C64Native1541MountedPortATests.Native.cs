using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MountedPortATests
{
    /// <summary>
    /// Use case: Native port a resumes the shift latch and media transition order.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-a, TEST-SNP-002.
    /// Exercise both real mapped addresses and transition deadlines with the hash-verified stock track.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_port_a_resumes_the_shift_latch_and_media_transition_order()
    {
        const long sourceClock = 2_000_000;
        var stock = await C64Native1541MountedPortBTests.CaptureMountedStateAsync(TestContext.Current.CancellationToken);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(stock.Continuation!.DriveCpus).Mechanism);
        Assert.Equal(7142, raw.GcrTracks[34].Length);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), static candidate => candidate.BaseAddress == 0x1c00);
        clock.AdoptElapsedCycles(sourceClock);
        via.Write(0x1c03, 0xf0);
        via.Write(0x1c01, 0xb0);
        var circuit = new C64Native1541ReferenceCircuit(13, 0, 200, 0x1234abcd, 0, 15, 1, 0, 60, 0, 0, 0);

        foreach (var test in Cases)
        {
            var phase = new C64Native1541RotationContinuation((ulong)sourceClock, 3142864, 0, 0, 7, 421, 0,
                true, test.Attach, 0, test.Replace, 30000, 0, 0, circuit);
            mechanism.RestoreNativeMechanism(raw with
            {
                HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
                GcrRead = 0xa5, ReadMode = true, ByteReadyMask = 6, ByteReadyLevel = true, ByteReadyEdge = true,
                Rotation = phase
            }, 6);
            byte value = bus.Read(test.Address);
            var observed = mechanism.CaptureCheckpoint();
            var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(observed.NativeRotation);
            var updated = live.Phase;
            AssertSample(test, new Sample(value, bus.LastBusValue, Assert.IsType<byte>(observed.NativeGcrReadLatch),
                live.HeadOffset, updated.Accumulator, updated.Circuit.FilterCounter, updated.Circuit.FilterState,
                observed.ByteReadyLevel, observed.ByteReadyEdge, updated.Circuit.Lead, updated.AttachClock,
                updated.AttachDetachClock, updated.ReadShift, updated.Circuit.SoDelay));
            Assert.Equal(sourceClock, clock.TotalCycles);
        }
    }
}
