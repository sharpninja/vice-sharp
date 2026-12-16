using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.C1541;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback and ac-c1541-via-timer-rollback.
/// Verify the true 1541 media and phase state on the registered native restore failure path.
/// </summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C1541NativeRollbackTests
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Disk, head and CPU-visible observations.</summary>
    private sealed record Rotation(bool Dirty, bool Ejected, bool OriginalMounted, byte SectorByte,
        bool LedOn, byte SavedGcr, byte ResumedGcr, byte FollowingGcr, int ReadyTick);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback. Timer and IRQ observations across PHI2.</summary>
    private sealed record Timer(byte CpuCounter, byte EndCounter, bool IrqAtRestore, int IrqTick, bool IrqAfterAck);

    // Pinned VICE fsimage-dxx.c starts track 18 at raw byte 4009 in this D64.
    // The next three GCR bytes encode the leading bits of a zero data block.
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Assert saved track data and next deadline.</summary>
    private static void AssertRotation(Rotation actual) =>
        Assert.Equal(new Rotation(true, false, true, 0xf1, true, 0x52, 0x94, 0xa5, 19), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback. Assert T1 one-shot expiry and acknowledgement.</summary>
    private static void AssertTimer(Timer actual) => Assert.Equal(new Timer(8, 7, false, 8, false), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback. Reject damage to individual restored observations.</summary>
    [Fact]
    public void Mock_rotation_rejects_missing_media_and_shift_state()
    {
        var saved = new Rotation(true, false, true, 0xf1, true, 0x52, 0x94, 0xa5, 19);
        AssertRotation(saved);
        foreach (var wrong in new[]
        {
            saved with { Dirty = false },
            saved with { Ejected = true },
            saved with { OriginalMounted = false },
            saved with { SectorByte = 0xe7 },
            saved with { LedOn = false },
            saved with { SavedGcr = 0xff },
            saved with { ResumedGcr = 0xd4 },
            saved with { FollowingGcr = 0x94 },
            saved with { ReadyTick = 26 }
        })
            Assert.Throws<EqualException>(() => AssertRotation(wrong));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback. Reject collapsed counter phases and incorrect IRQ behavior.</summary>
    [Fact]
    public void Mock_timer_rejects_each_counter_or_irq_error()
    {
        var saved = new Timer(8, 7, false, 8, false);
        AssertTimer(saved);
        foreach (var wrong in new[]
        {
            saved with { CpuCounter = 7 },
            saved with { EndCounter = 8 },
            saved with { IrqAtRestore = true },
            saved with { IrqTick = 9 },
            saved with { IrqAfterAck = true }
        })
            Assert.Throws<EqualException>(() => AssertTimer(wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback and ac-c1541-via-timer-rollback.
    /// Resume an actual coordinated drive after an apply resets it and replaces its live media.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    public void Failed_restore_resumes_the_mounted_disk_and_via_timer()
    {
        var factory = C64MediaTestHost.CreateRuntimeFactory();
        var session = factory.Create(new CreateEmulatorSessionRequest("c64", TrueDrive: true));
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), device => device.BaseAddress == 0x1c00);
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var irq = Assert.IsType<InterruptLine>(Assert.Single(via.ConnectedLines));
        var original = NewDisk();
        mechanism.Mount(original);
        BanachPrepareDriveRollback(via, cpu, RunDriveHardware, WriteSurface);

        int outputChanges = 0;
        var previousOutput = via.PortBOutputChanged;
        via.PortBOutputChanged = value =>
        {
            outputChanges++;
            previousOutput?.Invoke(value);
        };

        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        bool mutationReached = false;
        int eventsAfterMutation = -1;
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(context, () => new C64NativeSnapshotRollback(rig).Restore, ApplyThenFail,
                TestContext.Current.CancellationToken));
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.True(mutationReached);
        Assert.Equal(eventsAfterMutation, outputChanges);
        BanachObserveDriveRollback(original, via, mechanism, cpu, irq, RunDriveHardware);

        static D64DiskImageDevice NewDisk() => new(new D64Image(new byte[D64Image.DiskSize35Track]));

        void WriteSurface(byte value) => BanachWriteDriveSurface(value, original);

        void RunDriveHardware(int cycles) => BanachRunDriveHardware(cycles, via, mechanism);

        void ApplyThenFail() => BanachApplyDriveThenFail(rig, original, mechanism, via, ref outputChanges, ref eventsAfterMutation, ref mutationReached, WriteSurface, NewDisk);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="original">The existing original input.</param>
    /// <param name="via">The existing via input.</param>
    /// <param name="mechanism">The existing mechanism input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="RunDriveHardware">The existing RunDriveHardware input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachObserveDriveRollback(D64DiskImageDevice original, Via6522 via, C1541DriveMechanismDevice mechanism, Mos6502 cpu, InterruptLine irq, Action<int> RunDriveHardware) {

        bool dirty = original.IsDirty;
        bool ejected = original.IsEjected;
        byte sector = original.Image.ReadSectorByte(18, 10, 215);
        byte savedGcr = via.Read(0x1c01);
        bool led = mechanism.LedOn;
        bool irqAtRestore = irq.IsAsserted;
        byte endCounter = via.Peek(0x1c04);
        byte cpuCounter = via.Read(0x1c04);
        int irqTick = 0;
        int readyTick = 0;
        for (int tick = 1; tick <= 19; tick++)
        {
            RunDriveHardware(1);
            if (irqTick == 0 && irq.IsAsserted)
                irqTick = tick;
            if (readyTick == 0 && (cpu.P & 0x40) != 0)
                readyTick = tick;
        }

        byte resumedGcr = via.Read(0x1c01);
        _ = via.Read(0x1c04);
        AssertTimer(new Timer(cpuCounter, endCounter, irqAtRestore, irqTick, irq.IsAsserted));
        RunDriveHardware(26);
        byte followingGcr = via.Read(0x1c01);
        original.Eject();
        bool originalMounted = via.Read(0x1c01) == 0xff;
        AssertRotation(new Rotation(dirty, ejected, originalMounted, sector, led, savedGcr, resumedGcr, followingGcr, readyTick));

    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="value">The existing value input.</param>
    /// <param name="original">The existing original input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachWriteDriveSurface(byte value, D64DiskImageDevice original) {

            var sectorData = original.Image.GetSector(18, 10).ToArray();
            sectorData[215] = value;
            original.WriteSector(18, 10, sectorData);
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="cycles">The existing cycles input.</param>
    /// <param name="via">The existing via input.</param>
    /// <param name="mechanism">The existing mechanism input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachRunDriveHardware(int cycles, Via6522 via, C1541DriveMechanismDevice mechanism) {

            for (int i = 0; i < cycles; i++)
            {
                via.Tick();
                mechanism.Tick();
            }
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="rig">The existing rig input.</param>
    /// <param name="original">The existing original input.</param>
    /// <param name="mechanism">The existing mechanism input.</param>
    /// <param name="via">The existing via input.</param>
    /// <param name="outputChanges">The existing outputChanges input, retaining the caller's shared cell.</param>
    /// <param name="eventsAfterMutation">The existing eventsAfterMutation input, retaining the caller's shared cell.</param>
    /// <param name="mutationReached">The existing mutationReached input, retaining the caller's shared cell.</param>
    /// <param name="WriteSurface">The existing WriteSurface input.</param>
    /// <param name="NewDisk">The existing NewDisk input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachApplyDriveThenFail(CoordinatorMachine rig, D64DiskImageDevice original, C1541DriveMechanismDevice mechanism, Via6522 via, ref int outputChanges, ref int eventsAfterMutation, ref bool mutationReached, Action<byte> WriteSurface, Func<D64DiskImageDevice> NewDisk) {

            rig.Reset();
            WriteSurface(0xe7);
            original.ClearDirty();
            original.Eject();
            mechanism.Mount(NewDisk());
            via.Write(0x1c02, 0xff);
            via.Write(0x1c00, 0x05);
            eventsAfterMutation = outputChanges;
            mutationReached = true;
            throw new InvalidOperationException("Injected failure after changing the drive hardware.");
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="via">The existing via input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="RunDriveHardware">The existing RunDriveHardware input.</param>
    /// <param name="WriteSurface">The existing WriteSurface input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachPrepareDriveRollback(Via6522 via, Mos6502 cpu, Action<int> RunDriveHardware, Action<byte> WriteSurface) {

        via.Write(0x1c0c, 0x02);
        via.Write(0x1c02, 0xff);
        via.Write(0x1c00, 0x6e);
        via.Write(0x1c0e, 0xc0);
        via.Write(0x1c04, 40);
        via.Write(0x1c05, 0);
        RunDriveHardware(33);
        cpu.P &= 0xbf;
        WriteSurface(0xf1);

    }
}
