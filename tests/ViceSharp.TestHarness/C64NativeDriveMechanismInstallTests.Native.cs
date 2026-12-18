using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64NativeDriveMechanismInstallTests
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-install and TEST-SNP-002.
    /// Drive the registered restore transaction and observe the real mapped bus and device state.
    /// </summary>
    private static async Task<PortRead[]> ReadRestoredPortsAsync()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var stock = await C64NativeDriveViaInstallTests.ReadDriveFixtureAsync("active-1541-pending-irq-c64c.vsf",
            "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375", cancellation).ConfigureAwait(true);
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var driveBus = Assert.IsType<BasicBus>(drive.Bus);
        var hostCpu = Assert.IsType<Mos6502>(rig.PrimaryCpu);
        var driveCpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);

        return [ReadFromFreshRestore(0x1c01), ReadFromFreshRestore(0x1c00)];

        PortRead ReadFromFreshRestore(ushort address)
        {
            var starting = transaction.Begin(session);
            transaction.Commit(starting, () => new C64NativeSnapshotRollback(rig).Restore,
                () => C64ViceSnapshotStateBridge.Apply(rig, stock), cancellation);
            var before = ReadBoundary();
            var value = driveBus.Read(address);
            return new PortRead(address, before, value, ReadBoundary());
        }

        Boundary ReadBoundary()
        {
            var current = mechanism.CaptureCheckpoint();
            return new Boundary(rig.Clock.TotalCycles, drive.Clock.TotalCycles, hostCpu.ExecutedCycles,
                driveCpu.ExecutedCycles, current.Head.HalfTrack, mechanism.LedOn, current.Head.MotorOn,
                current.ByteReadyLevel, current.ByteReadyEdge, current.LastPortBOutput, driveBus.LastBusValue);
        }
    }
}
