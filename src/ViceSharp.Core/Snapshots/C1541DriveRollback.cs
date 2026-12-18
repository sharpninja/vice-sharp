using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback and ac-c1541-via-timer-rollback.
/// Preserve a coordinated 1541's mechanical and VIA state before changing live hardware.
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. Include the current CPU phase and bus data.
/// </summary>
internal sealed class C1541DriveRollback
{
    private readonly C1541DriveMechanismDevice _mechanism;
    private readonly C1541DriveMechanismDevice.Checkpoint _rotation;
    private readonly ImmutableArray<(Via6522 Via, Via6522.Checkpoint State)> _vias;
    private readonly IMemory _ram;
    private readonly ImmutableArray<byte> _ramContents;
    private readonly C1541IecInterfaceDevice _interface;
    private readonly C1541IecInterfaceDevice.Checkpoint _interfaceState;
    private readonly Action _restoreCpu;
    private readonly Action _restoreBusData;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback and ac-c1541-iec-ownership-rollback. Capture RAM and the drive IO latches.</summary>
    internal C1541DriveRollback(IMachine drive, C1541DriveMechanismDevice mechanism)
    {
        _mechanism = mechanism;
        _rotation = mechanism.CaptureCheckpoint();
        _vias = [.. drive.Devices.GetAll<Via6522>().Select(via => (via, via.CaptureCheckpoint()))];
        _ram = drive.Devices.GetByRole(DeviceRole.DriveRam) as IMemory
            ?? throw new InvalidOperationException("The coordinated 1541 is missing its RAM device.");
        _ramContents = [.. _ram.Span];
        _interface = drive.Devices.GetAll<C1541IecInterfaceDevice>().Single();
        _interfaceState = _interface.CaptureCheckpoint();
        var cpu = drive.PrimaryCpu as Mos6502
            ?? throw new InvalidOperationException("The coordinated 1541 is missing its 6502.");
        var bus = drive.Bus as BasicBus
            ?? throw new InvalidOperationException("The coordinated 1541 is missing its shared bus.");
        _restoreCpu = cpu.CaptureExecutionRollback();
        _restoreBusData = bus.CaptureDataRollback();
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback. Restore without raising VIA pin or IRQ events.</summary>
    internal void Restore()
    {
        _mechanism.RestoreCheckpoint(_rotation);
        foreach (var (via, state) in _vias)
            via.RestoreCheckpoint(state);
        _ramContents.AsSpan().CopyTo(_ram.Span);
        _interface.RestoreCheckpoint(_interfaceState);
        _restoreCpu();
        _restoreBusData();
    }
}
