using System.Buffers.Binary;
using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Core.Input;
using ViceSharp.Core.Snapshots;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.VicIi;

namespace ViceSharp.Core;

/// <summary>
/// CPU-visible C64 memory map with PLA-controlled ROM and I/O banking.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed partial class C64MemoryMap : IMemory, IKeyboardMatrix, IMachineKeyboardInput, IKeyboardInputMapSelection, IMachineJoystickInput, ICartridgePort, IFixedRomImage
{
    private const int CartridgeBankSize = 0x2000;
    private const int GameSystemCartridgeSize = CartridgeBankSize * 64;
    private const ushort CartridgeRomLowStart = 0x8000;
    private const ushort CartridgeRomLowEnd = 0x9FFF;
    private const ushort CartridgeStandardRomHighStart = 0xA000;
    private const ushort CartridgeStandardRomHighEnd = 0xBFFF;
    private const ushort CartridgeUltimaxRomHighStart = 0xE000;
    private const ushort CartridgeIo1Start = 0xDE00;
    private const ushort CartridgeIo1End = 0xDEFF;

    private const ushort BasicStart = 0xA000;
    private const ushort KernalStart = 0xE000;
    private const ushort CharStart = 0xD000;
    private const ushort IoStart = 0xD000;
    private const ushort IoEnd = 0xDFFF;
    private const ushort VicScreenControl2 = 0xD016;
    private const ushort ColorRamStart = 0xD800;
    private const ushort ColorRamEnd = 0xDBFF;

    // PERF-MEM-001: precomputed 16-entry (one per 4KB page) read dispatch table.
    // Rebuilt whenever PLA banking state changes (CPU writes $0001) or cartridge
    // is attached/ejected. Eliminates 5 if-branches + PLA property reads (~3 bit-ANDs)
    // from the hot Read() path (~80,000 calls per PAL frame).
    private enum PageKind : byte
    {
        Ram = 0,
        Pla0 = 1,     // page 0: $0000-$0001 -> PLA, $0002-$0FFF -> RAM
        BasicRom = 2,  // $A000-$BFFF when BasicRomVisible && no cart override
        KernalRom = 3, // $E000-$FFFF when KernalRomVisible && no cart override
        Io = 4,        // $D000-$DFFF when CHAREN && (LORAM||HIRAM)
        CharRom = 5,   // $D000-$DFFF when !CHAREN && (LORAM||HIRAM)
        CartOrRam = 6, // page may be overridden by attached cartridge: use slow path
        SuperSnapshotRomLow = 7,
        SuperSnapshotExportRam = 8,
        // 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-cartridge-packed-banks.
        // Translated generic Ultimax ROM; mapped reads still use their own PLA rules.
        UltimaxRom = 9,
    }

    private readonly PageKind[] _readPageTable = new PageKind[16];

    private readonly byte[] _ram = new byte[0x10000];
    private readonly byte[] _colorRam = new byte[0x0400];
    private readonly byte[] _basicRom = new byte[0x2000];
    private readonly byte[] _kernalRom = new byte[0x2000];
    private byte[]? _kernalFetchRom;
    private Action<byte[]>? _patchKernalFetchRom;
    private readonly byte[] _charRom = new byte[0x1000];

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. The board's attached virtual IEC trap.</summary>
    internal KernalSerialTrap? SerialTrap { get; set; }

    /// <summary>2026-11-27, ac-c64-native-fsdrive-filename. The board owns FSDRIVE state even with traps disabled.</summary>
    internal VirtualDriveServer? SerialDrive { get; set; }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Restore the physical color RAM independently of PLA banking.</summary>
    internal void InjectSnapshotColorRam(ReadOnlySpan<byte> bytes) => bytes.CopyTo(_colorRam);

    private readonly Mos6569 _vic;
    // 2026-11-25, FR-VIC-010 ac-01/ac-02. On each supported board, the
    // PHI1 pointer/S1 slot also identifies the matching PHI2 S0/S2 slot.
    private static readonly sbyte[] PalSpriteFetchSlots =
        CreateSpriteFetchSlots(Mos6569.PalCyclesPerLine, [57, 59, 61, 0, 2, 4, 6, 8]);
    private static readonly sbyte[] OldNtscSpriteFetchSlots =
        CreateSpriteFetchSlots(Mos6569.NtscOldCyclesPerLine, [58, 60, 62, 0, 2, 4, 6, 8]);
    private static readonly sbyte[] NtscSpriteFetchSlots =
        CreateSpriteFetchSlots(Mos6569.NtscCyclesPerLine, [58, 60, 62, 64, 1, 3, 5, 7]);
    private readonly sbyte[]? _spriteFetchSlots;
    private Sid6581 _sid;
    private readonly Mos6526 _cia1;
    private readonly Mos6526? _cia2;
    private readonly Mos906114 _pla;
    private readonly byte _processorPortInputMask;
    private readonly C64KeyboardMatrix _keyboard;
    private readonly System.Threading.Lock _inputSync = new();
    private readonly Dictionary<byte, int> _keyboardKeyPressCounts = new();
    private readonly HashSet<string> _keyboardHostKeys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> _keyboardHostKeyCodes = new(StringComparer.Ordinal);
    private readonly C64JoystickPort _joystickPort1;
    private readonly C64JoystickPort _joystickPort2;
    private Action<int, byte, bool>? _joystickRecorder;
    private Action<int, int, int>? _mouseRecorder;
    private Action<int, byte, byte>? _potRecorder;
    private Action<bool>? _restoreRecorder;
    private Action<string, bool>? _keyRecorder;
    private Action<byte, bool>? _matrixRecorder;
    private Action<bool, byte[]?, int>? _cartridgeRecorder;
    private IAddressSpace? _cartridgeIo2;
    private Datasette? _datasette;
    /// <summary>2026-11-27, ac-c64-native-empty-datasette-motor-stop. The source clock for C64 motor input.</summary>
    private Func<ulong>? _cassetteSourceClock;
    /// <summary>2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. The read alarm can deliver the motor cutoff.</summary>
    private Func<bool>? _cassetteReadAlarmPending;
    private bool _potOverride;
    private byte _potX;
    private byte _potY;
    private int _mouseX;
    private int _mouseY;
    private bool _mouseMode;
    private readonly bool _keyboardEnabled;
    private readonly byte _cia2PortAInputMask;
    private readonly bool _cia2Connected;
    private readonly CartridgeMappingMode _defaultCartridgeMappingMode;
    private readonly Func<ushort>? _cpuPcReader;
    private IKeyboardInputMap _keyboardMap;
    private byte[]? _cartridgeImage;
    private CartridgeMappingMode? _attachedCartridgeMappingMode;
    private int _gameSystemCartridgeBank;

    // Magic Desk (CRT type 19) state. _magicDeskCartridgeBank selects the
    // active 8K ROML bank (bits 0-6 of the latest $DE00 write).
    // _magicDeskDisabled mirrors bit 7 of the latest $DE00 write: when
    // high the cartridge releases its ROML mapping (EXROM goes high) and
    // $8000-$9FFF reads fall through to RAM/BASIC.
    private int _magicDeskCartridgeBank;
    private bool _magicDeskDisabled;

    // Ocean (CRT type 5) state. Same ROML-only bank selection as Magic
    // Desk but without a disable bit; the register stores bits 0-5 of
    // the latest $DE00 write as the active bank index.
    private int _oceanCartridgeBank;

    // Final Cartridge III (CRT type 60) state. 16K banks (ROML+ROMH) and a
    // hide bit. Bank register lives at $DFFF: bits 0-1 select bank, bit 7
    // hides the cartridge so $8000-$BFFF reads fall through to RAM/BASIC.
    private int _fc3CartridgeBank;
    private bool _fc3Hidden;
    private const ushort Fc3BankRegisterAddress = 0xDFFF;

    // Action Replay V4/V5 (CRT type 1) state. 32K image, 4 banks of 8K
    // (ROML only). Bank reg at $DE00: bits 0-3 = bank mod 4, bit 7 = hide.
    private int _arCartridgeBank;
    private bool _arHidden;

    // EasyFlash (CRT type 32) state. Up to 1024K image, banked 8K ROML.
    // Bank reg at $DE00 (bits 0-5 mod bank-count). Flash writes deferred.
    private int _easyFlashCartridgeBank;

    // RR-Net (CRT type 25) state. 64K image = 4 banks of 16K (ROML+ROMH).
    // Bank reg at $DE00: bits 0-3 = bank mod 4, bit 7 = hide. The $DE00-
    // $DE0F Ethernet register window is stubbed.
    private int _rrNetCartridgeBank;
    private bool _rrNetHidden;
    // PLAN-VICEPARITY-001 audit M6 RESOLUTION: audit claimed VICE boots both
    // banks at base 0 (vicii.c:354-355), but the lockstep oracle REFUTES
    // changing this seed: with _vicBank = 0 the CPU stream diverges from
    // native x64sc within 200 cycles (LockstepValidationTests), because bank 0
    // enables the managed char-ROM window at VIC $1000-$1FFF while VICE's
    // pre-CIA2 init leaves chargen matching unconfigured and fetches raw RAM.
    // The 3/0 seed is observationally equivalent to native at boot (the C64
    // RAM init pattern repeats every $4000, so base $C000 and base $0000
    // fetch identical bytes) and the KERNAL programs the real bank via $DD00
    // (both fields then track it symmetrically, :163-164) before the display
    // is enabled. Verified by First10000/100000CyclesMatch plus the bit-exact
    // boot-frame oracle test.
    private int _vicBank = 3;
    private int _vicPhi1Bank;
    // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-glue-bank-alarm.
    // CIA2's requested bank and both phase banks can differ while an alarm is armed.
    private byte _vicGlueKind;
    private int _requestedVicBank;
    private int _oldVicBank;
    private bool _vicBankAlarmArmed;
    private long? _vicBankAlarmClock;
    private Func<ulong>? _vicBankSourceClock;
    private byte _lastCpuBusValue = 0xFF;
    private bool _loadingRoms;
    private IBusEndpoint? _cartPortPinSource;

    /// <summary>
    /// The stream attached by C64 machine composition before its first power-up.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    internal C64StartupRandom? StartupRandom { get; private set; }

    /// <summary>
    /// The board's native floating-pin state, driven by the shared stream.
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06.
    /// </summary>
    internal C64ProcessorPortCharge? ProcessorPortCharge { get; private set; }

    /// <summary>
    /// Bind the stream after map construction and before the machine's first reset.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Map construction prepares
    /// the base pattern and mappings without advancing the live board stream.
    /// </summary>
    /// <param name="startupRandom">The initialized board stream.</param>
    /// <param name="clock">The CPU source clock before the bus transfer closes.</param>
    /// <param name="sx64">Whether pins 3 through 5 also float on this board.</param>
    internal void ConnectStartupRandom(C64StartupRandom startupRandom, Func<ulong> clock, bool sx64)
    {
        StartupRandom = startupRandom;
        ProcessorPortCharge = new C64ProcessorPortCharge(startupRandom, clock, sx64);
        _pla.UsesBoardPortCharge = true;
    }

    public C64MemoryMap(
        Mos6569 vic,
        Sid6581 sid,
        Mos6526 cia1,
        Mos6526? cia2,
        Mos906114 pla,
        bool keyboardEnabled = true,
        IKeyboardInputMap? keyboardMap = null,
        byte cia2PortAInputMask = 0x7F,
        bool cia2Connected = true,
        CartridgeMappingMode defaultCartridgeMappingMode = CartridgeMappingMode.Auto,
        Func<ushort>? cpuPcReader = null,
        IInterruptLine? nmiLine = null,
        byte processorPortInputMask = 0xDF)
    {
        _vic = vic;
        _spriteFetchSlots = vic.CyclesPerLine switch
        {
            Mos6569.PalCyclesPerLine => PalSpriteFetchSlots,
            Mos6569.NtscOldCyclesPerLine => OldNtscSpriteFetchSlots,
            Mos6569.NtscCyclesPerLine => NtscSpriteFetchSlots,
            _ => null
        };
        _sid = sid;
        _cia1 = cia1;
        _cia2 = cia2Connected
            ? cia2 ?? throw new ArgumentNullException(nameof(cia2))
            : null;
        _pla = pla;
        _processorPortInputMask = processorPortInputMask;
        _keyboardEnabled = keyboardEnabled;
        _cia2PortAInputMask = cia2PortAInputMask;
        _cia2Connected = cia2Connected;
        _defaultCartridgeMappingMode = defaultCartridgeMappingMode;
        _cpuPcReader = cpuPcReader;
        _keyboard = new C64KeyboardMatrix();
        // FIX-XKBDNMI-001: wire RESTORE to the shared NMI open-drain line.
        _keyboard.ConnectNmiLine(nmiLine);
        _keyboardMap = keyboardMap ?? C64HostKeyboardMapper.DefaultFallbackMap;
        _joystickPort1 = new C64JoystickPort();
        _joystickPort2 = new C64JoystickPort();

        _cia1.PortAInput = ReadCia1PortA;
        _cia1.PortBInput = ReadCia1PortB;
        _cia1.PortAOutputChanged = value => _keyboard.SetRowMask(value);
        _cia1.PortBOutputChanged = value => _keyboard.SetColumnMask(value);
        if (_cia2Connected)
        {
            _cia2!.PortAInput = ReadCia2PortA;
            _cia2.PortAExternalInputMask = 0xC0;
            _cia2.PortAOutputPublished = PublishVicBankFromCia2;
        }

        _vic.VideoMemoryReader = ReadVideoMemory;
        _vic.Phi1MemoryReader = ReadVicPhi1OpenBus;
        _vic.CompletePhi2Memory = _spriteFetchSlots is null ? null : CompleteVicPhi2;
        // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-09: char-ROM address predicate for
        // the 6569 RAM-to-char-ROM g-fetch latch (VICE is_char_rom,
        // viciisc/vicii-fetch.c:184-188): the $1000-$1FFF window resolves to
        // character ROM in VIC banks 0 and 2.
        _vic.CharRomAddressProbe = IsVicPhi1CharRomAddress;

        Reset();
        // Note: RebuildReadPageTable() is called inside Reset(). The board
        // processor-port state is applied there, so the table is rebuilt with
        // the C64 power-up PLA inputs during machine.Reset().
    }

    public DeviceId Id => new DeviceId(0x0101);
    public string Name => "C64 Memory Map";

    public Span<byte> Span => _ram;

    public IKeyboardInputMap KeyboardMap => _keyboardMap;

    public CartridgeMappingMode DefaultMappingMode => _defaultCartridgeMappingMode;

    public CartridgeMappingMode? AttachedMappingMode => _attachedCartridgeMappingMode;

    public bool ShouldDeferCpuAbsoluteStore(ushort address) => address == VicScreenControl2;

    public bool ShouldDelayCpuFetchAfterWrite(ushort address) => address == VicScreenControl2;

    public bool IsCartridgeAttached => _cartridgeImage is not null;

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Initialize both RAM regions before resetting the board's mappings.
    /// </summary>
    public void Reset()
    {
        PowerUpMemory();
        ResetBoard();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Restore the power-on RAM patterns before the JAM clock resets the board.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Draw the VSP masks
    /// on every power request. Refill main and color RAM at a new source clock.
    /// </summary>
    internal void PowerUpMemory(ulong sourceClock = 6)
    {
        var fill = StartupRandom?.BeginPowerUp(sourceClock) ?? true;
        PowerUpSuperSnapshotRam();
        if (!fill)
            return;

        InitializeRam();
        Array.Fill(_colorRam, (byte)0x0E);
    }

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Reset the board's mutable controls while retaining both RAM regions.
    /// </summary>
    internal void WarmReset() => ResetBoard();

    private void ResetBoard()
    {
        _keyboard.Reset();
        _keyboardKeyPressCounts.Clear();
        _keyboardHostKeys.Clear();
        _keyboardHostKeyCodes.Clear();
        _joystickPort1.Reset();
        _joystickPort2.Reset();
        // 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-06. Both latches and active
        // pin charge clear at reset. Board pull-ups select the ROM map.
        _pla.Reset();
        ProcessorPortCharge?.Reset();
        // audit M6 RESOLUTION: keep the 3/0 boot seed; see the field comment.
        // Changing it to 0/0 breaks CPU lockstep vs native x64sc.
        _vicBank = 3;
        _vicPhi1Bank = 0;
        _requestedVicBank = _oldVicBank = 0;
        _vicBankAlarmArmed = false;
        _vicBankAlarmClock = null;
        // 2026-11-27, ac-c64-native-memhacks-board-map. Reset selectors and
        // decoded registers without replacing the installed expansion RAM.
        _memoryExpansion?.ResetRegisters();
        if (_memoryExpansion?.Kind == C64MemoryExpansionKind.C64_256K)
            _vicBank = _vicPhi1Bank = 0;
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.GameSystem)
            _gameSystemCartridgeBank = 0;
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.MagicDesk)
        {
            _magicDeskCartridgeBank = 0;
            _magicDeskDisabled = false;
        }
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.Ocean)
            _oceanCartridgeBank = 0;
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.FinalCartridgeIII)
        {
            _fc3CartridgeBank = 0;
            _fc3Hidden = false;
        }
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.ActionReplay)
        {
            _arCartridgeBank = 0;
            _arHidden = false;
        }
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.EasyFlash)
            _easyFlashCartridgeBank = 0;
        if (_attachedCartridgeMappingMode == CartridgeMappingMode.RRNet)
        {
            _rrNetCartridgeBank = 0;
            _rrNetHidden = false;
        }

        // PERF-MEM-001: Rebuild page table after applying the board-owned
        // processor-port reset state so PLA banking starts in the C64 power-up map.
        RebuildReadPageTable();
    }

    /// <summary>
    /// Fill main RAM with the x64sc base pattern and the attached stream's bit flips.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Only power-up invokes this fill.
    /// </summary>
    private void InitializeRam()
    {
        for (var address = 0; address < _ram.Length; address++)
        {
            var value = (((address + 2) / 4) & 1) != 0 ? 0xFF : 0x00;
            if (((address / 0x4000) & 1) != 0)
            {
                value ^= 0xFF;
            }

            _ram[address] = (byte)value;
        }
        StartupRandom?.ApplyRamBitFlips(_ram);
    }

    public void BeginRomLoad()
    {
        _loadingRoms = true;
    }

    public void EndRomLoad()
    {
        _loadingRoms = false;
        RefreshKernalFetchRom();
    }

    public void LoadBasicRom(ReadOnlySpan<byte> data)
    {
        if (data.Length != _basicRom.Length)
            throw new ArgumentException("Invalid BASIC ROM size.", nameof(data));

        data.CopyTo(_basicRom);
    }

    public void LoadKernalRom(ReadOnlySpan<byte> data)
    {
        if (data.Length != _kernalRom.Length)
            throw new ArgumentException("Invalid KERNAL ROM size.", nameof(data));

        data.CopyTo(_kernalRom);
        RefreshKernalFetchRom();
    }

    /// <summary>
    /// Install the machine's ROM patches in its separate KERNAL instruction view.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    internal void ConnectKernalFetchPatches(Action<byte[]> patch)
    {
        _patchKernalFetchRom = patch;
        RefreshKernalFetchRom();
    }

    /// <summary>
    /// Rebuild the shadow from the newly loaded original KERNAL before checking signatures.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    private void RefreshKernalFetchRom()
    {
        if (_patchKernalFetchRom is not { } patch)
            return;
        var fetchRom = _kernalFetchRom ??= new byte[_kernalRom.Length];
        _kernalRom.CopyTo(fetchRom, 0);
        patch(fetchRom);
    }

    /// <summary>
    /// Read the mapped instruction bank. VICE selects the trap ROM by the
    /// instruction start, while mapped data reads keep using the original KERNAL.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    internal byte ReadInstruction(ushort instructionAddress, ushort address) =>
        _kernalFetchRom is { } rom && address >= KernalStart && AllowsRomTrap(instructionAddress)
            ? LatchCpuBusValue(rom[address - KernalStart])
            : Read(address);

    public void LoadCharacterRom(ReadOnlySpan<byte> data)
    {
        if (data.Length != _charRom.Length)
            throw new ArgumentException("Invalid character ROM size.", nameof(data));

        data.CopyTo(_charRom);
    }

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-board-rom. Save the live ROM arrays for an in-process rollback.</summary>
    internal NativeBoardRomImages CaptureNativeRomImages() =>
        new(ImmutableArray.CreateRange(_kernalRom), ImmutableArray.CreateRange(_basicRom), ImmutableArray.CreateRange(_charRom));

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-board-rom. Replace the visible ROMs and rebuild the board's trap view.</summary>
    internal void RestoreNativeRomImages(NativeBoardRomImages? images)
    {
        if (images is null)
            return;
        LoadKernalRom(images.Kernal.AsSpan());
        LoadBasicRom(images.Basic.AsSpan());
        LoadCharacterRom(images.Character.AsSpan());
    }

    public byte Read(ushort address)
    {
        // PERF-MEM-001: precomputed page table eliminates 5 if-branches + PLA property
        // reads from the hot path. Table is rebuilt on PLA state change or cart attach/eject.
        return _readPageTable[address >> 12] switch
        {
            PageKind.Ram => LatchCpuBusValue(ReadCpuRam(address)),
            PageKind.Pla0 => address <= 0x0001
                ? LatchCpuBusValue(address == 0x0001 ? ReadVisibleProcessorPort(discharge: true) : _pla.Read(address))
                : LatchCpuBusValue(ReadCpuRam(address)),
            PageKind.BasicRom => LatchCpuBusValue(_basicRom[address - BasicStart]),
            PageKind.KernalRom => LatchCpuBusValue(_kernalRom[address - KernalStart]),
            PageKind.Io => LatchCpuBusValue(ReadIo(address, peek: false)),
            PageKind.CharRom => LatchCpuBusValue(_charRom[address - CharStart]),
            _ /* CartOrRam */ => ReadWithCartridgeCheck(address),
        };
    }

    // PERF-MEM-001: slow path used only when a cartridge is attached and the address
    // falls in a page that may be overridden by the cart image. Identical to the
    // original read logic for cart-affected pages.
    private byte ReadWithCartridgeCheck(ushort address)
    {
        if (TryReadCartridge(address, out var cartridgeValue))
            return LatchCpuBusValue(cartridgeValue);
        if (IsSuperSnapshotUltimaxHole(address))
            return LatchCpuBusValue(_vic.LastReadPhi1);

        if (address is >= BasicStart and < 0xC000 && _pla.BasicRomVisible)
            return LatchCpuBusValue(_basicRom[address - BasicStart]);

        if (address >= KernalStart && _pla.KernalRomVisible)
            return LatchCpuBusValue(_kernalRom[address - KernalStart]);

        if (address is >= IoStart and <= IoEnd)
        {
            if (IsIoVisible)
                return LatchCpuBusValue(ReadIo(address, peek: false));

            if (IsCpuCharRomVisible)
                return LatchCpuBusValue(_charRom[address - CharStart]);
        }

        return LatchCpuBusValue(ReadCpuRam(address));
    }

    // PERF-MEM-001: Rebuild the 16-entry page table from current PLA + cart state.
    // Called on constructor, PLA writes ($0000/$0001), and cart attach/eject.
    // Cost is tiny (~20 array writes) and happens rarely (only when banking changes).
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Refresh the stock fetch
    /// window on the same board changes that resynchronize the memory mapping.
    /// </summary>
    private void RebuildReadPageTable(bool refreshPackedFetch = true)
    {
        // Default all pages to RAM.
        for (int i = 0; i < 16; i++)
            _readPageTable[i] = PageKind.Ram;

        // Page 0 ($0000-$0FFF): $0000-$0001 are PLA processor port.
        _readPageTable[0x0] = PageKind.Pla0;

        bool hasCart = _cartridgeImage is not null;

        if (hasCart)
        {
            // Cartridge may intercept $8000-$9FFF, $A000-$BFFF, and/or $E000-$FFFF.
            // Mark affected pages as CartOrRam (slow path) rather than pre-routing
            // to ROM, because cart takes priority over ROM.
            _readPageTable[0x8] = PageKind.CartOrRam;
            _readPageTable[0x9] = PageKind.CartOrRam;
            _readPageTable[0xA] = PageKind.CartOrRam;
            _readPageTable[0xB] = PageKind.CartOrRam;
            _readPageTable[0xE] = PageKind.CartOrRam;
            _readPageTable[0xF] = PageKind.CartOrRam;
            if (IsSuperSnapshotUltimax)
            {
                Array.Fill(_readPageTable, PageKind.CartOrRam, 1, 7);
                _readPageTable[0xC] = PageKind.CartOrRam;
            }
        }
        else
        {
            // No cartridge: pure PLA-based mapping.
            if (_pla.BasicRomVisible)
            {
                _readPageTable[0xA] = PageKind.BasicRom;
                _readPageTable[0xB] = PageKind.BasicRom;
            }

            if (_pla.KernalRomVisible)
            {
                _readPageTable[0xE] = PageKind.KernalRom;
                _readPageTable[0xF] = PageKind.KernalRom;
            }
        }

        // $D000-$DFFF: I/O, CharROM, or RAM depending on CHAREN + LORAM/HIRAM.
        if (IsIoVisible)
            _readPageTable[0xD] = PageKind.Io;
        else if (IsCpuCharRomVisible)
            _readPageTable[0xD] = PageKind.CharRom;
        // else: already set to Ram
        if (refreshPackedFetch && _packedFetchWindow is not null && _cpuPcReader is { } readPc)
            _packedFetchWindow = TranslatePackedFetchWindow(readPc());
    }

    public byte Peek(ushort address)
    {
        if (address == 0x0000)
            return _pla.Peek(address);

        if (address == 0x0001)
            return ReadVisibleProcessorPort(discharge: false);

        if (TryReadCartridge(address, out var cartridgeValue))
            return cartridgeValue;
        if (IsSuperSnapshotUltimaxHole(address))
            return _vic.LastReadPhi1;

        if (address is >= BasicStart and < 0xC000 && _pla.BasicRomVisible)
            return _basicRom[address - BasicStart];

        if (address is >= KernalStart && _pla.KernalRomVisible)
            return _kernalRom[address - KernalStart];

        if (address is >= IoStart and <= IoEnd)
        {
            if (IsIoVisible)
                return ReadIo(address, peek: true);

            if (IsCpuCharRomVisible)
                return _charRom[address - CharStart];
        }

        return ReadCpuRam(address);
    }

    /// <summary>
    /// Writes a CPU byte to the current memory map.
    /// </summary>
    /// <param name="address">CPU address.</param>
    /// <param name="value">CPU data byte.</param>
    /// <remarks>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-07. Pinned VICE c64memsc.c
    /// zero_store puts the preceding VIC-II PHI1 byte in RAM under
    /// $0000/$0001 and the CPU data byte in the addressed port latch.
    /// </remarks>
    public void Write(ushort address, byte value)
    {
        _lastCpuBusValue = value;

        if (_loadingRoms)
        {
            if (address is >= BasicStart and < 0xC000)
            {
                _basicRom[address - BasicStart] = value;
                return;
            }

            if (address is >= KernalStart and <= 0xFFFF)
            {
                _kernalRom[address - KernalStart] = value;
                return;
            }

            if (address is >= CharStart and <= IoEnd)
            {
                _charRom[address - CharStart] = value;
                return;
            }
        }

        if (address <= 0x0001)
        {
            StoreCpuRam(address, _vic.LastReadPhi1);
            var oldMotorPin = CassetteMotorPinDrivenHigh;
            var portChanged = (address == 0 ? _pla.DataDirection : _pla.DataRegister) != value;
            ProcessorPortCharge?.OnWrite(address, value, _pla.DataDirection, _pla.DataRegister);
            _pla.Write(address, value);
            ApplyCassetteMotorEdge(oldMotorPin);
            // 2026-11-28, ac-native-tape-record-write-pin. Pinned c64pla.c
            // publishes only changes to the effective write pin, including DDR.
            if (_datasette is { } tape && _cassetteSourceClock is { } sourceClock)
                tape.PublishWritePin(((~_pla.DataDirection | _pla.DataRegister) & 8) != 0, sourceClock());
            // VICE zero_store calls mem_pla_config_changed only when the written latch changes.
            RebuildReadPageTable(refreshPackedFetch: portChanged);
            return;
        }

        if (TryStoreSuperSnapshotMemory(address, value))
            return;

        if (address is >= IoStart and <= IoEnd && IsIoVisible)
        {
            WriteIo(address, value);
            return;
        }

        // VICE c64meminit.c: colorram_store is hooked only when
        // c64meminit_io_config[config]==1 (configs 5,6,7 and cart mirrors).
        // Config 4 (CHAREN, !HIRAM, !LORAM; $01=$24/$34) leaves $D000-$DFFF
        // as ram_store (mem_ram[addr]=value). Do not divert $D800 to color RAM
        // when I/O is banked out.
        StoreCpuRam(address, value);
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-ADDRESS-001 ac-host-map. Follow the active PLA
    /// decode for DMA reads, except that the 6510's two port addresses read RAM.
    /// </summary>
    /// <param name="address">Host DMA address.</param>
    /// <returns>The mapped DMA byte.</returns>
    internal byte ReadDma(ushort address) => address <= 1 ? ReadCpuRam(address) : Read(address);

    /// <summary>
    /// 2026-11-26, FR-REU1764-ADDRESS-001 ac-host-map. Store through the board's
    /// DMA view without driving the processor port or invoking CPU write modifiers.
    /// </summary>
    /// <param name="address">Host DMA address.</param>
    /// <param name="value">Byte driven by the DMA master.</param>
    internal void WriteDma(ushort address, byte value)
    {
        if (address <= 1)
            StoreCpuRam(address, value);
        else
            Write(address, value);
    }

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-composition. Route visible IO2 through the expansion selected by the board.</summary>
    /// <param name="device">The board's optional IO2 device.</param>
    internal void ConnectCartridgeIo2(IAddressSpace device) => _cartridgeIo2 = device;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Retrieve the REC slot and its board-owned checkpoint state.</summary>
    internal C64Reu1764Port? Reu1764Port => _cartridgeIo2 as C64Reu1764Port;

    public bool HandlesAddress(ushort address) => true;

    public void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode)
    {
        InstallCartridge(image, mappingMode);
        _cartridgeRecorder?.Invoke(true, _cartridgeImage, (int)_attachedCartridgeMappingMode!.Value);
    }

    public void EjectCartridge()
    {
        ClearCartridge();
        _cartridgeRecorder?.Invoke(false, null, 0);
    }

    /// <summary>
    /// Puts a captured image back without recording an edge. Public attach
    /// and eject notify an open recording after the image changes.
    /// </summary>
    internal void RestoreCartridgeImage(byte[]? image, CartridgeMappingMode? mappingMode)
    {
        if (image is null || mappingMode is null)
            ClearCartridge();
        else
            InstallCartridge(image, mappingMode.Value);
    }

    internal void CaptureCartridgeImage(out byte[]? image, out CartridgeMappingMode? mappingMode)
    {
        image = _cartridgeImage is null ? null : (byte[])_cartridgeImage.Clone();
        mappingMode = _attachedCartridgeMappingMode;
    }

    internal void AttachCartridgeRecorder(Action<bool, byte[]?, int>? recorder)
    {
        _cartridgeRecorder = recorder;
    }

    private void InstallCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode)
    {
        if (mappingMode == CartridgeMappingMode.Ocean && HasCrtSignature(image.Span))
            image = DecodeOceanCrt(image.Span);

        var resolvedMappingMode = ResolveMappingMode(image.Length, mappingMode);
        ValidateCartridgeImageLength(image.Length, resolvedMappingMode);

        _cartridgeImage = image.ToArray();
        _attachedCartridgeMappingMode = resolvedMappingMode;
        _gameSystemCartridgeBank = 0;
        _magicDeskCartridgeBank = 0;
        _magicDeskDisabled = false;
        _oceanCartridgeBank = 0;
        _fc3CartridgeBank = 0;
        _fc3Hidden = false;
        _arCartridgeBank = 0;
        _arHidden = false;
        _easyFlashCartridgeBank = 0;
        ConfigureSuperSnapshotOnAttach(resolvedMappingMode == CartridgeMappingMode.SuperSnapshotV5);
        _rrNetCartridgeBank = 0;
        _rrNetHidden = false;
        RebuildReadPageTable();
    }

    private void ClearCartridge()
    {
        _cartridgeImage = null;
        _attachedCartridgeMappingMode = null;
        _gameSystemCartridgeBank = 0;
        _magicDeskCartridgeBank = 0;
        _magicDeskDisabled = false;
        _oceanCartridgeBank = 0;
        _fc3CartridgeBank = 0;
        _fc3Hidden = false;
        _arCartridgeBank = 0;
        _arHidden = false;
        _easyFlashCartridgeBank = 0;
        ConfigureSuperSnapshotOnAttach(attached: false);
        _rrNetCartridgeBank = 0;
        _rrNetHidden = false;
        RebuildReadPageTable();
    }

    /// <summary>
    /// Bind a cart-port InterSystemBus endpoint. When set + a cartridge image
    /// is attached, the active mapping mode is derived from the live GAME +
    /// EXROM pin state on the bus instead of the static
    /// AttachedMappingMode. Pass null to revert to static mapping.
    ///
    /// Pin -> mode table (matches the real C64 PLA decode):
    ///   GAME=1 EXROM=1  no cart (image hidden until pins assert)
    ///   GAME=1 EXROM=0  Standard 8K
    ///   GAME=0 EXROM=0  Standard 16K
    ///   GAME=0 EXROM=1  Ultimax
    /// </summary>
    public void SetCartPortPinSource(IBusEndpoint? endpoint)
    {
        _cartPortPinSource = endpoint;
        RebuildReadPageTable(); // PERF-MEM-001: GAME/EXROM pin state may affect cart mapping
    }

    /// <summary>
    /// Tell the CPU whether its current address can contain a VICE ROM trap opcode.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// c64memsc.c admits HIRAM configurations in the KERNAL window except Ultimax.
    /// </summary>
    /// <param name="address">Address of the fetched opcode.</param>
    /// <returns>Whether to dispatch to the ROM trap handler.</returns>
    internal bool AllowsRomTrap(ushort address)
    {
        if (address < KernalStart || !_pla.Hiram)
            return false;

        return _cartPortPinSource is { } pins
            ? pins.ReadLine(CartPortInterSystemBus.Game) || !pins.ReadLine(CartPortInterSystemBus.ExRom)
            : _attachedCartridgeMappingMode != CartridgeMappingMode.Ultimax && !IsSuperSnapshotUltimax;
    }

    private CartridgeMappingMode? ResolveActiveMappingMode()
    {
        if (_cartridgeImage is null) return null;
        if (_cartPortPinSource is null) return _attachedCartridgeMappingMode;

        var game = _cartPortPinSource.ReadLine(CartPortInterSystemBus.Game);
        var exrom = _cartPortPinSource.ReadLine(CartPortInterSystemBus.ExRom);
        return (game, exrom) switch
        {
            (true, true) => null,
            (true, false) => CartridgeMappingMode.Standard8K,
            (false, false) => CartridgeMappingMode.Standard16K,
            (false, true) => CartridgeMappingMode.Ultimax,
        };
    }

    public void SetKey(byte keyCode, bool pressed)
    {
        if (!_keyboardEnabled)
            return;

        bool changed;
        lock (_inputSync)
        {
            // VICE keyboard_event_record stores the matrix after the host
            // edge. This public matrix write is the same edge when the bit
            // changes. A release also drops host names that still own the
            // bit, so a later snapshot cannot press that name again.
            changed = _keyboard.IsKeyDown(keyCode) != pressed;
            if (!changed)
                return;

            _keyboard.SetKey(keyCode, pressed);
            if (pressed)
            {
                _keyboardKeyPressCounts.TryGetValue(keyCode, out var count);
                if (count < 1)
                    _keyboardKeyPressCounts[keyCode] = 1;
            }
            else
            {
                _keyboardKeyPressCounts.Remove(keyCode);
                ReleaseHostKeysOwning(keyCode);
            }
        }

        if (changed)
            _matrixRecorder?.Invoke(keyCode, pressed);
    }

    public bool SetKeyState(string key, bool pressed)
        => SetKeyState(key, pressed, commit: null);

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume commits the resolved keyboard change.</summary>
    public bool SetKeyState(string key, bool pressed, CommitMachineInput? commit)
    {
        if (!_keyboardEnabled)
            return false;

        var changed = false;
        while (true)
        {
            IKeyboardInputMap map;
            lock (_inputSync)
                map = _keyboardMap;

            // Resolving a host key must not hold the lock shared with CIA matrix reads.
            var mapped = map.TryResolve(key, out var keyCodes);
            lock (_inputSync)
            {
                if (!ReferenceEquals(map, _keyboardMap))
                    continue;
                if (!mapped)
                    return false;

                // VICE records each host key edge, even when another host key
                // still holds the same matrix bit down. Identical levels are no-ops.
                bool Apply()
                {
                    if (_keyboardHostKeys.Contains(key) == pressed)
                        return true;

                    if (pressed)
                        RememberHostKey(key, keyCodes);
                    else
                        ForgetHostKey(key);

                    changed = true;
                    foreach (var keyCode in keyCodes)
                        ApplyMatrixKeyState(keyCode, pressed);

                    return true;
                }

                if (!(commit is null ? Apply() : commit(Apply)))
                    return false;

                break;
            }
        }

        if (changed)
            _keyRecorder?.Invoke(key, pressed);

        return true;
    }

    /// <inheritdoc />
    public bool SetRestoreState(bool pressed)
        => SetRestoreState(pressed, commit: null);

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume guards the RESTORE line transition.</summary>
    public bool SetRestoreState(bool pressed, CommitMachineInput? commit)
    {
        if (!_keyboardEnabled)
            return false;

        // RESTORE is a hardware NMI wired directly to the CPU, not a key-matrix key.
        // Route straight to the dedicated RESTORE/NMI trigger on the matrix, never
        // through SetKeyState / the keymap. VICE records EVENT_KEYBOARD_RESTORE
        // for that edge (keyboard.c restore_alarm_triggered) and replays it with
        // machine_set_restore_key.
        var changed = false;
        lock (_inputSync)
        {
            bool Apply()
            {
                changed = _keyboard.IsRestorePressed != pressed;
                _keyboard.SetRestore(pressed);
                return true;
            }

            if (!(commit is null ? Apply() : commit(Apply)))
                return false;
        }

        if (changed)
            _restoreRecorder?.Invoke(pressed);

        return true;
    }

    /// <summary>
    /// Bind the C2N datasette after construction. The memory map is built
    /// before the datasette exists. VICE c64pla.c reads the sense line and
    /// drives the motor from this port.
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Stamp motor writes with the CPU bus clock.
    /// </summary>
    internal void ConnectDatasette(Datasette? datasette, Func<ulong> sourceClock, Func<bool> readAlarmPending)
    {
        _datasette = datasette;
        _cassetteSourceClock = sourceClock;
        _cassetteReadAlarmPending = readAlarmPending;
    }

    /// <summary>The C2N bound to this map. Null when the tape port is disconnected.</summary>
    internal Datasette? Datasette => _datasette;

    /// <summary>
    /// FR-SID-005. The running SID model switch replaces the chip the CPU
    /// bus reads and writes. The previous instance stays in the registry
    /// history only.
    /// </summary>
    internal void ReplaceAudioChip(Sid6581 sid)
    {
        ArgumentNullException.ThrowIfNull(sid);
        _sid = sid;
    }

    /// <inheritdoc />
    public bool TryPeekRom(ushort address, out byte value)
    {
        if (address >= 0xE000)
        {
            value = _kernalRom[address - 0xE000];
            return true;
        }

        if (address is >= 0xA000 and <= 0xBFFF)
        {
            value = _basicRom[address - 0xA000];
            return true;
        }

        if (address is >= 0xD000 and <= 0xDFFF)
        {
            value = _charRom[address - 0xD000];
            return true;
        }

        value = 0;
        return false;
    }

    /// <summary>
    /// FR-INP-003. Port 1 pot bytes are what $D419/$D41A return.
    /// </summary>
    public void SetPotState(int port, byte x, byte y)
    {
        if (port != 1)
            return;

        _potOverride = true;
        _potX = x;
        _potY = y;
        _potRecorder?.Invoke(port, x, y);
    }

    /// <summary>
    /// FR-INP-003. Host pointer deltas accumulate. The pot byte is the
    /// 1351 cyclic code VICE uses: (position &amp; 0x7f) + 0x40.
    /// </summary>
    public void ApplyMouseDelta(int port, int deltaX, int deltaY)
    {
        if (port != 1)
            return;

        if (!_mouseMode)
        {
            _mouseX = 0;
            _mouseY = 0;
            _mouseMode = true;
            _potOverride = true;
        }

        _mouseX += deltaX;
        _mouseY += deltaY;
        _potX = MousePot(_mouseX);
        _potY = MousePot(_mouseY);
        _mouseRecorder?.Invoke(port, deltaX, deltaY);
    }

    private static byte MousePot(int position) => (byte)((position & 0x7F) + 0x40);

    /// <summary>
    /// FR-INP-003. Left is the joystick fire button. Right is joystick UP.
    /// Both are active low on the CIA port.
    /// </summary>
    public void SetMouseButtons(int port, bool left, bool right)
    {
        var joystick = port switch
        {
            1 => _joystickPort1,
            2 => _joystickPort2,
            _ => null
        };
        if (joystick is null)
            return;

        var state = joystick.State;
        state = left
            ? state | C64JoystickPort.JoystickButtons.Fire
            : state & ~C64JoystickPort.JoystickButtons.Fire;
        state = right
            ? state | C64JoystickPort.JoystickButtons.Up
            : state & ~C64JoystickPort.JoystickButtons.Up;
        lock (_inputSync)
            joystick.State = state;

        // Left is fire and right is up. VICE puts those bits on the joyport
        // value, and the joystick latch records EVENT_JOYSTICK_VALUE.
        var latched = joystick.State;
        var direction = (byte)((byte)latched & 0x0F);
        var fire = (latched & C64JoystickPort.JoystickButtons.Fire) != C64JoystickPort.JoystickButtons.None;
        _joystickRecorder?.Invoke(port, direction, fire);
    }

    public bool SetJoystickState(int controlPort, byte directionMask, bool fireButton)
        => SetJoystickState(controlPort, directionMask, fireButton, commit: null);

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume guards the joystick latch change.</summary>
    public bool SetJoystickState(int controlPort, byte directionMask, bool fireButton, CommitMachineInput? commit)
    {
        var port = controlPort switch
        {
            1 => _joystickPort1,
            2 => _joystickPort2,
            _ => null
        };

        if (port is null)
            return false;

        var pressed = (C64JoystickPort.JoystickButtons)(directionMask & 0x0F);
        if (fireButton)
            pressed |= C64JoystickPort.JoystickButtons.Fire;

        bool Apply()
        {
            port.State = pressed;
            return true;
        }

        lock (_inputSync)
        {
            if (!(commit is null ? Apply() : commit(Apply)))
                return false;
        }

        _joystickRecorder?.Invoke(controlPort, directionMask, fireButton);
        return true;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, a joystick change is an input
    /// event. VICE records EVENT_JOYSTICK_VALUE from the latch handler.
    /// </summary>
    internal void AttachJoystickRecorder(Action<int, byte, bool>? recorder)
    {
        _joystickRecorder = recorder;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, a mouse move is an input
    /// event stamped at the current clock. VICE vice-event.h has no
    /// EVENT_MOUSE. write_mouse_common_snapshot keeps the position only
    /// inside a snapshot, so a move after that snapshot is missing on
    /// playback. The joystick latch records EVENT_JOYSTICK_VALUE the same
    /// way: the change is an input at the current clock.
    /// </summary>
    internal void AttachMouseRecorder(Action<int, int, int>? recorder)
    {
        _mouseRecorder = recorder;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, an absolute pot write is an
    /// input event stamped at the current clock. The snapshot already holds
    /// pots that were set before the first key.
    /// </summary>
    internal void AttachPotRecorder(Action<int, byte, byte>? recorder)
    {
        _potRecorder = recorder;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, a RESTORE edge is an input
    /// event stamped at the current clock. VICE event_record writes
    /// EVENT_KEYBOARD_RESTORE with the pressed value, and
    /// keyboard_restore_event_playback calls machine_set_restore_key.
    /// A RESTORE line held before the first recorded key stays in the
    /// keyboard snapshot instead of the event list.
    /// </summary>
    internal void AttachRestoreRecorder(Action<bool>? recorder)
    {
        _restoreRecorder = recorder;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, a host key change is an input
    /// event. VICE keyboard.c keyboard_event_record stores
    /// EVENT_KEYBOARD_MATRIX after keyboard_alarm_handler applies the host
    /// key. Playback of that event must not record itself
    /// (event_playback_active returns before another record).
    /// </summary>
    /// <summary>
    /// Copies the matrix codes the current map assigns to a host name.
    /// A replay applies these codes instead of resolving the name again.
    /// </summary>
    internal bool TryCopyHostKeyCodes(string key, out byte[] codes)
    {
        lock (_inputSync)
        {
            if (string.IsNullOrEmpty(key) || !_keyboardMap.TryResolve(key, out var resolved) || resolved.Count == 0)
            {
                codes = Array.Empty<byte>();
                return false;
            }

            codes = new byte[resolved.Count];
            for (var i = 0; i < resolved.Count; i++)
                codes[i] = resolved[i];

            return true;
        }
    }

    internal bool IsHostKeyHeld(string key)
    {
        lock (_inputSync)
            return _keyboardHostKeys.Contains(key);
    }

    /// <summary>
    /// Applies a recorded host key by the matrix codes captured with it.
    /// The destination keyboard map is not consulted. VICE playback writes
    /// the recorded matrix row and column.
    /// </summary>
    internal void ApplyRecordedKeyCodes(string hostName, ReadOnlySpan<byte> codes, bool pressed)
    {
        if (!_keyboardEnabled)
            return;

        lock (_inputSync)
        {
            if (!string.IsNullOrEmpty(hostName))
            {
                // Same guard as SetKeyState. A repeated level must not
                // increment the matrix owner count a second time.
                if (_keyboardHostKeys.Contains(hostName) == pressed)
                    return;

                if (pressed)
                    RememberHostKey(hostName, codes.ToArray());
                else
                    ForgetHostKey(hostName);
            }

            foreach (var code in codes)
                ApplyMatrixKeyState(code, pressed);
        }
    }

    internal void AttachKeyRecorder(Action<string, bool>? recorder)
    {
        _keyRecorder = recorder;
    }

    /// <summary>
    /// FR-SNP-003. While a recording is open, a public matrix write is an
    /// input event. VICE records EVENT_KEYBOARD_MATRIX for that matrix.
    /// </summary>
    internal void AttachMatrixRecorder(Action<byte, bool>? recorder)
    {
        _matrixRecorder = recorder;
    }

    public void SelectKeyboardMap(IKeyboardInputMap keyboardMap)
    {
        ArgumentNullException.ThrowIfNull(keyboardMap);

        lock (_inputSync)
        {
            _keyboardMap = keyboardMap;
            _keyboardKeyPressCounts.Clear();
            _keyboardHostKeys.Clear();
            _keyboardHostKeyCodes.Clear();
            _keyboard.ClearKeys();
        }
    }

    public bool IsRestorePressed
    {
        get
        {
            lock (_inputSync)
                return _keyboard.IsRestorePressed;
        }
    }

    public bool IsStopPressed
    {
        get
        {
            lock (_inputSync)
                return _keyboard.IsStopPressed;
        }
    }

    public bool IsShiftCbmPressed
    {
        get
        {
            lock (_inputSync)
                return _keyboard.IsShiftCbmPressed;
        }
    }

    public bool KeyboardEnabled => _keyboardEnabled;

    /// <summary>
    /// FR-SNP-003. Copies the keyboard matrix. Keys held before the first
    /// recorded event are not in the event list. VICE snapshots keyarr.
    /// </summary>
    internal byte[] CaptureKeyboardRows(out bool restorePressed)
    {
        lock (_inputSync)
            return _keyboard.CaptureRows(out restorePressed);
    }

    /// <summary>
    /// FR-SNP-003. Copies each matrix owner count. A raw matrix press plus
    /// a host name is two owners. The row image alone keeps only the bit.
    /// </summary>
    internal (byte KeyCode, int Count)[] CaptureKeyboardPressCounts()
    {
        lock (_inputSync)
        {
            var counts = new (byte KeyCode, int Count)[_keyboardKeyPressCounts.Count];
            var index = 0;
            foreach (var pair in _keyboardKeyPressCounts)
                counts[index++] = (pair.Key, pair.Value);

            return counts;
        }
    }

    /// <summary>
    /// FR-SNP-003. Copies the host key names that are down. The matrix bit
    /// alone cannot tell one owner from two when LeftShift and F2 share a
    /// column. VICE keyarr stays down until every host key that set it is
    /// released. Restoring these names rebuilds that contributor count.
    /// </summary>
    internal readonly record struct CartridgeBankState(
        int GameSystemBank,
        int MagicDeskBank,
        bool MagicDeskDisabled,
        int OceanBank,
        int Fc3Bank,
        bool Fc3Hidden,
        int ActionReplayBank,
        bool ActionReplayHidden,
        int EasyFlashBank,
        SuperSnapshotState SuperSnapshot,
        int RrNetBank,
        bool RrNetHidden);

    /// <summary>
    /// FR-SNP-003. Copies the cartridge bank registers. VICE ocean.c saves
    /// currbank in CARTOCEAN. A later write of peeked I/O must not replace it.
    /// </summary>
    internal CartridgeBankState CaptureCartridgeBanks()
    {
        lock (_inputSync)
        {
            return new CartridgeBankState(
                _gameSystemCartridgeBank,
                _magicDeskCartridgeBank,
                _magicDeskDisabled,
                _oceanCartridgeBank,
                _fc3CartridgeBank,
                _fc3Hidden,
                _arCartridgeBank,
                _arHidden,
                _easyFlashCartridgeBank,
                CaptureSuperSnapshot(),
                _rrNetCartridgeBank,
                _rrNetHidden);
        }
    }

    /// <summary>Writes captured cartridge bank registers back onto this machine.</summary>
    internal void RestoreCartridgeBanks(CartridgeBankState state)
    {
        lock (_inputSync)
        {
            _gameSystemCartridgeBank = state.GameSystemBank;
            _magicDeskCartridgeBank = state.MagicDeskBank;
            _magicDeskDisabled = state.MagicDeskDisabled;
            _oceanCartridgeBank = state.OceanBank;
            _fc3CartridgeBank = state.Fc3Bank;
            _fc3Hidden = state.Fc3Hidden;
            _arCartridgeBank = state.ActionReplayBank;
            _arHidden = state.ActionReplayHidden;
            _easyFlashCartridgeBank = state.EasyFlashBank;
            RestoreSuperSnapshot(state.SuperSnapshot);
            _rrNetCartridgeBank = state.RrNetBank;
            _rrNetHidden = state.RrNetHidden;
            RebuildReadPageTable();
        }
    }

    internal (string Name, byte[] Codes)[] CaptureKeyboardHostKeyCodes()
    {
        lock (_inputSync)
        {
            var result = new (string Name, byte[] Codes)[_keyboardHostKeys.Count];
            var index = 0;
            foreach (var name in _keyboardHostKeys)
            {
                _keyboardHostKeyCodes.TryGetValue(name, out var codes);
                result[index++] = (name, codes ?? Array.Empty<byte>());
            }

            return result;
        }
    }

    internal string[] CaptureKeyboardHostKeys()
    {
        lock (_inputSync)
        {
            var keys = new string[_keyboardHostKeys.Count];
            _keyboardHostKeys.CopyTo(keys);
            return keys;
        }
    }

    /// <summary>
    /// FR-SNP-003. Copies both control ports. A button held before the
    /// first recorded key is not in the event list. VICE snapshots
    /// joystick_value for each port.
    /// 2026-11-27, ac-c64-native-joyport-selectors. Capture selections with the inputs under the same lock.
    /// </summary>
    internal C64DigitalPortSelection CaptureJoysticks(out byte port1, out byte port2)
    {
        lock (_inputSync)
        {
            port1 = (byte)_joystickPort1.State;
            port2 = (byte)_joystickPort2.State;
            return new(_joystickPort1.IsConnected, _joystickPort2.IsConnected);
        }
    }

    /// <summary>Writes captured control-port buttons back onto this machine.
    /// 2026-11-27, ac-c64-native-joyport-selectors. Apply both connections independently, when supplied.
    /// </summary>
    internal void RestoreJoysticks(byte port1, byte port2, C64DigitalPortSelection? selection = null)
    {
        lock (_inputSync)
        {
            RestoreJoystick(_joystickPort1, port1, selection?.Port1Connected);
            RestoreJoystick(_joystickPort2, port2, selection?.Port2Connected);
        }
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order.
    /// Apply the saved digital state and optional device selection for one native reader stage.
    /// </summary>
    internal void RestoreNativeJoystick(bool firstPort, byte buttons, bool? connected)
    {
        lock (_inputSync)
            RestoreJoystick(firstPort ? _joystickPort1 : _joystickPort2, buttons, connected);
    }

    /// <summary>2026-11-28, ac-native-c64-managed-restore-order. Restore a digital port while holding the input lock.</summary>
    private static void RestoreJoystick(C64JoystickPort port, byte buttons, bool? connected)
    {
        port.State = (C64JoystickPort.JoystickButtons)buttons;
        if (connected.HasValue)
            port.IsConnected = connected.Value;
    }

    /// <summary>
    /// FR-SNP-003. Copies the port-1 mouse position and POT bytes.
    /// A move before the first recorded key is not in the event list.
    /// VICE write_mouse_common_snapshot saves the latest mouse position.
    /// $D419/$D41A read these bytes while the pot override is on.
    /// </summary>
    internal byte[] CaptureMouse()
    {
        var image = new byte[12];
        image[0] = _potOverride ? (byte)1 : (byte)0;
        image[1] = _potX;
        image[2] = _potY;
        image[3] = _mouseMode ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(4), _mouseX);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(8), _mouseY);
        return image;
    }

    /// <summary>Writes a captured mouse position and POT bytes back onto this machine.</summary>
    internal void RestoreMouse(ReadOnlySpan<byte> image)
    {
        if (image.Length < 12)
            return;

        _potOverride = image[0] != 0;
        _potX = image[1];
        _potY = image[2];
        _mouseMode = image[3] != 0;
        _mouseX = BinaryPrimitives.ReadInt32LittleEndian(image.Slice(4, 4));
        _mouseY = BinaryPrimitives.ReadInt32LittleEndian(image.Slice(8, 4));
    }

    /// <summary>
    /// Writes a captured keyboard matrix back onto this machine.
    /// <paramref name="hostKeys"/> are the host names that were down.
    /// Null is a legacy image: each down bit is one owner. Names rebuild
    /// the contributor count so a later release of one shared key leaves
    /// the other owner down. A matrix bit with no named owner stays at
    /// count 1.
    /// </summary>
    internal void RestoreKeyboardRows(
        ReadOnlySpan<byte> rows,
        bool restorePressed,
        IReadOnlyList<string>? hostKeys = null,
        IReadOnlyList<(byte KeyCode, int Count)>? pressCounts = null,
        IReadOnlyList<(string Name, byte[] Codes)>? hostKeyCodes = null)
    {
        lock (_inputSync)
        {
            _keyboard.RestoreRows(rows, restorePressed);
            _keyboardKeyPressCounts.Clear();
            _keyboardHostKeys.Clear();
            _keyboardHostKeyCodes.Clear();
            RestoreKeyboardOwners(hostKeys, pressCounts, hostKeyCodes);
            RestoreKeyboardMatrixOwnership(rows);
            RestoreKeyboardPressCounts(pressCounts);
        }
    }
    /// <summary>2026-12-12, FR-SNP-003: factor original keyboard ownership restoration under the caller's existing input lock.</summary>
    private void RestoreKeyboardOwners(IReadOnlyList<string>? hostKeys, IReadOnlyList<(byte KeyCode, int Count)>? pressCounts, IReadOnlyList<(string Name, byte[] Codes)>? hostKeyCodes)
    {

        if (hostKeys is not null && pressCounts is null)
        {
            for (var i = 0; i < hostKeys.Count; i++)
            {
                var key = hostKeys[i];
                if (string.IsNullOrEmpty(key) || !_keyboardMap.TryResolve(key, out var keyCodes))
                    continue;

                if (!_keyboardHostKeys.Add(key))
                    continue;

                foreach (var keyCode in keyCodes)
                {
                    _keyboardKeyPressCounts.TryGetValue(keyCode, out var count);
                    _keyboardKeyPressCounts[keyCode] = count + 1;
                    _keyboard.SetKey(keyCode, true);
                }
            }
        }
        else if (hostKeyCodes is not null)
        {
            // Codes were captured with the recording map. A later raw
            // release must not look the name up on the playback map.
            for (var i = 0; i < hostKeyCodes.Count; i++)
            {
                var entry = hostKeyCodes[i];
                if (!string.IsNullOrEmpty(entry.Name))
                    RememberHostKey(entry.Name, entry.Codes);
            }
        }
        else if (hostKeys is not null)
        {
            // The captured matrix and owner counts are the physical state.
            // VICE restores keyarr, not a name looked up in another map.
            for (var i = 0; i < hostKeys.Count; i++)
            {
                var key = hostKeys[i];
                if (!string.IsNullOrEmpty(key))
                    _keyboardHostKeys.Add(key);
            }
        }
    }

    /// <summary>2026-12-12, FR-SNP-003: factor original keyboard ownership restoration under the caller's existing input lock.</summary>
    private void RestoreKeyboardMatrixOwnership(ReadOnlySpan<byte> rows)
    {

        var rowCount = Math.Min(8, rows.Length);
        for (var row = 0; row < rowCount; row++)
        {
            var value = rows[row];
            for (var col = 0; col < 8; col++)
            {
                if ((value & (1 << col)) == 0)
                    continue;

                var keyCode = (byte)((row << 3) | col);
                if (_keyboardKeyPressCounts.ContainsKey(keyCode))
                    continue;

                _keyboardKeyPressCounts[keyCode] = 1;
            }
        }
    }

    /// <summary>2026-12-12, FR-SNP-003: factor original keyboard ownership restoration under the caller's existing input lock.</summary>
    private void RestoreKeyboardPressCounts(IReadOnlyList<(byte KeyCode, int Count)>? pressCounts)
    {

        if (pressCounts is null)
            return;

        for (var i = 0; i < pressCounts.Count; i++)
        {
            var entry = pressCounts[i];
            if (entry.Count <= 0)
                continue;

            _keyboardKeyPressCounts.TryGetValue(entry.KeyCode, out var count);
            if (entry.Count <= count)
                continue;

            _keyboardKeyPressCounts[entry.KeyCode] = entry.Count;
            _keyboard.SetKey(entry.KeyCode, true);
        }
    }


    public byte ReadVideoMemory(ushort address)
    {
        if (address is >= ColorRamStart and <= ColorRamEnd)
            return _colorRam[address - ColorRamStart];

        var vicAddress = (ushort)(address & 0x3FFF);
        if (TryReadUltimaxVideoMemory(vicAddress, out var cartridgeValue))
            return cartridgeValue;

        if (vicAddress is >= 0x1000 and < 0x2000 && (_vicBank is 0 or 2))
            return _charRom[vicAddress - 0x1000];

        return ReadVicRam(TranslateVicAddress(vicAddress), phi1: false);
    }

    /// <summary>
    /// CPU-visible $0001. VICE c64pla.c forces board-specific inputs low
    /// and clears bit 4 on an active datasette sense input.
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06. Apply the external input mask
    /// while preserving each actively driven output.
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. A bus data read discharges
    /// overdue pins, while inspection peeks preserve the saved charge.
    /// 2026-11-27, ac-c64-native-tape-port-selection. Only the selected cassette can drive SENSE.
    /// </summary>
    private byte ReadVisibleProcessorPort(bool discharge)
    {
        var direction = _pla.DataDirection;
        var value = (byte)(_pla.Read(0x0001) & (direction | _processorPortInputMask));

        if (_datasette is { IsAttached: true, SenseLine: false } && (direction & 0x10) == 0)
            value = (byte)(value & 0xEF);

        return ProcessorPortCharge?.ApplyRead(value, direction, discharge) ?? value;
    }

    private bool CassetteMotorPinDrivenHigh => (_pla.DataDirection & _pla.DataRegister & 0x20) != 0;

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-03/ac-06. Before resetting devices, capture
    /// the level the motor will have when reset releases the processor port.
    /// A falling effective pin starts it. An already released pin leaves its
    /// existing level in place. 2026-11-27, ac-c64-native-tape-port-selection. Respect the device selector.
    /// </summary>
    internal bool CaptureCassetteMotorAfterCpuReset()
        => _datasette is { IsAttached: true } && (_datasette.MotorEnabled || CassetteMotorPinDrivenHigh);

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-03/ac-06. Apply the captured motor level
    /// at the board reset boundary before the CPU fetches its vector.
    /// 2026-11-27, ac-c64-native-tape-port-selection. Only the connected cassette receives it.
    /// </summary>
    internal void ApplyCassetteMotorAfterCpuReset(bool enabled)
    {
        if (_datasette is { IsAttached: true })
            _datasette.MotorEnabled = enabled;
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-03. A guest write updates the motor only
    /// when the DDR-masked bit 5 changes, as in VICE's c64pla_config_changed.
    /// 2026-11-27, ac-c64-native-tape-port-selection. VICE sends the edge to the selected device only.
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Send the input edge independently of the running flag.
    /// </summary>
    private void ApplyCassetteMotorEdge(bool oldPin)
    {
        var newPin = CassetteMotorPinDrivenHigh;
        if (_datasette is { IsAttached: true } && oldPin != newPin)
            _datasette.ApplyMotorSignal(!newPin, _cassetteSourceClock!(), _cassetteReadAlarmPending!());
    }

    private static byte ClampPot(int value)
    {
        if (value < 0)
            return 0;
        if (value > 255)
            return 255;
        return (byte)value;
    }

    private static bool HasCrtSignature(ReadOnlySpan<byte> image)
        => image.Length >= 16 && image[..16].SequenceEqual("C64 CARTRIDGE   "u8);

    /// <summary>
    /// VICE ocean_crt_attach places each CHIP payload at bank &lt;&lt; 13.
    /// </summary>
    private static byte[] DecodeOceanCrt(ReadOnlySpan<byte> image)
    {
        if (image.Length < 0x40)
            throw new ArgumentException("CRT cartridge images must include a complete 64-byte header.", nameof(image));

        var headerLength = BinaryPrimitives.ReadInt32BigEndian(image.Slice(0x10, 4));
        if (headerLength < 0x40 || headerLength > image.Length)
            throw new ArgumentException("CRT cartridge header length is invalid.", nameof(image));

        var cartridgeType = BinaryPrimitives.ReadUInt16BigEndian(image.Slice(0x16, 2));
        if (cartridgeType != 5)
            throw new ArgumentException("Ocean CRT images must be cartridge type 5.", nameof(image));

        var maxBank = -1;
        var banks = new Dictionary<int, byte[]>();
        var offset = headerLength;
        while (offset < image.Length)
        {
            if (image.Length - offset < 0x10)
                throw new ArgumentException("CRT cartridge CHIP packet is truncated.", nameof(image));

            if (!image.Slice(offset, 4).SequenceEqual("CHIP"u8))
                throw new ArgumentException("CRT cartridge contains a packet without a CHIP signature.", nameof(image));

            var packetLength = BinaryPrimitives.ReadInt32BigEndian(image.Slice(offset + 4, 4));
            if (packetLength < 0x10 || offset + packetLength > image.Length)
                throw new ArgumentException("CRT cartridge CHIP packet length is invalid.", nameof(image));

            var bank = BinaryPrimitives.ReadUInt16BigEndian(image.Slice(offset + 0x0A, 2));
            var size = BinaryPrimitives.ReadUInt16BigEndian(image.Slice(offset + 0x0E, 2));
            if (bank > 63 || size != CartridgeBankSize)
                throw new ArgumentException("Ocean CRT CHIP packets must be 8K banks in the range 0..63.", nameof(image));

            banks[bank] = image.Slice(offset + 0x10, size).ToArray();
            if (bank > maxBank)
                maxBank = bank;

            offset += packetLength;
        }

        if (maxBank < 0)
            throw new ArgumentException("Ocean CRT images must contain at least one CHIP packet.", nameof(image));

        var raw = new byte[(maxBank + 1) * CartridgeBankSize];
        foreach (var pair in banks)
            pair.Value.CopyTo(raw, pair.Key * CartridgeBankSize);

        return raw;
    }

    private bool IsOcean8KConfig()
        => _cartridgeImage is not null && _cartridgeImage.Length == CartridgeBankSize * 64;

    private bool IsIoVisible => IsSuperSnapshotUltimax || (_pla.Charen && (_pla.Loram || _pla.Hiram));

    private bool IsCpuCharRomVisible => !_pla.Charen && (_pla.Loram || _pla.Hiram);

    /// <summary>
    /// 2026-11-27, FR-CIA-004 ac-cia1-joystick-grounds-opposite-matrix-port.
    /// Apply joystick 1 pins on the driven column side, and joystick 2 on the read row side.
    /// </summary>
    private byte ReadCia1PortA()
    {
        lock (_inputSync)
            return (byte)(_keyboard.ReadRowState(_joystickPort1.ReadPortState()) & _joystickPort2.ReadPortState());
    }

    /// <summary>
    /// 2026-11-27, FR-CIA-004 ac-cia1-joystick-grounds-opposite-matrix-port.
    /// Apply joystick 2 pins on the driven row side, and joystick 1 on the read column side.
    /// </summary>
    private byte ReadCia1PortB()
    {
        lock (_inputSync)
            return (byte)(_keyboard.ReadColumnState(_joystickPort2.ReadPortState()) & _joystickPort1.ReadPortState());
    }

    private byte ReadCia2PortA()
    {
        return _cia2PortAInputMask;
    }

    private byte ReadIo(ushort address, bool peek)
    {
        // 2026-11-27, ac-c64-native-memhacks-board-map. The active memory
        // expansion owns its real I/O range, and +60K/+256K remove VIC mirrors.
        if (_memoryExpansion is { } expansion)
        {
            if (expansion.Decodes(address))
                return expansion.ReadRegister(address, peek);
            if (expansion.BlocksVicMirror(address))
                return _vic.LastReadPhi1;
        }

        if (_potOverride && address is 0xD419 or 0xD41A)
            return address == 0xD419 ? _potX : _potY;

        if (!peek && TryAccessGameSystemBankRegister(address, out var value))
            return value;

        if (address < 0xD400)
            return peek ? _vic.Peek(address) : _vic.Read(address);

        if (address < 0xD800)
            return peek ? _sid.Peek(address) : _sid.Read(address);

        if (address is >= ColorRamStart and <= ColorRamEnd)
            return _colorRam[address - ColorRamStart];

        if (address < 0xDD00)
            return peek ? _cia1.Peek(address) : _cia1.Read(address);

        if (address < 0xDE00)
            return _cia2 is null ? _vic.LastReadPhi1 : peek ? _cia2.Peek(address) : _cia2.Read(address);

        if (_cartridgeIo2 is { } io2 && io2.HandlesAddress(address))
            return peek ? io2.Peek(address) : io2.Read(address);

        if (HasBoardSuperSnapshot && address <= CartridgeIo1End)
            return ReadSuperSnapshotIo(address, peek);

        return _ram[address];
    }

    private byte ReadVicPhi1OpenBus(byte cycle)
    {
        if (_spriteFetchSlots is null)
            return ReadVicGfxDataOrIdle(cycle);

        var slot = _spriteFetchSlots[cycle];
        return slot switch
        {
            > 0 => ReadVicSpritePointer((byte)(slot - 1)),
            < 0 => ReadVicSpriteData1((byte)(-slot - 1)),
            _ when cycle is >= 10 and <= 13 => ReadVicRefreshCounter(),
            _ when cycle == 14 => ReadVicRefreshAndFirstMatrix(),
            _ when cycle >= 55 || cycle == 9 => ReadVicIdleGap(),
            _ => ReadVicGfxDataOrIdle((byte)(cycle - 15))
        };
    }

    /// <summary>
    /// 2026-11-25, FR-VIC-010 ac-01/ac-02. Builds the paired fetch slots.
    /// Positive entries encode pointer slots and negative entries encode
    /// S1 slots, both with a one-based sprite index. Zero is a non-sprite
    /// slot. Sprite 3's second slot wraps on the 65-cycle model.
    /// </summary>
    private static sbyte[] CreateSpriteFetchSlots(int cyclesPerLine, ReadOnlySpan<byte> pointerCycles)
    {
        var slots = new sbyte[cyclesPerLine];
        for (var sprite = 0; sprite < pointerCycles.Length; sprite++)
        {
            var pointerCycle = pointerCycles[sprite];
            slots[pointerCycle] = (sbyte)(sprite + 1);
            slots[(pointerCycle + 1) % cyclesPerLine] = (sbyte)(-sprite - 1);
        }
        return slots;
    }

    /// <summary>
    /// 2026-11-25, FR-VIC-010 ac-02/ac-07. Finish the departing sprite
    /// cycle while its DMA state, prefetch counter and PHI2 data are live.
    /// </summary>
    private void CompleteVicPhi2(byte cycle)
    {
        var slot = _spriteFetchSlots![cycle];
        if (slot > 0)
            FetchSpriteDataPhi2((byte)(slot - 1), sAccessIndex: 0);
        else if (slot < 0)
            FetchSpriteDataPhi2((byte)(-slot - 1), sAccessIndex: 2);
    }

    private byte ReadVicSpritePointer(byte sprite)
    {
        var pointerBase = (ushort)((_vic.Peek(0xD018) & 0xF0) << 6);
        var pointer = ReadVicPhi1Ram((ushort)(pointerBase + 0x03F8 + sprite));
        // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-14: the p-access stores the pointer
        // (VICE vicii_fetch_sprite_pointer, viciisc/vicii-fetch.c:275-280) and the
        // Phi2 of the same cycle performs the first s-access (SprDma0,
        // vicii-chip-model.c cycle table; vicii-fetch.c:110-131).
        _vic.LatchSpritePointer(sprite, pointer);
        return pointer;
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-14: second sprite s-access (SprDma1) on
    // the Phi1 following the pointer fetch: (pointer << 6) + mc with mc++ when DMA
    // is active, or the $3FFF idle fetch without an mc advance when it is not
    // (VICE vicii_fetch_sprite_dma_1, viciisc/vicii-fetch.c:282-299). audit M7:
    // the fetched byte merges into the middle data lane UNCONDITIONALLY
    // (:295-296). This Phi1 access is NOT gated by the BA prefetch window
    // (audit M9: vicii_fetch_sprite_dma_1 fetches regardless of
    // prefetch_cycles). The Phi2 of the same cycle performs the third s-access
    // (SprDma2, viciisc/vicii-fetch.c:133-154).
    private byte ReadVicSpriteData1(byte sprite)
    {
        byte data;
        if (_vic.IsSpriteDmaActive(sprite))
        {
            data = ReadVicPhi1Ram(_vic.GetSpriteDataFetchAddress(sprite));
            _vic.LatchSpriteData(sprite, sAccessIndex: 1, data);
        }
        else
        {
            data = ReadVicIdleGap();
            _vic.MergeSpriteData(sprite, sAccessIndex: 1, data);
        }

        return data;
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-14 + audit M7/M9/L2: Phi2 sprite
    // s-access (SprDma0 on the pointer cycle, SprDma2 on the dma1 cycle),
    // mirroring VICE sprite_dma_cycle_0/_2 (viciisc/vicii-fetch.c:110-154).
    // The byte defaults to the Phi2 bus latch (last_bus_phi2, :112/:135); with
    // DMA active the real fetch replaces it only when the BA prefetch counter
    // has settled (!prefetch_cycles, :115/:138) while mc always advances; the
    // merge into the 24-bit data latch happens UNCONDITIONALLY (:129-130,
    // :152-153). Complete it after the CPU phase and before advancing VIC-II.
    private void FetchSpriteDataPhi2(byte sprite, int sAccessIndex)
    {
        byte value = _vic.LastBusPhi2;
        if (_vic.IsSpriteDmaActive(sprite))
        {
            if (!_vic.IsPrefetchActive)
                value = ReadVicPhi1Ram(_vic.GetSpriteDataFetchAddress(sprite));
            _vic.LatchSpriteData(sprite, sAccessIndex, value);
        }
        else
        {
            _vic.MergeSpriteData(sprite, sAccessIndex, value);
        }
    }

    private byte ReadVicRefreshCounter()
    {
        var offset = _vic.ConsumeRefreshCounter();
        return ReadVicPhi1Ram((ushort)(0x3F00 + offset));
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-03: VICE cycle 15 (managed RasterX 14)
    // performs the last refresh fetch on Phi1 and the FIRST c-access on Phi2
    // (vicii-chip-model.c:139-141: Phi1(15) Refresh, Phi2(15) FetchC), one slot
    // ahead of the first g-access at cycle 16.
    private byte ReadVicRefreshAndFirstMatrix()
    {
        var data = ReadVicRefreshCounter();
        FetchVideoMatrixPhi2(cAccessOrdinal: 0);
        return data;
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-03: Phi1 g-access for the slot, then the
    // Phi2 c-access of the SAME cycle, which fills the vbuf/cbuf slot consumed by
    // the NEXT cycle's g-access (VICE cycle_phi1_fetch + vicii_fetch_matrix;
    // vicii-cycle.c:130-142,594-602). fetchSlot is the g ordinal (cycle - 15); the
    // trailing c ordinal is fetchSlot + 1 and the last c-access runs at ordinal 39
    // (VICE Phi2(54)), so the final g cycle (ordinal 39) has no trailing c-access.
    private byte ReadVicGfxDataOrIdle(byte fetchSlot)
    {
        byte data = _vic.IsGraphicsIdle
            ? ReadVicPhi1Ram(_vic.IdleGraphicsFetchAddress)
            : ReadVicPhi1Ram(_vic.ConsumeGraphicsFetchAddress());

        if (fetchSlot < 39)
            FetchVideoMatrixPhi2((byte)(fetchSlot + 1));

        return data;
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-03: the Phi2 matrix fetch, gated on the
    // per-cycle bad-line latch exactly like VICE (vicii-cycle.c:594-602
    // "if (vicii.bad_line && cycle_may_fetch_c(...)) vicii_fetch_matrix()").
    private void FetchVideoMatrixPhi2(byte cAccessOrdinal)
    {
        if (!_vic.IsMatrixFetchSlot(cAccessOrdinal))
            return;

        var slot = _vic.CurrentVideoMatrixSlot;
        if (_vic.IsPrefetchActive)
        {
            _vic.LatchVideoMatrixPrefetch(slot, ReadCpuProgramRamByte());
        }
        else
        {
            var vc = _vic.CurrentVideoMatrixCounter;
            var matrixByte = ReadVicPhi1Ram(_vic.CurrentVideoMatrixFetchAddress);
            _vic.LatchVideoMatrixFetch(slot, matrixByte, _colorRam[vc]);
        }
    }

    // PLAN-VICEPARITY-001 FR-VIC-FETCH AC-09: VICE is_char_rom equivalent
    // (viciisc/vicii-fetch.c:184-188) against the VIC Phi1 banking: the
    // $1000-$1FFF window resolves to character ROM in banks 0 and 2 (mirrors
    // ReadVicPhi1Ram's char-ROM dispatch).
    private bool IsVicPhi1CharRomAddress(ushort vicAddress)
    {
        var normalizedAddress = (ushort)(vicAddress & 0x3FFF);
        return normalizedAddress is >= 0x1000 and < 0x2000 && (_vicPhi1Bank is 0 or 2);
    }

    private byte ReadVicIdleGap() => ReadVicPhi1Ram(0x3FFF);

    private byte ReadCpuProgramRamByte()
    {
        if (_cpuPcReader is null)
            return _lastCpuBusValue;

        return ReadVicRam(_cpuPcReader(), phi1: false);
    }

    private byte LatchCpuBusValue(byte value)
    {
        _lastCpuBusValue = value;
        return value;
    }

    private byte ReadVicPhi1Ram(ushort vicAddress)
    {
        var normalizedAddress = (ushort)(vicAddress & 0x3FFF);
        var effectiveAddress = TranslateVicPhi1Address(normalizedAddress);

        if (TryReadUltimaxPhi1Memory(effectiveAddress, out var cartridgeValue))
            return cartridgeValue;

        if (normalizedAddress is >= 0x1000 and < 0x2000 && (_vicPhi1Bank is 0 or 2))
            return _charRom[effectiveAddress & 0x0FFF];

        return ReadVicRam(effectiveAddress, phi1: true);
    }

    private ushort TranslateVicPhi1Address(ushort vicAddress)
    {
        return (ushort)((_vicPhi1Bank << 14) | (vicAddress & 0x3FFF));
    }

    public ushort TranslateVicAddressForDiagnostics(ushort vicAddress) => TranslateVicAddress(vicAddress);

    public int VicBankForDiagnostics => _vicBank;

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Both bank phases and the clocked GLUE state.</summary>
    internal readonly record struct VicBankState(byte Kind, int RequestedBank, int OldBank, int Phi1Bank, int Phi2Bank,
        bool Armed, long? AlarmClock);

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Read the source clock of the CIA2 bus write.</summary>
    internal void ConnectVicBankClock(Func<ulong> readClock) => _vicBankSourceClock = readClock;

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Native timing uses the attached board clock.</summary>
    internal bool HasVicBankClock => _vicBankSourceClock is not null;

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Capture banks and the exact pending alarm.</summary>
    internal VicBankState CaptureVicBanks() => new(_vicGlueKind, _requestedVicBank, _oldVicBank, _vicPhi1Bank,
        _vicBank, _vicBankAlarmArmed, _vicBankAlarmClock);

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Restore the pre-mutation in-process bank state.</summary>
    internal void RestoreVicBanks(VicBankState saved)
    {
        _vicGlueKind = saved.Kind;
        _requestedVicBank = saved.RequestedBank;
        _oldVicBank = saved.OldBank;
        _vicPhi1Bank = saved.Phi1Bank;
        _vicBank = saved.Phi2Bank;
        _vicBankAlarmArmed = saved.Armed;
        _vicBankAlarmClock = saved.AlarmClock;
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. CIA2 undump installs the live bank first.
    /// The stock GLUE reader then replaces its logical bank and re-arms a custom alarm.
    /// </summary>
    internal void RestoreNativeVicGlue(byte kind, byte oldBank, bool armed, long savedClock)
    {
        _vicGlueKind = kind;
        _oldVicBank = oldBank;
        _vicBankAlarmArmed = armed;
        _vicBankAlarmClock = armed && kind == 1 ? checked(savedClock + 1) : null;
    }

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Apply the current logical bank on expiry, then clear the alarm.</summary>
    internal void DispatchVicBankAlarm(long sourceClock)
    {
        if (_vicBankAlarmClock is not long due || sourceClock < due)
            return;
        ApplyEffectiveVicBank(_oldVicBank);
        _vicBankAlarmArmed = false;
        _vicBankAlarmClock = null;
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. Follow c64cia2.c and c64gluelogic.c for
    /// the requested bank, custom PRA glitches, and the DDR decrease delay.
    /// </summary>
    private void PublishVicBankFromCia2(byte pins, bool liveChange, Mos6526.PortAUpdate update)
    {
        int bank = 3 - (pins & 3);
        if (update == Mos6526.PortAUpdate.Undump || _vicGlueKind == 0)
        {
            _oldVicBank = _requestedVicBank = bank;
            ApplyEffectiveVicBank(bank);
            return;
        }
        if (!liveChange || bank == _requestedVicBank)
            return;

        int changed = _oldVicBank ^ bank;
        bool crossBetweenSingleBits = changed == 3 && bank is 1 or 2;
        bool delayDdrDecrease = update == Mos6526.PortAUpdate.DirectionChange && bank < _oldVicBank && changed != 3;
        if (crossBetweenSingleBits || delayDdrDecrease)
        {
            _vicBankAlarmArmed = true;
            _vicBankAlarmClock = checked((long)_vicBankSourceClock!() + 1);
        }
        if (!delayDdrDecrease)
            ApplyEffectiveVicBank(crossBetweenSingleBits ? 3 : bank);
        _oldVicBank = _requestedVicBank = bank;
    }

    private ushort TranslateVicAddress(ushort vicAddress)
    {
        return (ushort)((_vicBank << 14) | (vicAddress & 0x3FFF));
    }

    private void WriteIo(ushort address, byte value)
    {
        if (_memoryExpansion is { } expansion)
        {
            if (expansion.Decodes(address))
            {
                expansion.WriteRegister(address, value);
                return;
            }
            if (expansion.BlocksVicMirror(address))
                return;
        }

        if (TryStoreCartridgeBankRegister(address, value))
            return;

        if (address < 0xD400)
        {
            _vic.Write(address, value);
            return;
        }

        if (address < 0xD800)
        {
            _sid.Write(address, value);
            return;
        }

        if (address is >= ColorRamStart and <= ColorRamEnd)
        {
            _colorRam[address - ColorRamStart] = (byte)(value & 0x0F);
            return;
        }

        if (address < 0xDD00)
        {
            WriteCia1WithLightPen(address, value);
            return;
        }

        if (address < 0xDE00)
        {
            if (_cia2 is not null)
                _cia2.Write(address, value);

            return;
        }

        if (_cartridgeIo2 is { } io2 && io2.HandlesAddress(address))
        {
            io2.Write(address, value);
            return;
        }

        _ram[address] = value;
    }

    /// <summary>2026-12-12, TR-CYCLE-001: retain the first-decoded cartridge store and its original evaluation order.</summary>
    private bool TryStoreCartridgeBankRegister(ushort address, byte value) =>
        TryStoreGameSystemBankRegister(address) || TryStoreMagicDeskBankRegister(address, value) ||
        TryStoreOceanBankRegister(address, value) || TryStoreFc3BankRegister(address, value) ||
        TryStoreActionReplayBankRegister(address, value) || TryStoreEasyFlashBankRegister(address, value) ||
        TryStoreSuperSnapshotBankRegister(address, value) || TryStoreRRNetBankRegister(address, value);

    /// <summary>2026-12-12, TR-CYCLE-001: publish the light-pen input only after the original CIA1 store.</summary>
    private void WriteCia1WithLightPen(ushort address, byte value)
    {
        _cia1.Write(address, value);
        // PLAN-VICEPARITY-001 audit L5: the VIC light-pen input follows
        // CIA1 port B bit 4 (c64cia1.c cia1_internal_lightpen_check,
        // called from the PA and PB store paths :163/:176): after any
        // port or DDR store, the merged port-B line level (output
        // register, direction and the keyboard/joystick pulls, which the
        // CIA port read already combines) drives vicii_set_light_pen;
        // a low PB4 asserts the pen.
        if ((address & 0x0F) <= 0x03)
        {
            _vic.SetLightPenFromPort((_cia1.Peek(0xDC01) & 0x10) == 0);
        }
    }

    private bool TryAccessGameSystemBankRegister(ushort address, out byte value)
    {
        value = 0;

        if (_attachedCartridgeMappingMode != CartridgeMappingMode.GameSystem ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        _gameSystemCartridgeBank = address & 0x3F;
        return true;
    }

    private bool TryStoreGameSystemBankRegister(ushort address)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.GameSystem ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        _gameSystemCartridgeBank = address & 0x3F;
        return true;
    }

    /// <summary>
    /// Magic Desk (CRT type 19) bank-register store. Any write to $DE00-$DEFF
    /// loads the bank selector: data bits 0-6 = bank index modulo the image
    /// size, data bit 7 = disable (release ROML). Reads from $DE00 return 0,
    /// matching VICE c64cart/magicdesk.c behaviour. Returns true when the
    /// store is consumed by the mapper (so the caller does not pass the
    /// value through to the I/O fallback).
    /// </summary>
    private bool TryStoreMagicDeskBankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.MagicDesk ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        var prevDisabled = _magicDeskDisabled;
        var prevBank = _magicDeskCartridgeBank;
        _magicDeskDisabled = (value & 0x80) != 0;
        var bankCount = _cartridgeImage is null
            ? 1
            : System.Math.Max(1, _cartridgeImage.Length / CartridgeBankSize);
        _magicDeskCartridgeBank = (value & 0x7F) % bankCount;
        if (prevDisabled != _magicDeskDisabled || prevBank != _magicDeskCartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    /// <summary>
    /// Ocean (CRT type 5) bank-register store. Writes to $DE00-$DEFF select
    /// the active 8K ROML bank. The data byte's bits 0-5 are mod bank-count;
    /// no disable bit (ROML is always mapped while attached). Source: VICE
    /// src/c64/cart/ocean.c.
    /// </summary>
    private bool TryStoreOceanBankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.Ocean ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        var prev = _oceanCartridgeBank;
        var bankCount = _cartridgeImage is null
            ? 1
            : System.Math.Max(1, _cartridgeImage.Length / CartridgeBankSize);
        _oceanCartridgeBank = (value & 0x3F) % bankCount;
        if (prev != _oceanCartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    /// <summary>
    /// Final Cartridge III (CRT type 60) bank-register store at $DFFF.
    /// Data bits 0-1 = bank index (mod 4), bit 7 = hide (release ROML+ROMH).
    /// Bits 2-6 carry LED/NMI/freeze control and are accepted-but-ignored in
    /// this slice (left for follow-up FC-III deepening). Source: VICE
    /// src/c64/cart/finalIII.c.
    /// </summary>
    private bool TryStoreFc3BankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.FinalCartridgeIII ||
            address != Fc3BankRegisterAddress)
        {
            return false;
        }

        var prevHidden = _fc3Hidden;
        var prevBank = _fc3CartridgeBank;
        _fc3Hidden = (value & 0x80) != 0;
        _fc3CartridgeBank = value & 0x03;
        if (prevHidden != _fc3Hidden || prevBank != _fc3CartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    /// <summary>
    /// Action Replay V4/V5 (CRT type 1) $DE00 store. Bits 0-3 select bank
    /// (mod 4); bit 7 hides the cartridge (release ROML). Bits 4-6 = LED /
    /// EXROM / GAME (deferred). Source: VICE src/c64/cart/actionreplay.c.
    /// </summary>
    private bool TryStoreActionReplayBankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.ActionReplay ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        var prevHidden = _arHidden;
        var prevBank = _arCartridgeBank;
        _arHidden = (value & 0x80) != 0;
        _arCartridgeBank = value & 0x03;
        if (prevHidden != _arHidden || prevBank != _arCartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    /// <summary>
    /// EasyFlash (CRT type 32) $DE00 bank-select. Bits 0-5 = bank mod
    /// bank-count. The $DE02 control register and flash writes are
    /// deferred to a follow-up EasyFlash slice.
    /// </summary>
    private bool TryStoreEasyFlashBankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.EasyFlash ||
            address != CartridgeIo1Start)
        {
            return false;
        }

        var prev = _easyFlashCartridgeBank;
        var bankCount = _cartridgeImage is null
            ? 1
            : System.Math.Max(1, _cartridgeImage.Length / CartridgeBankSize);
        _easyFlashCartridgeBank = (value & 0x3F) % bankCount;
        if (prev != _easyFlashCartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    /// <summary>
    /// RR-Net (CRT type 25) $DE00 store. Bits 0-3 select 16K bank (mod 4),
    /// bit 7 hides. The Ethernet I/O register window at $DE00-$DE0F is
    /// stubbed (writes here still update the bank register but Ethernet
    /// behaviour is not modelled). Source: VICE src/c64/cart/retroreplay.c.
    /// </summary>
    private bool TryStoreRRNetBankRegister(ushort address, byte value)
    {
        if (_attachedCartridgeMappingMode != CartridgeMappingMode.RRNet ||
            address is < CartridgeIo1Start or > CartridgeIo1End)
        {
            return false;
        }

        var prevHidden = _rrNetHidden;
        var prevBank = _rrNetCartridgeBank;
        _rrNetHidden = (value & 0x80) != 0;
        _rrNetCartridgeBank = value & 0x03;
        if (prevHidden != _rrNetHidden || prevBank != _rrNetCartridgeBank)
            RebuildReadPageTable();
        return true;
    }

    private void ReleaseHostKeysOwning(byte keyCode)
    {
        foreach (var name in _keyboardHostKeys.ToArray())
        {
            if (!TryHostKeyCodes(name, out var keyCodes))
                continue;

            var owns = false;
            foreach (var code in keyCodes)
            {
                if (code != keyCode)
                    continue;

                owns = true;
                break;
            }

            if (!owns)
                continue;

            ForgetHostKey(name);
            foreach (var code in keyCodes)
            {
                if (code == keyCode)
                    continue;

                ApplyMatrixKeyState(code, false);
            }
        }
    }

    private void RememberHostKey(string key, IReadOnlyList<byte> codes)
    {
        var copy = new byte[codes.Count];
        for (var i = 0; i < codes.Count; i++)
            copy[i] = codes[i];

        _keyboardHostKeys.Add(key);
        _keyboardHostKeyCodes[key] = copy;
    }

    private void ForgetHostKey(string key)
    {
        _keyboardHostKeys.Remove(key);
        _keyboardHostKeyCodes.Remove(key);
    }

    private bool TryHostKeyCodes(string name, out byte[] keyCodes)
    {
        if (_keyboardHostKeyCodes.TryGetValue(name, out var remembered) && remembered.Length > 0)
        {
            keyCodes = remembered;
            return true;
        }

        if (!_keyboardMap.TryResolve(name, out var resolved) || resolved.Count == 0)
        {
            keyCodes = Array.Empty<byte>();
            return false;
        }

        keyCodes = new byte[resolved.Count];
        for (var i = 0; i < resolved.Count; i++)
            keyCodes[i] = resolved[i];
        return true;
    }

    private void ApplyMatrixKeyState(byte keyCode, bool pressed)
    {
        _keyboardKeyPressCounts.TryGetValue(keyCode, out var count);
        count = pressed ? count + 1 : Math.Max(0, count - 1);

        if (count == 0)
            _keyboardKeyPressCounts.Remove(keyCode);
        else
            _keyboardKeyPressCounts[keyCode] = count;

        _keyboard.SetKey(keyCode, count > 0);
    }

    private bool TryReadCartridge(ushort address, out byte value)
    {
        value = 0;

        if (HasBoardSuperSnapshot)
            return TryReadSuperSnapshot(address, out value);

        if (_cartridgeImage is null || ResolveActiveMappingMode() is not { } mappingMode)
            return false;

        if (!TryGetCartridgeOffset(address, mappingMode, _cartridgeImage.Length, out var offset))
            return false;

        value = _cartridgeImage[offset];
        return true;
    }

    private bool TryReadUltimaxVideoMemory(ushort vicAddress, out byte value)
    {
        value = 0;

        if (_cartridgeImage is null || ResolveActiveMappingMode() != CartridgeMappingMode.Ultimax)
            return false;

        if (vicAddress <= 0x0FFF)
            return false;

        var offset = vicAddress >= CartridgeBankSize
            ? _cartridgeImage.Length == CartridgeBankSize
                ? vicAddress - CartridgeBankSize
                : CartridgeBankSize + vicAddress - CartridgeBankSize
            : vicAddress - 0x1000;

        if (offset < 0 || offset >= _cartridgeImage.Length)
            return false;

        value = _cartridgeImage[offset];
        return true;
    }

    private bool TryReadUltimaxPhi1Memory(ushort effectiveAddress, out byte value)
    {
        value = 0;

        if (_cartridgeImage is null ||
            ResolveActiveMappingMode() != CartridgeMappingMode.Ultimax ||
            (effectiveAddress & 0x3FFF) < 0x3000)
        {
            return false;
        }

        var offset = _cartridgeImage.Length == CartridgeBankSize
            ? 0x1000 + (effectiveAddress & 0x0FFF)
            : 0x3000 + (effectiveAddress & 0x0FFF);

        if (offset < 0 || offset >= _cartridgeImage.Length)
            return false;

        value = _cartridgeImage[offset];
        return true;
    }

    private CartridgeMappingMode ResolveMappingMode(int imageLength, CartridgeMappingMode requestedMappingMode)
    {
        if (requestedMappingMode != CartridgeMappingMode.Auto)
            return requestedMappingMode;

        if (_defaultCartridgeMappingMode == CartridgeMappingMode.Ultimax)
            return CartridgeMappingMode.Ultimax;

        if (_defaultCartridgeMappingMode == CartridgeMappingMode.GameSystem && imageLength == GameSystemCartridgeSize)
            return CartridgeMappingMode.GameSystem;

        return imageLength switch
        {
            CartridgeBankSize => CartridgeMappingMode.Standard8K,
            CartridgeBankSize * 2 => CartridgeMappingMode.Standard16K,
            _ => CartridgeMappingMode.Auto
        };
    }

    private static void ValidateCartridgeImageLength(int imageLength, CartridgeMappingMode mappingMode)
    {
        var valid = mappingMode switch
        {
            CartridgeMappingMode.Standard8K => imageLength == CartridgeBankSize,
            CartridgeMappingMode.Standard16K => imageLength == CartridgeBankSize * 2,
            CartridgeMappingMode.Ultimax => imageLength is CartridgeBankSize or CartridgeBankSize * 2,
            CartridgeMappingMode.GameSystem => imageLength == GameSystemCartridgeSize,
            // Magic Desk images come in 32K (4 banks), 64K (8), or 128K (16);
            // VICE also accepts 256K and 512K for derivative carts. Each bank
            // is exactly 8K and the total must be a non-zero multiple.
            CartridgeMappingMode.MagicDesk =>
                imageLength > 0 &&
                imageLength % CartridgeBankSize == 0 &&
                imageLength / CartridgeBankSize is >= 4 and <= 64,
            // Ocean: VICE ocean_crt_attach accepts 8K CHIP banks. A 16KB
            // image is ROML plus the ROMH mirror (ocean.c type A). Raw
            // bins of 4..64 banks stay valid. 65 banks are rejected.
            CartridgeMappingMode.Ocean =>
                imageLength > 0 &&
                imageLength % CartridgeBankSize == 0 &&
                imageLength / CartridgeBankSize is 2 or (>= 4 and <= 64),
            // FC-III ships as a fixed 64K image (4 banks of 16K).
            CartridgeMappingMode.FinalCartridgeIII =>
                imageLength == CartridgeBankSize * 8,  // 4 banks * 16K = 64K
            // Action Replay ships as a fixed 32K image (4 banks of 8K).
            CartridgeMappingMode.ActionReplay =>
                imageLength == CartridgeBankSize * 4,
            // EasyFlash up to 1024K (128 banks of 8K); require at least 64K
            // (8 banks) since smaller images are unusual for EasyFlash.
            CartridgeMappingMode.EasyFlash =>
                imageLength > 0 &&
                imageLength % CartridgeBankSize == 0 &&
                imageLength / CartridgeBankSize is >= 8 and <= 128,
            // Super Snapshot V5 = fixed 64K (4 banks of 16K).
            CartridgeMappingMode.SuperSnapshotV5 =>
                imageLength == CartridgeBankSize * 8,
            // RR-Net base ships as 64K (4 banks of 16K).
            CartridgeMappingMode.RRNet =>
                imageLength == CartridgeBankSize * 8,
            _ => false
        };

        if (!valid)
            throw new ArgumentException("Raw C64 cartridge images must be 8K or 16K and match the selected mapping mode.", paramName: null);
    }

    private bool TryGetCartridgeOffset(
        ushort address,
        CartridgeMappingMode mappingMode,
        int imageLength,
        out int offset)
    {
        offset = 0;

        if (address is >= CartridgeRomLowStart and <= CartridgeRomLowEnd)
        {
            if (!IsRomLowVisible(mappingMode))
                return false;

            if (mappingMode == CartridgeMappingMode.Ultimax && imageLength == CartridgeBankSize)
                return false;

            offset = GetRomLowCartridgeOffset(address, mappingMode);
            return true;
        }

        if (address is >= CartridgeStandardRomHighStart and <= CartridgeStandardRomHighEnd &&
            mappingMode is CartridgeMappingMode.Standard16K or CartridgeMappingMode.Ocean or
                CartridgeMappingMode.FinalCartridgeIII or CartridgeMappingMode.RRNet)
        {
            return TryGetStandardRomHighCartridgeOffset(address, mappingMode, imageLength, out offset);
        }

        if (mappingMode == CartridgeMappingMode.Ultimax && address is >= CartridgeUltimaxRomHighStart)
        {
            offset = imageLength == CartridgeBankSize
                ? address - CartridgeUltimaxRomHighStart
                : CartridgeBankSize + address - CartridgeUltimaxRomHighStart;
            return true;
        }

        return false;
    }

    /// <summary>2026-12-12, TR-CYCLE-001: preserve ROML bank arithmetic without allocating a lookup table.</summary>
    private int GetRomLowCartridgeOffset(ushort address, CartridgeMappingMode mappingMode) => mappingMode switch
    {
        CartridgeMappingMode.GameSystem
            => (_gameSystemCartridgeBank * CartridgeBankSize) + address - CartridgeRomLowStart,
        CartridgeMappingMode.MagicDesk
            => (_magicDeskCartridgeBank * CartridgeBankSize) + address - CartridgeRomLowStart,
        CartridgeMappingMode.Ocean
            => (_oceanCartridgeBank * CartridgeBankSize) + address - CartridgeRomLowStart,
        // FC-III: 16K banks (ROML+ROMH); ROML lives at offset (bank * 16K).
        CartridgeMappingMode.FinalCartridgeIII
            => (_fc3CartridgeBank * CartridgeBankSize * 2) + address - CartridgeRomLowStart,
        // Action Replay: 8K ROML banks.
        CartridgeMappingMode.ActionReplay
            => (_arCartridgeBank * CartridgeBankSize) + address - CartridgeRomLowStart,
        // EasyFlash: 8K ROML banks.
        CartridgeMappingMode.EasyFlash
            => (_easyFlashCartridgeBank * CartridgeBankSize) + address - CartridgeRomLowStart,
        // RR-Net: 16K banks (ROML+ROMH); ROML at (bank * 16K).
        CartridgeMappingMode.RRNet
            => (_rrNetCartridgeBank * CartridgeBankSize * 2) + address - CartridgeRomLowStart,
        _ => address - CartridgeRomLowStart,
    };

    /// <summary>2026-12-12, TR-CYCLE-001: retain ROMH visibility and the Ocean-only image bound check.</summary>
    private bool TryGetStandardRomHighCartridgeOffset(ushort address, CartridgeMappingMode mappingMode,
        int imageLength, out int offset)
    {
        offset = 0;
        if (!IsRomHighVisible(mappingMode))
            return false;
        offset = mappingMode switch
        {
            CartridgeMappingMode.Standard16K => CartridgeBankSize + address - CartridgeStandardRomHighStart,
            CartridgeMappingMode.Ocean => (_oceanCartridgeBank * CartridgeBankSize) + address - CartridgeStandardRomHighStart,
            // FC-III ROMH offset = (bank * 16K) + 8K + (address - $A000).
            CartridgeMappingMode.FinalCartridgeIII => (_fc3CartridgeBank * CartridgeBankSize * 2)
                + CartridgeBankSize + address - CartridgeStandardRomHighStart,
            CartridgeMappingMode.RRNet => (_rrNetCartridgeBank * CartridgeBankSize * 2)
                + CartridgeBankSize + address - CartridgeStandardRomHighStart,
            _ => offset,
        };
        return mappingMode != CartridgeMappingMode.Ocean || (offset >= 0 && offset < imageLength);
    }

    private bool IsRomLowVisible(CartridgeMappingMode mappingMode)
    {
        return mappingMode switch
        {
            CartridgeMappingMode.Ultimax => true,
            CartridgeMappingMode.Standard8K or CartridgeMappingMode.Standard16K or CartridgeMappingMode.GameSystem
                => _pla.Loram && _pla.Hiram,
            CartridgeMappingMode.MagicDesk
                => _pla.Loram && _pla.Hiram && !_magicDeskDisabled,
            CartridgeMappingMode.Ocean
                => _pla.Loram && _pla.Hiram,
            CartridgeMappingMode.FinalCartridgeIII
                => _pla.Loram && _pla.Hiram && !_fc3Hidden,
            CartridgeMappingMode.ActionReplay
                => _pla.Loram && _pla.Hiram && !_arHidden,
            CartridgeMappingMode.EasyFlash
                => _pla.Loram && _pla.Hiram,
            CartridgeMappingMode.RRNet
                => _pla.Loram && _pla.Hiram && !_rrNetHidden,
            _ => false
        };
    }

    private bool IsRomHighVisible(CartridgeMappingMode mappingMode)
    {
        return mappingMode switch
        {
            CartridgeMappingMode.Ultimax => true,
            CartridgeMappingMode.Standard16K => _pla.Hiram,
            // ocean.c: sizes other than 512KB use 16k game config, and
            // ocean_romh_read returns the same 8K bank at $A000.
            // 512KB (type B) is 8k config, so ROMH stays BASIC.
            CartridgeMappingMode.Ocean => _pla.Hiram && !IsOcean8KConfig(),
            CartridgeMappingMode.FinalCartridgeIII => _pla.Hiram && !_fc3Hidden,
            CartridgeMappingMode.RRNet => _pla.Hiram && !_rrNetHidden,
            _ => false
        };
    }
}
