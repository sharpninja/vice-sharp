using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MappedArithmeticTests
{
    /// <summary>
    /// Use case: Native drive mapped arithmetic matches pinned reads and so.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mapped-alu-so, TEST-SNP-002.
    /// Compare the production 1541 data-bus reads, arithmetic, and GCR rotation with pinned VICE.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_mapped_arithmetic_matches_pinned_reads_and_so()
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
        var readAudit = new ReadAuditRam(ram, clock);
        drive.Bus.RegisterDevice(readAudit);
        try
        {
            foreach (var path in Cases())
            {
                LoadMemory(path.Mode, path.Opcode, path.Value, ram.Write);
                clock.AdoptElapsedCycles(DriveStart);
                cpu.AdoptNativeInstructionBoundary(path.A, path.Mode.X, path.Mode.Y, 0xff, path.P, Start, 0);
                var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 0, 0, path.Delay, 60, 0, 0, 0);
                var phase = new C64Native1541RotationContinuation(DriveStart, 3142864, 0, 0, 0, 0, 0,
                    true, 0, 0, 0, 30000, 0, 0, circuit);
                mechanism.RestoreNativeMechanism(raw with
                {
                    HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
                    ReadMode = true, ByteReadyMask = 6, ByteReadyLevel = false, ByteReadyEdge = path.SavedEdge, Rotation = phase
                }, 6);

                readAudit.Trace.Clear();
                for (int elapsed = 1; elapsed < path.Mode.Cycles; elapsed++)
                {
                    clock.Step();
                    Assert.False(cpu.IsInstructionBoundary, $"Opcode {path.Opcode:X2} closed on clock {elapsed}.");
                    Assert.Equal(path.A, cpu.A);
                    Assert.Equal(path.P, cpu.P);
                }
                Assert.Equal(phase, mechanism.CaptureCheckpoint().NativeRotation?.Phase);
                clock.Step();

                var after = mechanism.CaptureCheckpoint();
                var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(after.NativeRotation);
                var timing = live.Phase.Circuit;
                Compare(path, new(cpu.PC, clock.TotalCycles, cpu.A, (byte)(cpu.P & 0xc3), after.ByteReadyEdge,
                    after.ByteReadyLevel, new(live.Phase.Clock, live.HeadOffset, timing.Index, timing.Lead,
                        timing.SoDelay, timing.FilterCounter, timing.FilterState)), readAudit.Trace.ToArray());
                Assert.True(cpu.IsInstructionBoundary, $"Opcode {path.Opcode:X2} missed its final clock.");
            }
        }
        finally
        {
            drive.Bus.UnregisterDevice(readAudit);
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-mapped-alu-so. Observe the real drive RAM reads in bus dispatch order.
    /// 2026-11-27, ac-c64-native-c1541-rmw-alu-so. Report the CPU/device boundary at each mapped write.
    /// </summary>
    private sealed class ReadAuditRam(RamDevice ram, SystemClock clock) : IAddressSpace
    {
        public List<Transfer> Trace { get; } = [];
        public Action<int>? BeforeWrite { get; set; }
        public DeviceId Id => ram.Id;
        public string Name => ram.Name;
        public void Reset() => ram.Reset();
        public bool HandlesAddress(ushort address) => ram.HandlesAddress(address);
        public byte Peek(ushort address) => ram.Peek(address);
        /// <summary>2026-11-27, ac-c64-native-c1541-rmw-alu-so. Record the stamp and state before storing each bus byte.</summary>
        public void Write(ushort address, byte value)
        {
            int stamp = (int)(clock.CpuBusSourceClock - DriveStart);
            Trace.Add(new(stamp, address, value, true));
            BeforeWrite?.Invoke(stamp);
            ram.Write(address, value);
        }

        /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Record the returned value at the real CPU source clock.</summary>
        public byte Read(ushort address)
        {
            byte value = ram.Read(address);
            Trace.Add(new((int)(clock.CpuBusSourceClock - DriveStart), address, value));
            return value;
        }
    }
}
