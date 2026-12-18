using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Snapshot-specific operations on the leased C64SC runtime.</summary>
internal interface IC64NativeSnapshotRuntime
{
    /// <summary>Apply the VIC-II model and disabled drive units before calling the native snapshot reader.</summary>
    /// <param name="viciiModel">The saved native VIC-II model identifier.</param>
    /// <param name="driveNoneMask">One bit per disabled unit, starting with drive 8.</param>
    void PrepareSnapshot(int viciiModel, uint driveNoneMask);

    /// <summary>Copy the C64-specific continuation state after a successful native snapshot load.</summary>
    C64NativeSnapshotDevices ReadSnapshotDevices();

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-board-rom. Detach the three live stock ROM images.</summary>
    NativeBoardRomImages ReadSnapshotRom() =>
        throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
            "The C64SC runtime cannot export the restored system ROMs.");
}
