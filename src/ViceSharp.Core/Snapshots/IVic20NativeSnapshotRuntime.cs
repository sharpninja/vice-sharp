using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Paused xvic snapshot operations.</summary>
internal interface IVic20NativeSnapshotRuntime
{
    /// <summary>Install drive preconditions before invoking the stock reader.</summary>
    void PrepareSnapshot(uint driveNoneMask);

    /// <summary>
    /// 2026-11-27, ac-vic20-native-board-rom. Export live system ROM only if
    /// the pinned reader loaded the optional VIC20ROM module.
    /// </summary>
    Vic20NativeSnapshotState ReadSnapshotBoard(bool includesRom);
}
