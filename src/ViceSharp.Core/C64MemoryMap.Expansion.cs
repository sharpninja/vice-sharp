using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

internal sealed partial class C64MemoryMap
{
    private MemoryExpansion? _memoryExpansion;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-board-map.
    /// Install the stock decoder and its selected backing after the ordinary PLA and CIA state.
    /// </summary>
    internal void RestoreNativeMemoryExpansion(C64NativeMemoryExpansion? saved) =>
        InstallNativeMemoryExpansion(saved is null ? null : new MemoryExpansion(saved));

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Validate and own all backing before the restore starts.</summary>
    internal Action PrepareNativeMemoryExpansion(C64NativeMemoryExpansion? saved)
    {
        var prepared = saved is null ? null : new MemoryExpansion(saved);
        return () => InstallNativeMemoryExpansion(prepared);
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Publish the validated mapping at the saved CPU boundary.</summary>
    private void InstallNativeMemoryExpansion(MemoryExpansion? expansion)
    {
        if (_memoryExpansion?.Kind == C64MemoryExpansionKind.C64_256K)
            _vicBank = _vicPhi1Bank = _requestedVicBank;
        _memoryExpansion = expansion;
        if (expansion?.Kind == C64MemoryExpansionKind.C64_256K)
            _vicBank = _vicPhi1Bank = 0;
        if (_packedFetchEnabled && _cpuPcReader is { } readPc)
            _packedFetchWindow = TranslatePackedFetchWindow(readPc());
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Plus60K's alternate high RAM bypasses the stock FF00 DMA handler.</summary>
    internal bool AllowsFf00Dma => _memoryExpansion?.DisablesFf00Dma != true;

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Capture backing memory and live registers independently of runtime checkpoints.</summary>
    internal Action CaptureMemoryExpansionRollback()
    {
        var saved = _memoryExpansion?.Capture();
        return () => _memoryExpansion = saved is null ? null : new MemoryExpansion(saved);
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Read the selected CPU RAM after the PLA chooses RAM.</summary>
    private byte ReadCpuRam(ushort address) =>
        _memoryExpansion is { } expansion && expansion.CpuOffset(address) is >= 0 and var offset
            ? expansion.Ram[offset] : _ram[address];

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Write under the ROM to the same CPU-selected RAM backing.</summary>
    private void StoreCpuRam(ushort address, byte value)
    {
        if (_memoryExpansion is { } expansion && expansion.CpuOffset(address) is >= 0 and var offset)
            expansion.Ram[offset] = value;
        else
            _ram[address] = value;
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Resolve the active physical VIC-II bank for the requested phase.</summary>
    private byte ReadVicRam(ushort address, bool phi1)
    {
        if (_memoryExpansion is { } expansion)
        {
            int offset = phi1 ? expansion.VideoPhi1Base : expansion.VideoPhi2Base;
            if (offset >= 0 && offset + address < expansion.Ram.Length)
                return expansion.Ram[offset + address];
        }
        return _ram[address];
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. Route the resolved C64 GLUE bank to the active memory board.</summary>
    private void ApplyEffectiveVicBank(int bank)
    {
        if (_memoryExpansion is { Kind: C64MemoryExpansionKind.C64_256K } expansion)
        {
            expansion.SelectCiaBank(bank);
            bank = 0;
        }
        _vicBank = _vicPhi1Bank = bank;
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-board-map. The board's live RAM banks and register decoder.</summary>
    private sealed class MemoryExpansion
    {
        private readonly ushort _ioBase;
        private readonly byte[] _pia;
        private readonly byte[] _segments;
        private byte _register;
        private byte _ciaBank;
        private byte _videoBank;
        private byte _lowBank;
        private byte _highBank;
        private bool _writeProtected;

        internal C64MemoryExpansionKind Kind { get; }
        internal byte[] Ram { get; }
        internal int VideoPhi1Base { get; private set; }
        internal int VideoPhi2Base { get; private set; }

        internal MemoryExpansion(C64NativeMemoryExpansion saved)
        {
            bool valid = !saved.Ram.IsDefault && (saved.Kind switch
            {
                C64MemoryExpansionKind.C64_256K => saved.Ram.Length == 0x40000
                    && saved.IoBase is 0xDE00 or 0xDE80 or 0xDF00 or 0xDF80
                    && !saved.PiaRegisters.IsDefault && saved.PiaRegisters.Length == 6
                    && !saved.CpuSegments.IsDefault && saved.CpuSegments.Length == 4
                    && saved.CpuSegments.All(segment => segment <= 15) && saved.CiaBank <= 3,
                C64MemoryExpansionKind.Plus60K => saved.Ram.Length == 0xF000
                    && saved.IoBase is 0xD040 or 0xD100 && saved.Register <= 1,
                C64MemoryExpansionKind.Plus256K => saved.Ram.Length == 0x40000 && saved.IoBase == 0xD100
                    && saved.LowBank <= 3 && saved.HighBank <= 3 && saved.VideoBank <= 3,
                _ => false
            });
            if (!valid || !ValidVideoBase(saved.VideoPhi1Base) || !ValidVideoBase(saved.VideoPhi2Base))
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    "The C64 memory expansion does not fit the live board mapping.");
            Kind = saved.Kind;
            _ioBase = saved.IoBase;
            _register = saved.Register;
            _ciaBank = saved.CiaBank;
            _videoBank = saved.VideoBank;
            _lowBank = saved.LowBank;
            _highBank = saved.HighBank;
            _writeProtected = saved.WriteProtected;
            VideoPhi1Base = saved.VideoPhi1Base;
            VideoPhi2Base = saved.VideoPhi2Base;
            _pia = saved.PiaRegisters.IsDefault ? [] : saved.PiaRegisters.ToArray();
            _segments = saved.CpuSegments.IsDefault ? [] : saved.CpuSegments.ToArray();
            Ram = saved.Ram.ToArray();

            bool ValidVideoBase(int offset) => offset == -1 || (saved.Kind switch
            {
                C64MemoryExpansionKind.C64_256K => offset is >= 0 and < 0x40000 && (offset & 0x3FFF) == 0,
                C64MemoryExpansionKind.Plus256K => offset is >= 0 and < 0x40000 && (offset & 0xFFFF) == 0,
                _ => false
            });
        }

        internal C64NativeMemoryExpansion Capture() => new(Kind, _ioBase, _register, _ciaBank, _videoBank,
            _lowBank, _highBank, _writeProtected, VideoPhi1Base, VideoPhi2Base,
            ImmutableArray.Create(_pia), ImmutableArray.Create(_segments), ImmutableArray.Create(Ram));

        internal int CpuOffset(ushort address) => Kind switch
        {
            C64MemoryExpansionKind.C64_256K => (_segments[address >> 14] << 14) | (address & 0x3FFF),
            C64MemoryExpansionKind.Plus60K when _register == 1 && address >= 0x1000 => address - 0x1000,
            C64MemoryExpansionKind.Plus256K => ((address < 0x1000 ? _lowBank : _highBank) << 16) | address,
            _ => -1
        };

        internal bool Decodes(ushort address) => Kind switch
        {
            C64MemoryExpansionKind.C64_256K => (address & 0xFF80) == _ioBase,
            C64MemoryExpansionKind.Plus60K when _ioBase == 0xD040 => address is >= 0xD040 and <= 0xD0FF,
            _ => address is >= 0xD100 and <= 0xD1FF
        };

        internal bool BlocksVicMirror(ushort address) => Kind != C64MemoryExpansionKind.C64_256K
            && address >= (_ioBase == 0xD040 ? 0xD040 : 0xD100) && address < 0xD400;

        internal bool DisablesFf00Dma => Kind == C64MemoryExpansionKind.Plus60K && _register == 1;

        internal byte ReadRegister(ushort address, bool peek)
        {
            if (Kind != C64MemoryExpansionKind.C64_256K)
                return peek ? (byte)(Kind == C64MemoryExpansionKind.Plus60K ? _register << 7 : _register) : (byte)0xFF;
            return (address & 3) switch
            {
                0 => _pia[(_pia[2] & 4) != 0 ? 1 : 0],
                1 => _pia[2],
                2 => _pia[(_pia[5] & 4) != 0 ? 4 : 3],
                _ => _pia[5]
            };
        }

        internal void WriteRegister(ushort address, byte value)
        {
            switch (Kind)
            {
                case C64MemoryExpansionKind.C64_256K:
                    WritePia(address & 3, value);
                    break;
                case C64MemoryExpansionKind.Plus60K:
                    _register = (byte)(value >> 7);
                    break;
                case C64MemoryExpansionKind.Plus256K when !_writeProtected:
                    _register = value;
                    _lowBank = (byte)(value & 3);
                    _highBank = (byte)(value >> 6);
                    _writeProtected = (value & 0x10) != 0;
                    byte videoBank = (byte)((value >> 2) & 3);
                    if (videoBank != _videoBank)
                        VideoPhi1Base = VideoPhi2Base = videoBank << 16;
                    _videoBank = videoBank;
                    break;
            }
        }

        internal void SelectCiaBank(int bank)
        {
            _ciaBank = (byte)bank;
            VideoPhi1Base = VideoPhi2Base = (((_pia[4] & 0xC0) >> 4) + bank) << 14;
        }

        internal void ResetRegisters()
        {
            _register = _videoBank = _lowBank = _highBank = 0;
            _writeProtected = false;
            if (Kind == C64MemoryExpansionKind.C64_256K)
            {
                new byte[] { 0, 0xDC, 4, 0, 0xFE, 4 }.CopyTo(_pia, 0);
                new byte[] { 12, 13, 14, 15 }.CopyTo(_segments, 0);
                SelectCiaBank(0);
            }
            else if (Kind == C64MemoryExpansionKind.Plus256K)
                VideoPhi1Base = VideoPhi2Base = 0;
        }

        private void WritePia(int register, byte value)
        {
            int bankPair = register & 2;
            int direction = bankPair == 0 ? 0 : 3;
            int data = direction + 1;
            int control = direction + 2;
            if ((register & 1) != 0)
                _pia[control] = (byte)(value & 0x3F);
            else if ((_pia[control] & 4) == 0)
                _pia[direction] = value;
            else if (_pia[data] != value)
            {
                byte old = _pia[data];
                _pia[data] = value;
                _segments[bankPair] = (byte)(value & 15);
                _segments[bankPair + 1] = (byte)(value >> 4);
                if (bankPair == 2 && ((old ^ value) & 0xC0) != 0)
                    SelectCiaBank(_ciaBank);
            }
        }
    }
}
