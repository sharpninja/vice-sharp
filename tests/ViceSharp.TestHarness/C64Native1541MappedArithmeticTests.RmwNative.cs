using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MappedArithmeticTests
{
    /// <summary>
    /// Use case: Native drive compound arithmetic matches pinned write clocks and so.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so, TEST-SNP-002.
    /// Verify the production drive's two stores and the CPU and rotation state between them.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_compound_arithmetic_matches_pinned_write_clocks_and_so()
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
        var writes = new List<WriteObservation>();
        var audit = new ReadAuditRam(ram, clock)
        {
            BeforeWrite = stamp => writes.Add(ObserveCompoundState(cpu, mechanism, stamp))
        };
        drive.Bus.RegisterDevice(audit);
        try
        {
            foreach (CompoundPath path in CompoundCases())
            {
                LoadMemory(path.Mode, path.Opcode, path.Original, ram.Write);
                clock.AdoptElapsedCycles(DriveStart);
                cpu.AdoptNativeInstructionBoundary(path.A, path.Mode.X, path.Mode.Y, 0xff, path.P, Start, 0);
                RestoreCompoundMechanismFixture(path, mechanism, raw);

                audit.Trace.Clear();
                writes.Clear();
                int cycles = (int)(path.Expected.Clock - DriveStart);
                for (int elapsed = 1; elapsed < cycles; elapsed++)
                {
                    clock.Step();
                    Assert.False(cpu.IsInstructionBoundary, $"Opcode {path.Opcode:X2} closed on clock {elapsed}.");
                    Assert.Equal(path.Original, ram.Peek(path.Mode.Target));
                    if (elapsed < cycles - 1)
                    {
                        Assert.Equal(path.A, cpu.A);
                        Assert.Equal(path.P, cpu.P);
                    }
                }
                Assert.Equal(path.Expected.A, cpu.A);
                Assert.Equal(path.Expected.Nzvc, (byte)(cpu.P & 0xc3));
                clock.Step();

                var observed = ObserveCompoundState(cpu, mechanism, cycles);
                var state = new Sample(observed.Pc, clock.TotalCycles, observed.A, (byte)(observed.P & 0xc3),
                    observed.Edge, observed.Level, observed.Phase);
                CompareCompound(path, new(state, ram.Peek(path.Mode.Target)), audit.Trace.ToArray(), writes.ToArray());
                Assert.True(cpu.IsInstructionBoundary, $"Opcode {path.Opcode:X2} missed its final clock.");
            }
        }
        finally
        {
            drive.Bus.UnregisterDevice(audit);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-rmw-alu-so. Observe flags and SO without issuing extra bus accesses.</summary>
    private static WriteObservation ObserveCompoundState(Mos6502 cpu, C1541DriveMechanismDevice mechanism, int stamp)
    {
        var checkpoint = mechanism.CaptureCheckpoint();
        var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(checkpoint.NativeRotation);
        var circuit = live.Phase.Circuit;
        return new(stamp, cpu.PC, cpu.A, cpu.P, new(live.Phase.Clock, live.HeadOffset, circuit.Index, circuit.Lead,
            circuit.SoDelay, circuit.FilterCounter, circuit.FilterState), checkpoint.ByteReadyEdge, checkpoint.ByteReadyLevel);
    }

    /// <summary>Restores the original per-case rotation and mechanism inputs before the observed arithmetic clocks.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-rmw-alu-so. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="path">Original path value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="mechanism">Original mechanism value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="raw">Original raw value, reference or alias supplied at the unchanged execution point.</param>
    private static void RestoreCompoundMechanismFixture(CompoundPath path, C1541DriveMechanismDevice mechanism, C64Native1541MechanismContinuation raw)
    {
        var circuit = new C64Native1541ReferenceCircuit(15, 0, 200, 0x1234abcd, 0, 0, 0, path.Delay, 60, 0, 0, 0);
        var phase = new C64Native1541RotationContinuation(DriveStart, 3142864, 0, 0, 0, 0, 0,
            true, 0, 0, 0, 30000, 0, 0, circuit);
        mechanism.RestoreNativeMechanism(raw with
        {
            HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = 1, TrackLength = 7142,
            ReadMode = true, ByteReadyMask = 6, ByteReadyLevel = false, ByteReadyEdge = path.Edge, Rotation = phase
        }, 6);
    }
}
