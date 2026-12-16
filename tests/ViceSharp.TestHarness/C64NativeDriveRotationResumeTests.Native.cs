using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64NativeDriveRotationResumeTests
{
    private sealed record RestoredDrive(CoordinatorMachine Rig, C1541DriveMechanismDevice Mechanism,
        Via6522 Via, SystemClock Clock, BasicBus Bus);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
    /// Use the registered restore and inject only the independently measured guest operation at its source clock.
    /// </summary>
    private static async Task<Transition> WriteRestoredPcrAsync() => ApplyStockPcr(await OpenRestoredDriveAsync().ConfigureAwait(true));

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Follow the stock PCR write with its first Port B read.
    /// </summary>
    private static async Task<PortBTransition> ReadRestoredPortBAsync()
    {
        var drive = await OpenRestoredDriveAsync().ConfigureAwait(true);
        AssertStockTransition(ApplyStockPcr(drive));
        drive.Clock.AdoptElapsedCycles((long)StockPortBTransition.SourceClock);
        var before = Capture(drive);
        var value = drive.Bus.Read(StockPortBTransition.Address);
        var after = Capture(drive);
        return new PortBTransition(drive.Clock.CpuBusSourceClock, StockPortBTransition.Address, value, drive.Bus.LastBusValue,
            before.Motion, after.Motion, before.Circuit, after.Circuit);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation and
    /// ac-c64-native-public-1541-topology. Restore the pinned unit in the registered rig.
    /// </summary>
    /// <remarks>
    /// 2026-11-28, ac-c64-native-glue-bank-alarm. Both entry points
    /// restore a C64C with custom GLUE and its source-clock binding.
    /// </remarks>
    private static async Task<RestoredDrive> OpenRestoredDriveAsync(byte[]? publicSnapshot = null)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), candidate => candidate.BaseAddress == 0x1c00);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        if (publicSnapshot is not null)
        {
            var before = session.SnapshotMutationGeneration;
            var response = await RestorePublicDriveAsync(session, publicSnapshot, cancellation).ConfigureAwait(true);
            AssertPublic1541Restore(new(response.Status.Code, response.EmulatorStatus?.Cycle,
                rig.Clock.TotalCycles, clock.TotalCycles, session.SnapshotMutationGeneration - before));
        }
        else
        {
            var state = await C64NativeDriveViaInstallTests.ReadDriveFixtureAsync(DriveFixture, DriveFixtureHash, cancellation).ConfigureAwait(true);
            var registry = new EmulatorRuntimeRegistry();
            registry.Add(session);
            var transaction = new NativeSnapshotRestoreTransaction(registry);
            transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(rig).Restore,
                () => C64ViceSnapshotStateBridge.Apply(rig, state), cancellation);
        }

        Assert.Equal(5468L, clock.TotalCycles);
        return new RestoredDrive(rig, mechanism, via, clock, bus);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Drive the measured write through the mapped bus.</summary>
    private static Transition ApplyStockPcr(RestoredDrive drive)
    {
        // Isolate the drive circuit from the CPU that issues this already-observed write.
        drive.Clock.AdoptElapsedCycles((long)Stock.SourceClock);
        var before = Capture(drive).Motion;
        drive.Bus.Write(Stock.Address, Stock.Value);
        return new Transition(drive.Clock.CpuBusSourceClock, Stock.Address, drive.Via.Peek(Stock.Address),
            before, Capture(drive).Motion, drive.Bus.LastBusValue);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Read the hardware checkpoint without stepping it.</summary>
    private static (Rotation Motion, ReferenceCircuit Circuit) Capture(RestoredDrive drive)
    {
        var checkpoint = drive.Mechanism.CaptureCheckpoint();
        var live = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(checkpoint.NativeRotation);
        var phase = live.Phase;
        var motion = new Rotation(phase.Clock, phase.Accumulator, phase.BitCount, phase.ReadShift, phase.WriteShift,
            phase.ComplexMode, live.ReadMode, live.ReadyMask, checkpoint.ByteReadyLevel, checkpoint.ByteReadyEdge,
            Assert.IsType<byte>(checkpoint.NativeGcrReadLatch), phase.WriteLatch, phase.SpeedZone, phase.Rpm, phase.WobbleFactor);
        var circuit = phase.Circuit;
        return (motion, new ReferenceCircuit(circuit.Lead, circuit.Index, circuit.Ue7Reload, circuit.Ue7, circuit.Uf4,
            circuit.FilterCounter, circuit.NoFluxCounter, circuit.SoDelay, checkpoint.Head.GcrByteIndex));
    }
}
