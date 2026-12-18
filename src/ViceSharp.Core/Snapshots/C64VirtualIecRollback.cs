using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Serial;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback and ac-c64-iec-channel-rollback.
/// Capture the board's simulated IEC drives and active serial trap before live apply.
/// </summary>
internal sealed class C64VirtualIecRollback
{
    private readonly ImmutableArray<(IecDrive Drive, IecDrive.RollbackState State)> _drives;
    private readonly KernalSerialTrap? _trap;
    private readonly KernalSerialTrap.Checkpoint? _trapState;
    private readonly VirtualDriveServer? _serialDrive;
    private readonly VirtualDriveServer.FilenameState? _filename;
    private readonly C64Cia2InterfaceDevice? _cia2Interface;
    private readonly byte _fastIecHostOutput;

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Capture rollback under the owning session lock.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Also capture FSDRIVE when no ROM trap is wired.
    /// 2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Capture the board's external serial latch.
    /// </summary>
    internal C64VirtualIecRollback(IMachine board)
    {
        var memory = board.Devices.GetByRole(DeviceRole.SystemRam) as C64MemoryMap;
        _cia2Interface = board.Devices.GetAll<C64Cia2InterfaceDevice>().SingleOrDefault();
        _fastIecHostOutput = _cia2Interface?.FastIecHostOutput ?? 0xFF;
        _trap = memory?.SerialTrap;
        _trapState = _trap?.CaptureCheckpoint();
        if (_trapState is null)
        {
            _serialDrive = memory?.SerialDrive;
            _filename = _serialDrive?.CaptureFilename();
        }
        _drives = [.. board.Devices.GetAll<IecDrive>().Select(drive => (drive, drive.CaptureRollback()))];
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Restore media before returning the trap to its saved command state.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Restore the independent serial filename workspace if there is no trap.
    /// 2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Restore the prior fast feedback without publishing port writes.
    /// </summary>
    internal void Restore()
    {
        foreach (var (drive, state) in _drives)
            drive.RestoreRollback(state);
        if (_trapState is not null)
            _trap!.RestoreCheckpoint(_trapState);
        else if (_filename is not null)
            _serialDrive!.RestoreFilename(_filename);
        if (_cia2Interface is not null)
            _cia2Interface.FastIecHostOutput = _fastIecHostOutput;
    }
}
