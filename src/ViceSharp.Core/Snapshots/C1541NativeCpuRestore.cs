using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
/// Owns the CPU, physical RAM, bus latch and clock part of managed 1541 installation.
/// </summary>
internal sealed class C1541NativeCpuRestore
{
    private const int DriveRamLength = 2048;
    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq. The pinned interrupt.h IK_IRQ bit.</summary>
    private const uint NativeActiveIrq = 1u << 1;
    private readonly SystemCoordinator _coordinator;
    private readonly IMachine _drive;
    private readonly Mos6502 _cpu;
    private readonly IMemory _ram;
    private readonly BasicBus _bus;
    private readonly C64Native1541CpuContinuation _source;
    private readonly SystemCoordinator.RestoredPeripheralClock _schedule;

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install. Reuse the resolved drive for device preparation.</summary>
    internal IMachine Drive => _drive;

    private C1541NativeCpuRestore(SystemCoordinator coordinator, IMachine drive, Mos6502 cpu, IMemory ram,
        BasicBus bus, C64Native1541CpuContinuation source, SystemCoordinator.RestoredPeripheralClock schedule)
    {
        _coordinator = coordinator;
        _drive = drive;
        _cpu = cpu;
        _ram = ram;
        _bus = bus;
        _source = source;
        _schedule = schedule;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Resolve and validate the unique drive unit and its paused CPU state before board mutation.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq.
    /// Require an already asserted IRQ to have an assertion clock at or before the saved boundary.
    /// </summary>
    internal static C1541NativeCpuRestore Prepare(IMachine board, ulong hostClock, C64Native1541CpuContinuation source)
    {
        if (board is not CoordinatorMachine rig || source.Unit is < 8 or > 11
            || hostClock > long.MaxValue || source.Clock > long.MaxValue
            || source.LastHost > long.MaxValue || source.StopClock > long.MaxValue
            || ((source.PendingInterrupts & NativeActiveIrq) != 0 && source.IrqClock > source.Clock)
            || source.Ram.IsDefault || source.Ram.Length != DriveRamLength)
            throw InvalidDrive(source.Unit);

        var coordinator = rig.Coordinator;
        var drives = coordinator.Systems.Skip(1).Where(machine =>
            machine.Architecture is IDriveArchitectureDescriptor descriptor && descriptor.DeviceNumber == source.Unit)
            .Take(2).ToArray();
        if (drives.Length != 1
            || drives[0].PrimaryCpu is not Mos6502 { ActiveCycleExecution: null } cpu
            || drives[0].Devices.GetByRole(DeviceRole.DriveRam) is not IMemory ram
            || ram.Span.Length != DriveRamLength || drives[0].Bus is not BasicBus bus)
            throw InvalidDrive(source.Unit);

        var schedule = new SystemCoordinator.RestoredPeripheralClock((long)source.LastHost, (long)source.StopClock,
            source.Fraction, source.SyncFactor);
        try
        {
            coordinator.ValidatePeripheralClock(drives[0], (long)hostClock, schedule);
        }
        catch (ArgumentException)
        {
            throw InvalidDrive(source.Unit);
        }

        return new C1541NativeCpuRestore(coordinator, drives[0], cpu, ram, bus, source, schedule);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Install the validated drive instruction boundary after adopting the saved host clock.
    /// The owning snapshot transaction holds the board lock while applying all device state.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq.
    /// Seed the saved IRQ age before the paired VIA restore installs the physical source.
    /// </summary>
    internal void Apply()
    {
        _coordinator.RestorePeripheralClock(_drive, (long)_source.Clock, _schedule);
        _source.Ram.AsSpan().CopyTo(_ram.Span);
        _cpu.AdoptNativeInstructionBoundary(_source.A, _source.X, _source.Y, _source.S, _source.P,
            _source.Pc, _source.LastOpcodeInfo);
        _bus.AdoptCpuDataLatch(_source.LastData);
        if ((_source.PendingInterrupts & NativeActiveIrq) != 0)
            ((SystemClock)_drive.Clock).AdoptInstructionCoreIrqClock((long)_source.IrqClock);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install. Describe a failed preflight.</summary>
    private static ViceSnapshotCompatibilityException InvalidDrive(int unit) =>
        new(ViceSnapshotErrorCode.ManagedValidationFailed, $"The native CPU boundary for drive {unit} has no compatible target.");
}
