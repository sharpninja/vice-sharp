using ViceSharp.Abstractions;

namespace ViceSharp.Core;

internal sealed partial class C64MemoryMap
{
    // supersnapshot.c and c64cartsystem.h, pinned at cc67418c.
    private const int SuperSnapshot16K = 1;
    private const int SuperSnapshotRam = 2;
    private const int SuperSnapshotUltimax = 3;
    private int _ss5Mode = SuperSnapshot16K;
    private int _ss5CartridgeBank;
    private bool _ss5RegisterDisabled;
    private bool _ss5ExportEnabled;
    private byte[]? _ss5ExportRam;

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Check the board-owned cartridge.</summary>
    private bool HasBoardSuperSnapshot =>
        _attachedCartridgeMappingMode == CartridgeMappingMode.SuperSnapshotV5 && _cartPortPinSource is null;

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Follow the active Super Snapshot GAME and EXROM output.</summary>
    private bool IsSuperSnapshotUltimax => HasBoardSuperSnapshot && _ss5Mode == SuperSnapshotUltimax;

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Apply the native ROML PLA selection.</summary>
    private bool IsSuperSnapshotRomLowSelected =>
        HasBoardSuperSnapshot &&
        (_ss5Mode == SuperSnapshotUltimax || (_ss5Mode != SuperSnapshotRam && _pla.Loram && _pla.Hiram));

    /// <summary>2026-11-26, FR-SNP-003. Save the register, mapping pins and export RAM.</summary>
    internal readonly record struct SuperSnapshotState(int Bank, int Mode, bool Disabled, bool ExportEnabled, byte[]? Ram);

    /// <summary>2026-11-26, FR-SNP-003. Copy the Super Snapshot image for in-process replay.</summary>
    private SuperSnapshotState CaptureSuperSnapshot() =>
        new(_ss5CartridgeBank, _ss5Mode, _ss5RegisterDisabled, _ss5ExportEnabled, _ss5ExportRam?.ToArray());

    /// <summary>2026-11-26, FR-SNP-003. Restore a card image without retaining its mutable array.</summary>
    private void RestoreSuperSnapshot(SuperSnapshotState state)
    {
        _ss5CartridgeBank = state.Bank;
        _ss5Mode = state.Mode;
        _ss5RegisterDisabled = state.Disabled;
        _ss5ExportEnabled = state.ExportEnabled;
        _ss5ExportRam = state.Ram?.ToArray();
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Use config_setup's initial IO1 value on attach.</summary>
    private void ConfigureSuperSnapshotOnAttach(bool attached)
    {
        _ss5CartridgeBank = 0;
        _ss5Mode = SuperSnapshot16K;
        _ss5RegisterDisabled = false;
        _ss5ExportEnabled = false;
        _ss5ExportRam = attached ? new byte[CartridgeBankSize] : null;
        PowerUpSuperSnapshotRam();
    }

    /// <summary>2026-11-26, FR-SNP-003. Apply supersnapshot.c ramparam for the default bank.</summary>
    private void PowerUpSuperSnapshotRam()
    {
        if (_ss5ExportRam is not { } bytes)
            return;
        for (var offset = 0; offset < bytes.Length; offset++)
        {
            var valueInvert = ((offset + 1) / 2 & 1) != 0 ? 0xFF : 0;
            var pageInvert = (offset & 0x100) != 0 ? 0xFF : 0;
            bytes[offset] = (byte)(0xFF ^ valueInvert ^ pageInvert);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Apply the native IO1 control
    /// register for a four-bank image, including disable precedence and RAM export.
    /// </summary>
    private bool TryStoreSuperSnapshotBankRegister(ushort address, byte value)
    {
        if (!HasBoardSuperSnapshot || address is < CartridgeIo1Start or > CartridgeIo1End)
            return false;
        if (_ss5RegisterDisabled)
            return true;

        _ss5CartridgeBank = ((value >> 2) & 1) | ((value >> 3) & 2);
        _ss5Mode = (value ^ 3) & 3;
        _ss5RegisterDisabled = (value & 8) != 0;
        _ss5ExportEnabled = (value & 2) == 0;
        RebuildReadPageTable();
        return true;
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Read the IO1 ROM mirror without changing mode.</summary>
    private byte ReadSuperSnapshotIo(ushort address, bool peek) =>
        !peek && _ss5RegisterDisabled
            ? _vic.LastReadPhi1
            : _cartridgeImage![SuperSnapshotRomOffset + 0x1E00 + (address & 0xFF)];

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Compute the active ROML image offset.</summary>
    private int SuperSnapshotRomOffset => _ss5CartridgeBank * CartridgeBankSize * 2;

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Read the selected ROML or ROMH window.</summary>
    private bool TryReadSuperSnapshot(ushort address, out byte value)
    {
        value = 0;
        if (IsSuperSnapshotRomLowSelected && address is >= CartridgeRomLowStart and <= CartridgeRomLowEnd)
        {
            var offset = address - CartridgeRomLowStart;
            value = _ss5ExportEnabled
                ? _ss5ExportRam![offset]
                : _ss5RegisterDisabled ? (byte)0 : _cartridgeImage![SuperSnapshotRomOffset + offset];
            return true;
        }
        if ((IsSuperSnapshotUltimax && address >= CartridgeUltimaxRomHighStart) ||
            (_ss5Mode == SuperSnapshot16K && _pla.Hiram &&
                address is >= CartridgeStandardRomHighStart and <= CartridgeStandardRomHighEnd))
        {
            value = _cartridgeImage![SuperSnapshotRomOffset + CartridgeBankSize + (address & 0x1FFF)];
            return true;
        }
        return false;
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Detect the unstored Ultimax CPU ranges.</summary>
    private bool IsSuperSnapshotUltimaxHole(ushort address) =>
        IsSuperSnapshotUltimax && address is (>= 0x1000 and < 0x8000) or (>= 0xA000 and < 0xD000);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Route the Ultimax ROML store to export
    /// RAM without changing C64 RAM under the window.
    /// </summary>
    private bool TryStoreSuperSnapshotMemory(ushort address, byte value)
    {
        if (!IsSuperSnapshotUltimax)
            return false;
        if (address is >= CartridgeRomLowStart and <= CartridgeRomLowEnd)
        {
            if (_ss5ExportEnabled)
                _ss5ExportRam![address - CartridgeRomLowStart] = value;
            return true;
        }
        return address >= CartridgeUltimaxRomHighStart || IsSuperSnapshotUltimaxHole(address);
    }
}
