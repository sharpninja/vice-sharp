using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541StackSequenceTests
{
    /// <summary>
    /// Use case: Native drive stack matches pinned bus and cpu state.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence, TEST-SNP-002.
    /// Compare the production drive bus and stack state against the fourteen pinned VICE cases.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_stack_matches_pinned_bus_and_cpu_state()
    {
        var stock = await C64Native1541MountedPortBTests.CaptureMountedStateAsync(TestContext.Current.CancellationToken);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(stock.Continuation!.DriveCpus).Mechanism);
        Assert.Equal(7142, raw.GcrTracks[34].Length);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var machine = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(machine.Coordinator.Systems.Skip(1));
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var ram = Assert.IsType<RamDevice>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var audit = new StackAuditRam(ram, clock);
        drive.Bus.RegisterDevice(audit);
        try
        {
            foreach (StackCase test in Cases)
            {
                SeedMemory(test, ram.Write);
                clock.AdoptElapsedCycles(DriveStart);
                cpu.AdoptNativeInstructionBoundary(InitialA, 0, 0, test.Sp, test.P, test.Start, 0);
                var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 0, 0, test.Delay, 60, 0, 0, 0);
                var phase = new C64Native1541RotationContinuation(DriveStart, 3142864, 0, 0, 0, 0, 0,
                    true, 0, 0, 0, 30000, 0, 0, circuit);
                byte mask = test.Motor ? (byte)6 : (byte)2;
                mechanism.RestoreNativeMechanism(raw with
                {
                    HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
                    ReadMode = true, ByteReadyMask = mask, ByteReadyLevel = false, ByteReadyEdge = test.Edge, Rotation = phase
                }, mask);

                audit.Trace.Clear();
                for (int elapsed = 1; elapsed < test.Expected.Cycles; elapsed++)
                {
                    clock.Step();
                    Assert.False(cpu.IsInstructionBoundary, $"Opcode {test.Opcode:X2} closed on clock {elapsed}.");
                }
                clock.Step();
                var checkpoint = mechanism.CaptureCheckpoint();
                var native = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(checkpoint.NativeRotation);
                Compare(test, new(cpu.PC, (int)(clock.TotalCycles - DriveStart), cpu.S, ObserveStack(ram.Peek), cpu.A, cpu.P,
                    checkpoint.ByteReadyEdge, checkpoint.ByteReadyLevel, (int)(native.Phase.Clock - DriveStart),
                    native.Phase.Circuit.SoDelay), audit.Trace.ToArray());
                Assert.True(cpu.IsInstructionBoundary, $"Opcode {test.Opcode:X2} missed its final clock.");
            }
        }
        finally
        {
            drive.Bus.UnregisterDevice(audit);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Observe the real mapped RAM in dispatch order.</summary>
    private sealed class StackAuditRam(RamDevice ram, SystemClock clock) : IAddressSpace
    {
        public List<Access> Trace { get; } = [];
        public DeviceId Id => ram.Id;
        public string Name => ram.Name;
        public void Reset() => ram.Reset();
        public bool HandlesAddress(ushort address) => ram.HandlesAddress(address);
        public byte Peek(ushort address) => ram.Peek(address);

        /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Keep the returned byte with the observed read stamp.</summary>
        public byte Read(ushort address)
        {
            byte value = ram.Read(address);
            Trace.Add(new((int)(clock.CpuBusSourceClock - DriveStart), address, value));
            return value;
        }

        /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Record and apply the physical stack write.</summary>
        public void Write(ushort address, byte value)
        {
            Trace.Add(new((int)(clock.CpuBusSourceClock - DriveStart), address, value, true));
            ram.Write(address, value);
        }
    }
}
