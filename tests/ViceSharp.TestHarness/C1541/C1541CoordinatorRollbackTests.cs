using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.C1541;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback and ac-c1541-iec-ownership-rollback.
/// Verify physical RAM, clocks and IEC ownership around a failed C64 native apply.
/// </summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C1541CoordinatorRollbackTests
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Clock positions at capture, restore and resume.</summary>
    private sealed record Clocks(long DriveAtApply, long HostRestored, long CoordinatorRestored, long DriveRestored,
        long HostAfterStep, long CoordinatorAfterStep, long DriveAfterStep);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Observed owners, IRQ and the response to ATN.</summary>
    private sealed record Iec(string RestoredPulls, int SyntheticEdges, int DeviceNumber, bool Ca1Flag, bool ViaIrq,
        string ReleasedAtnPulls, bool DataHighAfterExternalRelease);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Distinguish adjacent RAM cells.</summary>
    private static byte[] ExpectedRam() => Enumerable.Range(0, 0x800)
        .Select(address => unchecked((byte)(address * 13 + (address >> 8) + 3))).ToArray();

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Assert all physical drive RAM bytes.</summary>
    private static void AssertRam(byte[] actual) => Assert.Equal<byte>(ExpectedRam(), actual);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Assert the PAL-to-1 MHz drive clock handoff.
    /// 2026-12-16, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Check the drive against its independent, uninterrupted schedule.
    /// </summary>
    private static void AssertClocks(Clocks actual, long referenceBefore, long referenceAfter) =>
        Assert.Equal(new Clocks(referenceBefore, 48, 37, referenceBefore, 49, 49, referenceAfter), actual);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback.
    /// IEC wire ownership follows CIA2 ATN, VIA1 CLK and ATNA, plus the diagnostic endpoint.
    /// </summary>
    private static void AssertIec(Iec actual) => Assert.Equal(new Iec(
        "ATN:c64|CLK:drive-8|DATA:diagnostic,drive-8|SRQ:diagnostic", 0, 8, true, true,
        "ATN:|CLK:drive-8|DATA:diagnostic|SRQ:diagnostic", true), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Reject unrestored RAM and premature clock catch-up.</summary>
    [Fact]
    public void Mock_ram_and_schedule_reject_wrong_observations()
    {
        var memory = ExpectedRam();
        AssertRam(memory);
        foreach (var address in new[] { 0, 0x128, 0x7ff })
        {
            var wrong = memory.ToArray();
            wrong[address] ^= 1;
            Assert.Throws<EqualException>(() => AssertRam(wrong));
        }
        var saved = new Clocks(33, 48, 37, 33, 49, 49, 45);
        AssertClocks(saved, 33, 45);
        foreach (var wrong in new[]
        {
            saved with { DriveAtApply = 48 },
            saved with { HostRestored = 47 },
            saved with { CoordinatorRestored = 0 },
            saved with { DriveRestored = 0 },
            saved with { HostAfterStep = 48 },
            saved with { CoordinatorAfterStep = 38 },
            saved with { DriveAfterStep = 38 }
        })
            Assert.Throws<EqualException>(() => AssertClocks(wrong, 33, 45));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Reject lost VIA and IEC ownership.</summary>
    [Fact]
    public void Mock_iec_rejects_a_lost_owner_and_replayed_edges()
    {
        var saved = new Iec("ATN:c64|CLK:drive-8|DATA:diagnostic,drive-8|SRQ:diagnostic", 0, 8, true, true,
            "ATN:|CLK:drive-8|DATA:diagnostic|SRQ:diagnostic", true);
        AssertIec(saved);
        foreach (var wrong in new[]
        {
            saved with { RestoredPulls = "ATN:c64|CLK:drive-8|DATA:diagnostic|SRQ:diagnostic" },
            saved with { SyntheticEdges = 1 },
            saved with { DeviceNumber = 10 },
            saved with { Ca1Flag = false },
            saved with { ViaIrq = false },
            saved with { ReleasedAtnPulls = "ATN:|CLK:drive-8|DATA:diagnostic,drive-8|SRQ:diagnostic" },
            saved with { DataHighAfterExternalRelease = false }
        })
            Assert.Throws<EqualException>(() => AssertIec(wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback and ac-c1541-iec-ownership-rollback.
    /// Change a real coordinated rig during apply and verify that rollback reconstructs only the saved state.
    /// 2026-12-16, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Compare the saved and resumed IEC schedule with an uninterrupted rig.
    /// </summary>
    [Fact]
    public void Failed_restore_preserves_ram_clocks_and_iec_owners()
    {
        var session = C64MediaTestHost.CreateRuntimeFactory()
            .Create(new CreateEmulatorSessionRequest("c64", TrueDrive: true));
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var coordinator = rig.Coordinator;
        var drive = Assert.Single(coordinator.Systems.Skip(1));
        var hostClock = Assert.IsType<SystemClock>(rig.Clock);
        var driveClock = Assert.IsType<SystemClock>(drive.Clock);
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), device => device.BaseAddress == 0x1800);
        var irq = Assert.IsType<InterruptLine>(Assert.Single(via.ConnectedLines));
        var serial = Assert.Single(drive.Devices.GetAll<C1541IecInterfaceDevice>());
        var cia = Assert.IsType<Mos6526>(rig.Devices.GetByRole(DeviceRole.Cia2));
        var bus = Assert.IsAssignableFrom<IInterSystemBus>(rig.IecBus);
        var diagnostic = bus.AttachEndpoint("diagnostic");

        ConfigureSavedRollbackPins(coordinator, ram, diagnostic, via, cia, hostClock);
        var driveReference = ObserveUninterruptedDriveClock();
        Assert.Equal(driveReference.BeforeSchedule, coordinator.CaptureClockSnapshot());

        int edges = 0;
        bus.LineChanged += (_, _) => edges++;
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        long driveAtApply = -1;
        int edgesAfterMutation = -1;
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(context, () => new C64NativeSnapshotRollback(rig).Restore, ApplyThenFail,
                TestContext.Current.CancellationToken));

        AssertRollbackErrorAndRam(error, session, context, ram);
        Assert.Equal(driveReference.BeforeSchedule, coordinator.CaptureClockSnapshot());
        AssertRollbackIecAndClockContinuation(bus, diagnostic, cia, via, irq, serial, edges - edgesAfterMutation,
            coordinator, driveAtApply, hostClock, driveClock, driveReference);

        void ApplyThenFail()
        {
            driveAtApply = driveClock.TotalCycles;

        MutateRollbackHardwarePins(rig, ram, via, serial, diagnostic);
            edgesAfterMutation = edges;
            throw new InvalidOperationException("Injected failure after changing both clocks and IEC owners.");
        }
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Observe both clock boundaries on a fresh rig without running a restore transaction.</summary>
    private static DriveClockReference ObserveUninterruptedDriveClock()
    {
        var session = C64MediaTestHost.CreateRuntimeFactory()
            .Create(new CreateEmulatorSessionRequest("c64", TrueDrive: true));
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var coordinator = rig.Coordinator;
        var drive = Assert.Single(coordinator.Systems.Skip(1));
        var hostClock = Assert.IsType<SystemClock>(rig.Clock);
        var cia = Assert.IsType<Mos6526>(rig.Devices.GetByRole(DeviceRole.Cia2));
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), device => device.BaseAddress == 0x1800);
        var bus = Assert.IsAssignableFrom<IInterSystemBus>(rig.IecBus);
        var diagnostic = bus.AttachEndpoint("diagnostic");
        ConfigureSavedRollbackPins(coordinator, ram, diagnostic, via, cia, hostClock);
        long before = drive.Clock.TotalCycles;
        byte[] beforeSchedule = coordinator.CaptureClockSnapshot();
        cia.Write(0xdd00, 0);
        diagnostic.Pull(IecInterSystemBus.Data, low: false);
        coordinator.Step();
        return new(before, drive.Clock.TotalCycles, beforeSchedule, coordinator.CaptureClockSnapshot());
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Clock positions and schedules captured without rollback.</summary>
    private sealed record DriveClockReference(long Before, long After, byte[] BeforeSchedule, byte[] AfterSchedule);

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static void ConfigureSavedRollbackPins(SystemCoordinator coordinator, IMemory ram, IBusEndpoint diagnostic, Via6522 via, Mos6526 cia, SystemClock hostClock)
    {

        coordinator.Step(37 - hostClock.TotalCycles);
        ExpectedRam().AsSpan().CopyTo(ram.Span);
        diagnostic.Pull(IecInterSystemBus.Data, low: true);
        diagnostic.Pull(IecInterSystemBus.Srq, low: true);
        via.Write(0x180c, 1);
        via.Write(0x180e, 0x82);
        via.Write(0x1802, 0x1a);
        via.Write(0x1800, 0x08);
        cia.Write(0xdd02, 0x38);
        cia.Write(0xdd00, 0x08);
        hostClock.RestoreLegacyPosition(48);

    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static void MutateRollbackHardwarePins(CoordinatorMachine rig, IMemory ram, Via6522 via, C1541IecInterfaceDevice serial, IBusEndpoint diagnostic)
    {
            rig.WarmReset();
            ram.Span.Fill(0xe7);
            // ATN is high after reset. Change ATNA so an un-restored latch
            // would continue to pull DATA after the saved host releases ATN.
            via.Write(0x1802, 0x1a);
            via.Write(0x1800, 0x10);
            serial.DeviceNumber = 10;
            diagnostic.Pull(IecInterSystemBus.Srq, low: false);

    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static void AssertRollbackErrorAndRam(ViceSnapshotCompatibilityException error, EmulatorRuntimeSession session, NativeSnapshotRestoreTransaction.Context context, IMemory ram)
    {
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.Equal(context.Generation, session.SnapshotMutationGeneration);

        AssertRam(ram.Span.ToArray());

    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static void AssertRollbackIecAndClockContinuation(IInterSystemBus bus, IBusEndpoint diagnostic,
        Mos6526 cia, Via6522 via, InterruptLine irq, C1541IecInterfaceDevice serial, int syntheticEdges,
        SystemCoordinator coordinator, long driveAtApply, SystemClock hostClock, SystemClock driveClock,
        DriveClockReference driveReference)
    {
        string restoredPulls = Pulls(bus);
        int deviceNumber = serial.DeviceNumber;
        bool ca1Flag = (via.Peek(0x180d) & 0x02) != 0;
        bool viaIrq = irq.CaptureSources().Contains(via.SourceId.Value);
        long hostRestored = hostClock.TotalCycles;
        long coordinatorRestored = coordinator.TotalHostCycles;
        long driveRestored = driveClock.TotalCycles;

        cia.Write(0xdd00, 0);
        string releasedPulls = Pulls(bus);
        diagnostic.Pull(IecInterSystemBus.Data, low: false);
        AssertIec(new Iec(restoredPulls, syntheticEdges, deviceNumber, ca1Flag, viaIrq, releasedPulls,
            bus.ReadLine(IecInterSystemBus.Data)));
        coordinator.Step();
        AssertClocks(new Clocks(driveAtApply, hostRestored, coordinatorRestored, driveRestored,
            hostClock.TotalCycles, coordinator.TotalHostCycles, driveClock.TotalCycles), driveReference.Before, driveReference.After);
        Assert.Equal(driveReference.AfterSchedule, coordinator.CaptureClockSnapshot());
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Read all signal owners in ordinal order.</summary>
    private static string Pulls(IInterSystemBus bus) => string.Join('|', bus.Snapshot().Lines.Select(line =>
        $"{line.Signal}:{string.Join(',', line.Pullers.Order(StringComparer.Ordinal))}"));
}
