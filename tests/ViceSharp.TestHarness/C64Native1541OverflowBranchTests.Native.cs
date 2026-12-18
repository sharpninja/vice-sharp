using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541OverflowBranchTests
{
    /// <summary>
    /// Use case: Native drive overflow branches sample the mechanism after displacement.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-branch-so, TEST-SNP-002.
    /// Execute each controlled branch through the production drive CPU, bus, clock and mounted stock track.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_overflow_branches_sample_the_mechanism_after_displacement()
    {
        const long clockValue = 2_000_000;
        const ushort instructionAddress = 0x0200;
        var stock = await C64Native1541MountedPortBTests.CaptureMountedStateAsync(TestContext.Current.CancellationToken);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(stock.Continuation!.DriveCpus).Mechanism);
        Assert.Equal(7142, raw.GcrTracks[34].Length);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var unit = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var cpu = Assert.IsType<Mos6502>(unit.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(unit.Clock);
        var mechanism = Assert.Single(unit.Devices.GetAll<C1541DriveMechanismDevice>());

        foreach (var test in Cases)
        {
            unit.Bus.Write(instructionAddress, test.Opcode);
            unit.Bus.Write(instructionAddress + 1, 4);
            unit.Bus.Write(instructionAddress + 2, 0xea);
            unit.Bus.Write(instructionAddress + 6, 0xea);
            clock.AdoptElapsedCycles(clockValue);
            cpu.AdoptNativeInstructionBoundary(0, 0, 0, 0xff, test.Flags, instructionAddress, 0);
            var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 0, 0, test.Delay, 60, 0, 0, 0);
            var phase = new C64Native1541RotationContinuation(clockValue, 3142864, 0, 0, 0, 0, 0,
                true, 0, 0, 0, 30000, 0, 0, circuit);
            byte mask = test.Motor ? (byte)6 : (byte)2;
            mechanism.RestoreNativeMechanism(raw with
            {
                HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
                ReadMode = true, ByteReadyMask = mask, ByteReadyLevel = false, ByteReadyEdge = test.Edge, Rotation = phase
            }, mask);

            clock.Step();
            var opcodeRead = mechanism.CaptureCheckpoint();
            Assert.Equal(test.Edge, opcodeRead.ByteReadyEdge);
            Assert.Equal(phase, opcodeRead.NativeRotation?.Phase);
            Assert.Equal(test.Flags, cpu.P);
            for (long step = clockValue + 1; step < test.Expected.DriveClock; step++)
                clock.Step();

            var after = mechanism.CaptureCheckpoint();
            var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(after.NativeRotation);
            var timing = live.Phase.Circuit;
            AssertSample(test, new Sample(cpu.PC, clock.TotalCycles, (cpu.P & 0x40) != 0, after.ByteReadyEdge,
                after.ByteReadyLevel, new Circuit(live.Phase.Clock, live.HeadOffset, timing.Index, timing.Lead,
                    timing.SoDelay, timing.FilterCounter, timing.FilterState)));
            Assert.True(cpu.IsInstructionBoundary);
        }
    }
}
