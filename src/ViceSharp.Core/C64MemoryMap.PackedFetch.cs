using System.Runtime.InteropServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Core;

internal sealed partial class C64MemoryMap
{
    private bool _packedFetchEnabled;
    private PackedFetchWindow? _packedFetchWindow;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. The native translated
    /// bank and its exclusive opcode limit. The window reserves four source bytes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct PackedFetchWindow(ushort Start, ushort Limit, byte Bank, int Offset = 0)
    {
        /// <summary>2026-11-26, ac-05. Check the currently cached starts.</summary>
        internal bool Contains(ushort pc) => pc >= Start && pc < Limit;
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003. Save the policy and cached board translation
    /// by bank identity so a fresh C64 can resolve it to its own memory.
    /// </summary>
    internal readonly record struct PackedFetchImage(bool Enabled, PackedFetchWindow? Window);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Attach the C64 stock fetch
    /// provider to the shared bus without performing a translation.
    /// </summary>
    internal void ConnectPackedInstructionFetch(BasicBus bus)
    {
        _packedFetchEnabled = true;
        bus.ConnectPackedInstructionReader(this, CanCapturePackedFetch, CapturePackedFetch, JumpPackedFetch);
    }

    /// <summary>2026-11-26, FR-SNP-003. Capture the bank window without rebasing it at PC.</summary>
    internal PackedFetchImage CapturePackedFetchImage() => new(_packedFetchEnabled, _packedFetchWindow);

    /// <summary>2026-11-26, FR-SNP-003. Check the target policy before overwriting memory.</summary>
    internal bool HasPackedFetchPolicy(PackedFetchImage saved) => saved.Enabled == _packedFetchEnabled;

    /// <summary>2026-11-26, FR-SNP-003. Restore the cache after the PLA and PC are in place.</summary>
    internal void RestorePackedFetchImage(PackedFetchImage saved) => _packedFetchWindow = saved.Window;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Map a JUMP outside the
    /// previous range, or force a new translation for reset or import.
    /// </summary>
    private void JumpPackedFetch(ushort address, bool forceRefresh)
    {
        if (forceRefresh || !CanCapturePackedFetch(address))
            _packedFetchWindow = TranslatePackedFetchWindow(address);
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Follow the saved native bank limits.</summary>
    private bool CanCapturePackedFetch(ushort address) => _packedFetchWindow?.Contains(address) == true;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Reproduce the plain C64 limits
    /// in c64memlimit.c and c64memsc.c and the Super Snapshot V5 ROML translator.
    /// 2026-11-28, ac-c64-cartridge-packed-banks. Keep the C64GS built-in banks
    /// and use the generic Ultimax fallback instead of suppressing all attached cartridge windows.
    /// </summary>
    private PackedFetchWindow TranslatePackedFetchWindow(ushort address)
    {
        // 2026-11-27, ac-c64-native-memhacks-board-map. Pinned c64memlimit.c
        // disables direct fetches for both 256K devices and retains low RAM for +60K.
        if (_memoryExpansion is { } expansion)
            return expansion.Kind == Snapshots.C64MemoryExpansionKind.Plus60K && address is >= 2 and < 0x0FFD
                ? new(2, 0x0FFD, (byte)PageKind.Ram) : default;

        if (IsSuperSnapshotRomLowSelected && address is >= CartridgeRomLowStart and <= CartridgeRomLowEnd)
            return new(CartridgeRomLowStart, 0x9FFD,
                (byte)(_ss5ExportEnabled ? PageKind.SuperSnapshotExportRam : PageKind.SuperSnapshotRomLow),
                _ss5ExportEnabled ? 0 : SuperSnapshotRomOffset);

        if (address <= 1 || _cartPortPinSource is not null)
            return default;

        if (_attachedCartridgeMappingMode == CartridgeMappingMode.Ultimax && _cartridgeImage is { } ultimax)
            return TranslateUltimaxPackedFetch(address, ultimax.Length);

        bool gameSystem = _attachedCartridgeMappingMode == CartridgeMappingMode.GameSystem;
        if (!gameSystem && (_cartridgeImage is not null || _defaultCartridgeMappingMode == CartridgeMappingMode.Ultimax))
            return default;

        var first = address >> 12;
        var last = first;
        var bank = PackedPageKind(first, gameSystem);
        if (bank is PageKind.Io or PageKind.CartOrRam)
            return default;
        while (first > 0 && PackedPageKind(first - 1, gameSystem) == bank)
            first--;
        while (last < 15 && PackedPageKind(last + 1, gameSystem) == bank)
            last++;
        return new((ushort)Math.Max(2, first << 12), (ushort)(((last + 1) << 12) - 3), (byte)bank);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. RAM beneath page zero shares the raw backing.
    /// 2026-11-28, ac-c64-cartridge-packed-banks. Use the C64GS 8 KiB limit table.
    /// The KERNAL has a built-in direct base while selected ROML and the HIRAM BASIC range use mapped reads.
    /// </summary>
    private PageKind PackedPageKind(int page, bool gameSystem)
    {
        if (gameSystem)
        {
            switch (page)
            {
                case 0x8 or 0x9:
                    return _pla.BasicRomVisible ? PageKind.CartOrRam : PageKind.Ram;
                case 0xa or 0xb:
                    return _pla.Hiram ? PageKind.CartOrRam : PageKind.Ram;
                case 0xe or 0xf:
                    return _pla.KernalRomVisible ? PageKind.KernalRom : PageKind.Ram;
            }
        }

        return _readPageTable[page] is PageKind.Pla0 ? PageKind.Ram : _readPageTable[page];
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-cartridge-packed-banks.
    /// Follow mem_limit_max_init for board RAM and generic_mmu_translate for ROML and both ROMH aliases.
    /// </summary>
    private PackedFetchWindow TranslateUltimaxPackedFetch(ushort address, int imageLength)
    {
        ushort ramEnd = _defaultCartridgeMappingMode == CartridgeMappingMode.Ultimax ? (ushort)0x0800 : (ushort)0x1000;
        if (address < ramEnd)
            return new(2, (ushort)(ramEnd - 3), (byte)PageKind.Ram);

        int romHighOffset = imageLength - CartridgeBankSize;
        return address switch
        {
            >= 0xe000 => new(0xe000, 0xfffd, (byte)PageKind.UltimaxRom, romHighOffset),
            >= 0xa000 and < 0xc000 => new(0xa000, 0xbffd, (byte)PageKind.UltimaxRom, romHighOffset),
            >= 0x8000 and < 0xa000 when romHighOffset != 0 => new(0x8000, 0x9ffd, (byte)PageKind.UltimaxRom),
            _ => default
        };
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Read the translated backing directly,
    /// with the patched KERNAL fetch image when installed.
    /// 2026-11-28, ac-c64-cartridge-packed-banks. Resolve generic Ultimax aliases to the same ROMH bytes.
    /// </summary>
    private uint CapturePackedFetch(ushort address)
    {
        if (_packedFetchWindow is not { } window || !window.Contains(address))
            throw new InvalidOperationException("The selected C64 packed instruction bank is unavailable.");

        var bytes = (PageKind)window.Bank switch
        {
            PageKind.Ram => _ram.AsSpan(address),
            PageKind.BasicRom => _basicRom.AsSpan(address - BasicStart),
            PageKind.KernalRom => (_kernalFetchRom ?? _kernalRom).AsSpan(address - KernalStart),
            PageKind.CharRom => _charRom.AsSpan(address - CharStart),
            PageKind.SuperSnapshotRomLow => _cartridgeImage.AsSpan(window.Offset + address - window.Start),
            PageKind.SuperSnapshotExportRam => _ss5ExportRam.AsSpan(address - window.Start),
            PageKind.UltimaxRom => _cartridgeImage.AsSpan(window.Offset + address - window.Start),
            _ => throw new InvalidOperationException("The cached C64 bank cannot supply a direct instruction.")
        };
        return System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes) & 0xFFFFFF;
    }
}
