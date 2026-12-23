using System.Runtime.InteropServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Core.Vic20;

/// <summary>
/// VIC-20 system RAM with expansion-aware mapping.
/// Only <see cref="Vic20MemoryLayout.IsInstalledRam"/> regions are claimed on the
/// bus. Uninstalled BLK0 falls through to the board's video-bus window;
/// uninstalled BLK1/2/3/5 fall through to the CPU data latch.
/// </summary>
/// <remarks>FR-VIC20-002. Expansion uses xvic-compatible <see cref="Vic20RamBlocks"/>.</remarks>
/// <remarks>2026-12-18: FR-VIC20-002/ac-blk0-open-video-bus documents the two open-bus sources.</remarks>
public sealed class Vic20SystemRam : IMemory
{
    private readonly byte[] _memory = new byte[65536];
    private Vic20RamBlocks _ramBlocks;
    private ViceStartupRandom? _startupRandom;
    private ulong _startupSeed;
    private long _lastPowerUpClock;

    public Vic20SystemRam(Vic20ExpansionKind expansion = Vic20ExpansionKind.Unexpanded)
        : this(Vic20MemoryLayout.ToBlocks(expansion))
    {
    }

    public Vic20SystemRam(Vic20RamBlocks ramBlocks)
    {
        _ramBlocks = ramBlocks;
        Id = new DeviceId(0x0101);
        Reset();
    }

    public DeviceId Id { get; }
    public string Name => "VIC-20 system RAM";
    public Span<byte> Span => _memory;

    /// <summary>Installed expansion blocks (xvic RAMBlock0/1/2/3/5).</summary>
    public Vic20RamBlocks RamBlocks => _ramBlocks;

    /// <summary>
    /// Legacy preset view of <see cref="RamBlocks"/> when the map matches a
    /// named pack; custom combinations report <see cref="Vic20ExpansionKind.Unexpanded"/>.
    /// Prefer <see cref="RamBlocks"/> for custom maps.
    /// </summary>
    public Vic20ExpansionKind Expansion => Vic20MemoryLayout.ToExpansionKind(_ramBlocks);

    /// <inheritdoc />
    /// <remarks>
    /// Uninstalled expansion is not claimed so the bus can implement VICE last-data
    /// open bus. Installed base/expansion RAM is normal R/W.
    /// </remarks>
    public bool HandlesAddress(ushort address)
        => Vic20MemoryLayout.IsInstalledRam(_ramBlocks, address);

    public byte Read(ushort address) => _memory[address];

    public byte Peek(ushort address) => _memory[address];

    public void Write(ushort address, byte value) => _memory[address] = value;

    /// <summary>
    /// Power-on fill matching VICE VIC-20 factory RAM init
    /// (<c>ram.c</c>: RAMInitStartValue=255, RAMInitValueInvert=1, offset=0):
    /// alternating <c>0xFF</c>/<c>0x00</c> by address byte. Open-bus regions are
    /// not claimed on the bus; values written here are unused for uninstalled BLK.
    /// </summary>
    public void Reset()
    {
        // VICE vic20 factory: start_value=255, value_invert=1 => FF,00,FF,00,...
        for (var i = 0; i < _memory.Length; i++)
            _memory[i] = (byte)((i & 1) == 0 ? 0xFF : 0x00);
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Capture the PCG context beside the physical RAM image.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct PowerState(ulong Seed, ulong State, long LastPowerClock);

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Set up this machine's independent VICE stream.</summary>
    internal void ConnectStartupRandom(ulong seed)
    {
        _startupSeed = seed;
        _startupRandom = new ViceStartupRandom(seed);
        _lastPowerUpClock = 0;
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Capture the exact continuation if connected to a board.</summary>
    internal PowerState? CapturePowerState() => _startupRandom is { } random
        ? new(_startupSeed, random.State, _lastPowerUpClock) : null;

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Restore the saved continuation without another draw.</summary>
    internal void RestorePowerState(PowerState state)
    {
        var random = _startupRandom ?? throw new InvalidOperationException("VIC-20 power replay requires a seeded board.");
        _startupSeed = state.Seed;
        _lastPowerUpClock = state.LastPowerClock;
        random.State = state.State;
    }

    /// <summary>
    /// 2026-12-19, TR-DET-001 ac-vic20-seeded-power-up-ram.
    /// Use the pinned xvic fill order and same-clock guard. A disabled VFLI
    /// expansion still consumes the draws made by mem_powerup.
    /// </summary>
    internal bool PowerUp(long sourceClock)
    {
        if (_lastPowerUpClock == sourceClock)
            return false;

        var random = _startupRandom ?? throw new InvalidOperationException("VIC-20 power-up requires a seeded board.");
        var lower = _memory.AsSpan(0, 0x8000);
        for (var address = 0; address < lower.Length; address++)
            lower[address] = (byte)((address & 1) == 0 ? 0xFF : 0x00);
        random.ApplyRamBitFlips(lower);
        random.DiscardRamFill(0x4000);
        _memory.AsSpan(0x8000).Clear();
        _lastPowerUpClock = sourceClock;
        return true;
    }

    /// <summary>Force a store regardless of expansion (ROM load / factory only).</summary>
    public void LoadBytes(ushort startAddress, ReadOnlySpan<byte> data)
    {
        for (var i = 0; i < data.Length; i++)
            _memory[startAddress + i] = data[i];
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Install VIC20MEM's memory map and
    /// physical base and expansion RAM without driving the CPU data latch.
    /// </summary>
    internal void RestoreNativeRam(Vic20RamBlocks banks, ReadOnlySpan<byte> physicalRam)
    {
        if (physicalRam.Length != _memory.Length)
            throw new ArgumentException("VIC-20 RAM backing must cover the entire physical address space.", nameof(physicalRam));
        _ramBlocks = banks;
        physicalRam[..0x0400].CopyTo(_memory);
        physicalRam.Slice(0x1000, 0x1000).CopyTo(_memory.AsSpan(0x1000));
        CopyBank(Vic20RamBlocks.Blk0, 0x0400, 0x0C00, physicalRam);
        CopyBank(Vic20RamBlocks.Blk1, 0x2000, 0x2000, physicalRam);
        CopyBank(Vic20RamBlocks.Blk2, 0x4000, 0x2000, physicalRam);
        CopyBank(Vic20RamBlocks.Blk3, 0x6000, 0x2000, physicalRam);
        CopyBank(Vic20RamBlocks.Blk5, 0xA000, 0x2000, physicalRam);
    }

    /// <summary>2026-11-28, FR-VIC20-002 ac-02. Copy saved RAM for each enabled expansion bank.</summary>
    private void CopyBank(Vic20RamBlocks bank, int offset, int length, ReadOnlySpan<byte> physicalRam)
    {
        if ((_ramBlocks & bank) != Vic20RamBlocks.None)
            physicalRam.Slice(offset, length).CopyTo(_memory.AsSpan(offset));
    }

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-03. Restore the exact prior bank map and all backing bytes.</summary>
    internal Action CaptureNativeRollback()
    {
        var banks = _ramBlocks;
        var image = _memory.ToArray();
        return () =>
        {
            _ramBlocks = banks;
            image.CopyTo(_memory, 0);
        };
    }
}
