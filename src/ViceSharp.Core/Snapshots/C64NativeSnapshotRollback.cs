using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Wiring;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03 and ac-c64-reu-rollback.
/// Retain the C64 runtime image and the simulated IEC and REC state outside that image.
/// </summary>
internal sealed class C64NativeSnapshotRollback
{
    private readonly IMachine _board;
    private readonly RuntimeSnapshotStore _store = new();
    private readonly ISnapshot _runtime;
    private readonly C64VirtualIecRollback _iec;
    private readonly C64Reu1764Port? _reu;
    private readonly C64Reu1764Port.Checkpoint? _reuState;
    private readonly ImmutableArray<C1541DriveRollback> _drives;
    private readonly SystemCoordinator? _coordinator;
    private readonly Action? _restoreClocks;
    private readonly Action<Action>? _restoreIecBus;
    private readonly Action? _restoreMemoryExpansion;
    private readonly C64MemoryMap? _memory;
    private readonly NativeBoardRomImages? _romImages;
    private readonly Action? _restoreUserPort;
    private readonly Action? _restoreDatasette;
    private readonly Action? _restoreTapeRead;
    private readonly Action? _restoreRasterCanvas;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03 and ac-c64-standalone-clock-rollback. Capture standalone or coordinated clocks under the session lock.
    /// 2026-12-16, ac-c64-native-vic-raster-canvas. Retain the prior presented frame and independent raster cursor.</summary>
    internal C64NativeSnapshotRollback(IMachine board)
    {
        _board = board;
        var rig = board as CoordinatorMachine;
        _coordinator = rig?.Coordinator;
        using var pause = _coordinator?.PausePeripheralSynchronization();
        _restoreClocks = _coordinator?.CaptureClockRollback() ?? (board.Clock as SystemClock)?.CaptureClockRollback();
        _restoreIecBus = (rig?.IecBus as InterSystemBus)?.CaptureRollback();
        _runtime = _store.Capture(board);
        _restoreRasterCanvas = (board.Devices.GetByRole(DeviceRole.VideoChip) as Mos6569)?.CaptureNativeRasterCanvasRollback();
        _iec = new C64VirtualIecRollback(board);
        var memory = board.Devices.GetByRole(DeviceRole.SystemRam) as C64MemoryMap;
        _memory = memory;
        _romImages = memory?.CaptureNativeRomImages();
        _reu = memory?.Reu1764Port;
        _restoreMemoryExpansion = memory?.CaptureMemoryExpansionRollback();
        _restoreUserPort = board.Devices.GetAll<UserPortBinding>().SingleOrDefault()?.CaptureRollback();
        _restoreDatasette = memory?.Datasette?.CaptureNativeRestoreRollback();
        _restoreTapeRead = board.Devices.GetAll<DatasetteReadBinding>().SingleOrDefault()?.CaptureNativeRestoreRollback();
        _reuState = _reu?.CaptureCheckpoint();
        // 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-media-rotation-rollback and ac-c1541-via-timer-rollback.
        _drives = _coordinator is { } coordinator
            ? [.. coordinator.Systems.Skip(1).SelectMany(drive => drive.Devices.GetAll<C1541DriveMechanismDevice>(),
                (drive, mechanism) => new C1541DriveRollback(drive, mechanism))]
            : [];
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Restore the exact staged clock and apply device checkpoints without new IRQ edges.
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-03. Share the pause and IEC latch restore around the board-specific checkpoints.</summary>
    internal void Restore() =>
        NativeIecDriveRestore.RestoreWithSynchronizationPaused(_coordinator, _restoreIecBus, RestoreDevices);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Restore clocks after devices so saved IRQ edges win.
    /// 2026-12-16, ac-c64-native-vic-raster-canvas. Restore the canvas after the chip snapshot.</summary>
    private void RestoreDevices()
    {
        _restoreUserPort?.Invoke();
        // 2026-11-28, ac-c64-native-board-rom. Restore the original reset/fetch views before restoring the runtime.
        _memory?.RestoreNativeRomImages(_romImages);
        _store.Restore(_board, _runtime);
        _restoreRasterCanvas?.Invoke();
        _restoreDatasette?.Invoke();
        _restoreTapeRead?.Invoke();
        _restoreMemoryExpansion?.Invoke();
        _iec.Restore();
        if (_reuState is not null)
            _reu!.RestoreCheckpoint(_reuState);
        foreach (var drive in _drives)
            drive.Restore();
        _restoreClocks?.Invoke();
    }
}
