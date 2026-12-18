using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541BitOverflowTests
{
    /// <summary>
    /// Use case: Native drive bit matches flags and overflow phase.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-bit-so, TEST-SNP-002.
    /// Compare both BIT forms on the production drive bus with the pinned VICE GCR track.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_bit_matches_flags_and_overflow_phase()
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
            const ushort zeroPageOperand = 0x0010;
            const ushort absoluteOperand = 0x0300;
            ushort operand = test.Opcode == 0x24 ? zeroPageOperand : absoluteOperand;
            unit.Bus.Write(instructionAddress, test.Opcode);
            unit.Bus.Write(instructionAddress + 1, (byte)(operand & 0xff));
            unit.Bus.Write(instructionAddress + 2, (byte)(operand >> 8));
            unit.Bus.Write(operand, (byte)(test.Data ^ 0xc1));
            clock.AdoptElapsedCycles(clockValue);
            cpu.AdoptNativeInstructionBoundary(1, 0, 0, 0xff, test.Flags, instructionAddress, 0);
            var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 0, 0, test.Delay, 60, 0, 0, 0);
            var phase = new C64Native1541RotationContinuation(clockValue, 3142864, 0, 0, 0, 0, 0,
                true, 0, 0, 0, 30000, 0, 0, circuit);
            byte mask = test.Motor ? (byte)6 : (byte)2;
            mechanism.RestoreNativeMechanism(raw with
            {
                HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
                ReadMode = true, ByteReadyMask = mask, ByteReadyLevel = false, ByteReadyEdge = test.Edge, Rotation = phase
            }, mask);

            while (clock.TotalCycles < test.Expected.Clock - 1)
                clock.Step();

            Assert.False(cpu.IsInstructionBoundary);
            Assert.Equal(test.Flags, cpu.P);
            var beforeRead = mechanism.CaptureCheckpoint();
            Assert.Equal(test.Edge, beforeRead.ByteReadyEdge);
            Assert.Equal(phase, beforeRead.NativeRotation?.Phase);
            // A value supplied only for the final cycle distinguishes an early data read.
            unit.Bus.Write(operand, test.Data);
            clock.Step();

            var after = mechanism.CaptureCheckpoint();
            var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(after.NativeRotation);
            var timing = live.Phase.Circuit;
            AssertSample(test, new Sample(cpu.PC, clock.TotalCycles, (cpu.P & 2) != 0, (cpu.P & 0x80) != 0,
                (cpu.P & 0x40) != 0, after.ByteReadyEdge, after.ByteReadyLevel,
                new Rotation(live.Phase.Clock, live.HeadOffset, timing.Index, timing.Lead,
                    timing.SoDelay, timing.FilterCounter, timing.FilterState)));
            Assert.True(cpu.IsInstructionBoundary);
        }
    }
}
