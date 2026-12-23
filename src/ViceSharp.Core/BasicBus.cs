using System.Collections.Immutable;
using ViceSharp.Abstractions;

namespace ViceSharp.Core;

/// <summary>
/// High performance system bus implementation.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class BasicBus : IBus
{
    private List<IAddressSpace> _devices = new();
    private readonly System.Threading.Lock _lock = new();
    private C64MemoryMap? _singleC64MemoryMap;
    private IPubSub? _pubSub;
    private readonly IReadOnlyDictionary<ushort, Func<CpuWriteEffect>>? _cpuWriteModifiers;
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector.
    /// Machine policy for whether mapped ROM reads drive the shared data latch.
    /// </summary>
    private readonly bool _romReadsDriveDataLatch;
    private ((ushort Start, ushort End) VideoDataWindow, (ushort Start, ushort End) IoWindow,
        Func<ushort, byte> ReadColor)? _cpuVideoBus;
    private IAddressSpace? _instructionReaderDevice;
    private Func<ushort, ushort, byte>? _readInstruction;
    private (IAddressSpace Device, Func<ushort, bool> CanRead, Func<ushort, uint>? Capture,
        Func<ushort, byte>? Read, Action<ushort, bool>? OnJump)? _translatedInstructionReader;

    /// <summary>Initialize the shared bus with its default device mapping.</summary>
    public BasicBus() { }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector.
    /// Initialize the bus with the machine's mapped ROM data-latch policy.
    /// </summary>
    /// <param name="romReadsDriveDataLatch">Whether mapped ROM reads refresh the data latch.</param>
    internal BasicBus(bool romReadsDriveDataLatch)
    {
        _romReadsDriveDataLatch = romReadsDriveDataLatch;
    }

    /// <summary>
    /// Configure address-specific modifiers applied after a physical CPU write.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// </summary>
    /// <param name="cpuWriteModifiers">Machine-supplied modifier for each address, when present.</param>
    internal BasicBus(IReadOnlyDictionary<ushort, Func<CpuWriteEffect>> cpuWriteModifiers)
    {
        _cpuWriteModifiers = cpuWriteModifiers.ToImmutableDictionary();
    }

    /// <summary>
    /// Last data byte driven on the multi-device bus (VIC-20 open-bus / VICE
    /// <c>vic20_cpu_last_data</c>). C64 uses <see cref="C64MemoryMap"/>'s own latch.
    /// VICE does not update last-data on BASIC/KERNAL ROM reads
    /// (<c>vic20memrom_*_read</c>), only on RAM / I/O / chargen / dummy stores.
    /// </summary>
    private byte _lastBusValue = 0xFF;

    /// <summary>
    /// Last data on the VIC-20 V-bus (VD0-VD7). VICE <c>vic20_v_bus_last_data</c>:
    /// updated after V-bus region CPU access (<c>vic20_mem_v_bus_read/store</c>)
    /// and color RAM r/w. Color RAM high nibble is open-bus from this latch.
    /// </summary>
    private byte _vBusLastData = 0xFF;
    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. VIC-20 keeps a separate four-bit video bus latch.</summary>
    private byte _vBusLastHigh;

    /// <summary>Last data byte on the multi-device C-bus (open-bus).</summary>
    public byte LastBusValue => _lastBusValue;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Restore the last driven byte without a mapped access.
    /// </summary>
    internal void AdoptCpuDataLatch(byte value) => _lastBusValue = value;

    /// <summary>Last data byte on the VIC-20 V-bus (color RAM open-bus high nibble).</summary>
    public byte VBusLastData => _vBusLastData;

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Restore the saved VIC-20 open-bus latches directly.</summary>
    internal void AdoptVic20BusLatches(byte cpuData, byte vicData, byte vicHigh)
    {
        _lastBusValue = cpuData;
        _vBusLastData = vicData;
        _vBusLastHigh = vicHigh;
    }

    /// <summary>2026-11-28, ac-02. Observe the high latch independently of CPU color RAM reads.</summary>
    internal byte Vic20VideoBusHigh => _vBusLastHigh;

    /// <summary>2026-11-28, ac-02. Locate the board's physical mapped device without reading its address space.</summary>
    internal T? FindAddressSpace<T>() where T : class, IAddressSpace => _devices.OfType<T>().SingleOrDefault();

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback.
    /// Preserve last-driven data without synthesizing a memory access or changing the address map.
    /// </summary>
    internal Action CaptureDataRollback()
    {
        byte lastData = _lastBusValue;
        byte vBusData = _vBusLastData;
        byte vBusHigh = _vBusLastHigh;
        return () =>
        {
            AdoptVic20BusLatches(lastData, vBusData, vBusHigh);
        };
    }

    /// <summary>
    /// Record a V-bus sample after a CPU access to V-bus space ($0000-$1FFF,
    /// $8000-$9FFF) or color RAM. Mirrors VICE <c>vic20_mem_v_bus_read</c> /
    /// colorram_read assignment of <c>vic20_v_bus_last_data</c>.
    /// </summary>
    public void NoteVBusData(byte value) => _vBusLastData = value;

    /// <summary>
    /// VIC display fetch (VICE <c>vic_cycle_fetch</c>): screen byte becomes
    /// <c>vic20_v_bus_last_data</c>. Color high nibble for a following CPU
    /// color RAM read is taken from this value's high nibble.
    /// </summary>
    public void NoteVicDisplayFetch(byte screenData, byte colorNibble)
    {
        // VICE: v_bus_last_data = screen (b); v_bus_last_high = color (c).
        // colorram_read uses (v_bus_last_data & 0xf0) for the open-bus high
        // nibble. Keep screen as the data latch.
        _vBusLastData = screenData;
        _vBusLastHigh = colorNibble;
    }

    /// <summary>V-bus region for VIC-20 CPU map (low RAM + $8000-$9FFF I/O/ROM).</summary>
    public static bool IsVic20VBusAddress(ushort address)
        => address <= 0x1FFF || address is >= 0x8000 and <= 0x9FFF;

    /// <summary>Configure the board's color sample and the two unclaimed video-bus behaviors.</summary>
    /// <param name="videoDataWindow">The unclaimed range that reads the video data latch.</param>
    /// <param name="ioWindow">The unclaimed I/O range that reads the CPU latch and refreshes video data.</param>
    /// <param name="readColor">Reads the physical color cell sampled by a CPU read.</param>
    /// <remarks>2026-12-18: FR-VIC20-002/ac-blk0-open-video-bus and ac-cpu-video-latch-refresh keep the address policy on the VIC-20 board.</remarks>
    internal void ConfigureCpuVideoBus((ushort Start, ushort End) videoDataWindow,
        (ushort Start, ushort End) ioWindow, Func<ushort, byte> readColor)
        => _cpuVideoBus = (videoDataWindow, ioWindow, readColor);

    /// <summary>Determines which unclaimed reads and peeks return video-bus data.</summary>
    /// <remarks>2026-12-18: FR-VIC20-002/ac-blk0-open-video-bus.</remarks>
    private bool UsesOpenVideoData(ushort address)
        => _cpuVideoBus is { } bus && address >= bus.VideoDataWindow.Start && address <= bus.VideoDataWindow.End;

    /// <summary>Recognizes I/O that drives video latches even when no attached device responds.</summary>
    /// <remarks>2026-12-18: FR-VIC20-002/ac-cpu-video-latch-refresh.</remarks>
    private bool IsUnclaimedVideoIo(ushort address)
        => _cpuVideoBus is { } bus && address >= bus.IoWindow.Start && address <= bus.IoWindow.End;

    /// <summary>Samples video data and the addressed color cell after a read on the CPU's video bus.</summary>
    /// <remarks>2026-12-18: FR-VIC20-002/ac-cpu-video-latch-refresh.</remarks>
    private void RefreshVideoLatchesAfterCpuRead(ushort address)
    {
        _vBusLastData = _lastBusValue;
        if (_cpuVideoBus is { } bus)
            _vBusLastHigh = bus.ReadColor(address);
    }

    /// <summary>
    /// Connect the machine pub/sub so each write publishes a <see cref="MemoryWriteEvent"/>
    /// (gated on <see cref="IPubSub.SubscriptionCount"/>: zero cost when nobody listens) for
    /// the time-travel debugger's write-delta capture.
    /// </summary>
    public void ConnectPubSub(IPubSub pubSub) => _pubSub = pubSub;

    // PERF-BUS-001: Read/Write/Peek run on the single emulation thread (SystemClock);
    // no lock needed here. RegisterDevice/UnregisterDevice retain their lock for
    // safe setup/teardown from any thread.
    public byte Read(ushort address)
    {
        if (_singleC64MemoryMap is { } c64MemoryMap)
        {
            return c64MemoryMap.Read(address);
        }

        for (var i = 0; i < _devices.Count; i++)
        {
            var device = _devices[i];
            if (device.HandlesAddress(address))
            {
                var value = device.Read(address);
                // VICE Vic20: BASIC/KERNAL ROM reads leave vic20_cpu_last_data
                // unchanged; chargen and non-ROM devices refresh it.
                if (!DeviceReadUpdatesOpenBusLastData(device, address))
                    return value;

                _lastBusValue = value;
                // Color RAM updates the video data latch in its own handler and leaves the high latch alone.
                if (device is not Vic20.Vic20ColorRam && IsVic20VBusAddress(address))
                    RefreshVideoLatchesAfterCpuRead(address);
                return value;
            }
        }

        bool usesVideoData = UsesOpenVideoData(address);
        if (usesVideoData)
            _lastBusValue = _vBusLastData;
        if (usesVideoData || IsUnclaimedVideoIo(address))
            RefreshVideoLatchesAfterCpuRead(address);

        // On the remaining unmapped ranges, return the last CPU bus data byte
        // (vic20 read_unconnected_c_bus / store_dummy_c_bus pair).
        return _lastBusValue;
    }

    /// <summary>
    /// Set a machine-supplied instruction read function, such as a patched ROM view.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    /// <param name="device">Address space whose fetch view this function can select.</param>
    /// <param name="readInstruction">Receives the instruction start and the current bus address.</param>
    internal void ConnectInstructionReader(IAddressSpace device, Func<ushort, ushort, byte> readInstruction)
    {
        _instructionReaderDevice = device;
        _readInstruction = readInstruction;
    }

    /// <summary>
    /// Read the selected fetch view or use the ordinary mapped read for this bus.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    public byte ReadInstruction(ushort instructionAddress, ushort address)
    {
        if (_readInstruction is { } read && FindInstructionOwner(address) is { } owner &&
            ReferenceEquals(owner, _instructionReaderDevice))
            return read(instructionAddress, address);
        return Read(address);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Connect a board-supplied direct
    /// instruction view with the native address and current-bank rules.
    /// </summary>
    internal void ConnectPackedInstructionReader(
        IAddressSpace device, Func<ushort, bool> canCapture, Func<ushort, uint> capture,
        Action<ushort, bool>? onJump = null)
    {
        _translatedInstructionReader = (device, canCapture, capture, null, onJump);
    }

    /// <summary>2026-12-19, FR-MOS6502-OP-LDA-IMM-001 ac-direct-fetch. Supply the portable translated byte view.</summary>
    internal void ConnectScalarInstructionReader(IAddressSpace device, Func<ushort, bool> canRead, Func<ushort, byte> read) =>
        _translatedInstructionReader = (device, canRead, null, read, null);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. A packed view can be selected
    /// when its device owns the full native four-byte window.
    /// </summary>
    public bool CanCapturePackedInstruction(ushort instructionAddress) =>
        _translatedInstructionReader?.Capture is not null && OwnsTranslatedInstructionWindow(instructionAddress);

    /// <summary>2026-12-19, FR-MOS6502-OP-LDA-IMM-001 ac-direct-fetch. Apply the same owner and address checks as packed fetch.</summary>
    public bool CanReadScalarInstruction(ushort instructionAddress) =>
        _translatedInstructionReader?.Read is not null && OwnsTranslatedInstructionWindow(instructionAddress);

    /// <summary>2026-12-19, ac-direct-fetch. Both direct modes honor the same mapped device and translation limit.</summary>
    private bool OwnsTranslatedInstructionWindow(ushort instructionAddress)
    {
        if (_translatedInstructionReader is not { } reader || instructionAddress > ushort.MaxValue - 3)
            return false;
        if (!ReferenceEquals(_singleC64MemoryMap, reader.Device))
        {
            for (var address = (int)instructionAddress; address < instructionAddress + 4; address++)
            {
                if (!ReferenceEquals(FindInstructionOwner((ushort)address), reader.Device))
                    return false;
            }
        }
        return reader.CanRead(instructionAddress);
    }

    /// <summary>FR-MOS6510-TIMING-001/ac-05. Resolve the first mapped device without performing a bus transfer.</summary>
    private IAddressSpace? FindInstructionOwner(ushort address)
    {
        foreach (var device in _devices)
        {
            if (device.HandlesAddress(address))
                return device;
        }
        return null;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Read the live direct bank of
    /// the already selected view. Leave ordinary device callbacks and bus latches alone.
    /// </summary>
    public uint CapturePackedInstruction(ushort instructionAddress) =>
        (_translatedInstructionReader?.Capture ?? throw new InvalidOperationException("The bus has no packed instruction view."))
            .Invoke(instructionAddress);

    /// <summary>2026-12-19, ac-direct-fetch. Read one byte without touching the mapped data latch.</summary>
    public byte ReadScalarInstruction(ushort address) =>
        (_translatedInstructionReader?.Read ?? throw new InvalidOperationException("The bus has no scalar instruction view."))
            .Invoke(address);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Notify the configured board
    /// when an instruction transfer needs its native translation policy.
    /// </summary>
    public void NotifyInstructionJump(ushort instructionAddress, bool forceRefresh) =>
        _translatedInstructionReader?.OnJump?.Invoke(instructionAddress, forceRefresh);

    public void Write(ushort address, byte value)
    {
        // Time-travel capture: record the pre-write byte so the write can be undone later.
        // Gated on a live subscriber so an unobserved run pays only a null/count check.
        if (_pubSub is { SubscriptionCount: > 0 })
            _pubSub.Publish(MemoryWriteEvent.Topic, new MemoryWriteEvent(address, Peek(address), value));

        if (_singleC64MemoryMap is { } c64MemoryMap)
        {
            c64MemoryMap.Write(address, value);
            return;
        }

        for (var i = 0; i < _devices.Count; i++)
        {
            var device = _devices[i];
            if (device.HandlesAddress(address))
            {
                device.Write(address, value);
                // Dummy store to ROM still updates last-data in VICE (store_dummy_c_bus).
                _lastBusValue = value;
                // VICE zero_store / ram_store_v_bus / colorram_store.
                if (device is not Vic20.Vic20ColorRam && IsVic20VBusAddress(address))
                    _vBusLastData = value;
                return;
            }
        }

        // Open-bus write: update last data, no backing store (VICE store_dummy_c_bus).
        _lastBusValue = value;
        if (UsesOpenVideoData(address) || IsUnclaimedVideoIo(address))
            _vBusLastData = value;
    }

    public byte Peek(ushort address)
    {
        if (_singleC64MemoryMap is { } c64MemoryMap)
        {
            return c64MemoryMap.Peek(address);
        }

        for (var i = 0; i < _devices.Count; i++)
        {
            var device = _devices[i];
            if (device.HandlesAddress(address))
                return device.Peek(address);
        }

        // Debugger peeks observe the correct latch without driving either bus.
        return UsesOpenVideoData(address) ? _vBusLastData : _lastBusValue;
    }

    /// <summary>
    /// Write through the selected address space, then apply the machine's modifier for the address.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// </summary>
    /// <param name="address">Destination of the physical transfer.</param>
    /// <param name="value">Byte driven by the CPU.</param>
    /// <returns>The effect of the modifier, or <see cref="CpuWriteEffect.None"/>.</returns>
    public CpuWriteEffect WriteCpu(ushort address, byte value)
    {
        Write(address, value);
        return _cpuWriteModifiers?.TryGetValue(address, out var modify) == true
            ? modify()
            : CpuWriteEffect.None;
    }

    public void RegisterDevice(IAddressSpace device)
    {
        lock (_lock)
        {
            _devices.Insert(0, device);
            RefreshFastPath();
        }
    }

    public void UnregisterDevice(IAddressSpace device)
    {
        lock (_lock)
        {
            _devices.Remove(device);
            RefreshFastPath();
        }
    }

    private void RefreshFastPath()
    {
        _singleC64MemoryMap = _devices.Count == 1 && _devices[0] is C64MemoryMap memoryMap
            ? memoryMap
            : null;
    }

    /// <summary>
    /// VICE <c>vic20memrom_kernal_read</c> / <c>basic_read</c> do not assign
    /// <c>vic20_cpu_last_data</c>; chargen_read does. Non-ROM devices always do.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector.
    /// The configured board can drive the latch on all of its mapped ROM reads.
    /// </summary>
    private bool DeviceReadUpdatesOpenBusLastData(IAddressSpace device, ushort address)
    {
        if (_romReadsDriveDataLatch || device is not RomDevice)
            return true;

        // Chargen window $8000-$8FFF (VIC-20) updates last-data; BASIC/KERNAL do not.
        return address is >= 0x8000 and <= 0x8FFF;
    }
}
