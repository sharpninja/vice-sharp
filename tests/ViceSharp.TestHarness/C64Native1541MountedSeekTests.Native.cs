using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MountedSeekTests
{
    /// <summary>
    /// Use case: Native via2 seek preserves the bit position and motor order.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-seek, TEST-SNP-002.
    /// Drive the real VIA2 port against the mounted stock track lengths and the pinned coil cases.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_via2_seek_preserves_the_bit_position_and_motor_order()
    {
        const long clockValue = 2_000_000;
        const int firstHalfTrack = 2;
        var stock = await C64Native1541MountedPortBTests.CaptureMountedStateAsync(TestContext.Current.CancellationToken);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(stock.Continuation!.DriveCpus).Mechanism);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var unit = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var clock = Assert.IsType<SystemClock>(unit.Clock);
        var bus = Assert.IsType<BasicBus>(unit.Bus);
        var cpu = Assert.IsType<Mos6502>(unit.PrimaryCpu);
        var mechanism = Assert.Single(unit.Devices.GetAll<C1541DriveMechanismDevice>());
        var via = Assert.Single(unit.Devices.GetAll<Via6522>(), static candidate => candidate.BaseAddress == 0x1c00);
        clock.AdoptElapsedCycles(clockValue);
        via.Write(0x1c02, 0xff);

        foreach (var test in Cases)
        {
            via.Write(0x1c00, test.PreviousPins);
            cpu.P = 0x20;
            int slot = test.Start.HalfTrack - firstHalfTrack;
            var tracks = test.Start.Bytes == 0 ? raw.GcrTracks.SetItem(slot, []) : raw.GcrTracks;
            Assert.Equal(test.Start.Bytes, tracks[slot].Length);
            uint cadence = Math.Max(1u, (uint)test.Start.Bytes * 8);
            var reference = new C64Native1541ReferenceCircuit(15, 5, 200, 0x1234abcd, 0, 4, 0, 0, 60, 0, 0, 0);
            var phase = new C64Native1541RotationContinuation(clockValue - 1, 3200000 - cadence, 0, 0, 0, 0, 0,
                true, 0, 0, 0, 30000, 0, 0, reference);
            mechanism.RestoreNativeMechanism(raw with
            {
                HalfTrack = test.Start.HalfTrack, HasImage = false, Side = 0, HeadOffset = test.Start.Bit,
                TrackLength = (uint)test.Start.Bytes, ReadMode = true, ByteReadyMask = (byte)((test.PreviousPins & 4) | 2),
                ByteReadyLevel = true, ByteReadyEdge = test.PendingEdge, Rotation = phase, GcrTracks = tracks
            }, test.PreviousPins);
            bus.Write(0x1c00, test.Value);
            var after = mechanism.CaptureCheckpoint();
            var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(after.NativeRotation);
            var rotated = live.Phase;
            AssertSample(test, new Sample(bus.LastBusValue, after.LastPortBOutput,
                new HeadPosition(live.HalfTrack, live.GcrTracks[live.HalfTrack - firstHalfTrack].Length, live.HeadOffset),
                new Lines(live.ReadyMask, mechanism.LedOn, after.ByteReadyLevel, after.ByteReadyEdge, (cpu.P & 0x40) != 0),
                new Circuit(rotated.Clock, rotated.Accumulator, rotated.Circuit.Index, rotated.Circuit.Lead,
                    rotated.SpeedZone, rotated.Circuit.Ue7Reload, rotated.Circuit.FilterCounter, rotated.Circuit.FilterState),
                live.GcrTracks.SequenceEqual(tracks)));
            Assert.Equal(live.HalfTrack, after.Head.HalfTrack);
            Assert.Equal((live.ReadyMask & 4) != 0, after.Head.MotorOn);
            Assert.Equal(clockValue, clock.TotalCycles);
        }
    }
}
