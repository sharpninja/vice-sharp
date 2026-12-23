using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;

namespace ViceSharp.Chips.Serial;

/// <summary>
/// VICE-faithful KERNAL serial-bus traps for Commodore machines (the "virtual device
/// traps" used when True Drive is OFF). It is a direct port of
/// native/vice/vice/src/serial/serial-trap.c plus the C64 trap table in
/// src/c64/c64.c: the five low-level KERNAL serial primitives (LISTEN, talk
/// secondary, send byte, receive byte, "serial ready") are intercepted at their
/// ROM entry points and serviced by a host-side <see cref="VirtualDriveServer"/>
/// instead of bit-banging the IEC lines. This makes LOAD"$",8 / LOAD"*",8,1 /
/// LOAD"NAME",8 work without the real serial protocol, exactly as VICE does.
///
/// The legacy instruction hook uses mounted virtual media to select a device.
/// The clocked ROM registry uses explicit trap device flags and patches an
/// instruction-only copy of the KERNAL when a supported device is enabled.
/// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-fsdrive-filename. Share the serial
/// primitives and accept the machine's ROM addresses and signatures as parameters.
/// </summary>
public sealed class KernalSerialTrap
{
    // Zero-page locations (C64/VIC20/C128 KERNAL).
    private const ushort Bsour = 0x95;       // buffered character for the serial bus
    private const ushort StRegister = 0x90;  // KERNAL status byte (ST)
    private const ushort TmpIn = 0xA4;        // serial input temp (C64: serial_trap_init(0xa4))
    private const ushort KernalStart = 0xE000;
    private const byte TrapOpcode = 0x02;

    // Command nibbles on the bus under attention.
    private const byte Listen = 0x20;
    private const byte Talk = 0x40;
    private const byte Secondary = 0x60;
    private const byte Close = 0xE0;
    private const byte Open = 0xF0;
    private const byte Unlisten = 0x3F;
    private const byte Untalk = 0x5F;
    private const byte DeviceMask = 0x0F;

    // 6502 processor-status flag bits.
    private const byte FlagCarry = 0x01;
    private const byte FlagZero = 0x02;
    private const byte FlagInterrupt = 0x04;
    private const byte FlagNegative = 0x80;

    private readonly Mos6502 _cpu;
    private readonly IBus _bus;
    private readonly VirtualDriveServer _server;
    private readonly RomSite[] _traps;
    private readonly ushort _resumeAddress;
    private readonly ushort _romTrapDriveMask;
    private readonly ushort _minAddress;
    private readonly ushort _maxAddress;

    private byte _trapDevice;
    private byte _trapSecondary;
    private int _activeDevice = -1;

    /// <summary>2026-11-27, ac-vic20-native-fsdrive-filename. The shared serial primitives named by the board's ROM table.</summary>
    internal enum Primitive { Attention, Send, Receive, Ready }

    /// <summary>2026-11-27, ac-vic20-native-fsdrive-filename. Original ROM signature and its shared handler.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct RomSite(ushort Address, byte Check0, byte Check1, byte Check2, Primitive Operation);

    /// <summary>2026-11-27, ac-vic20-native-fsdrive-filename. Preserve the C64 table from pinned c64/c64.c.</summary>
    private static readonly RomSite[] C64Sites =
    [
        new(0xED24, 0x20, 0x97, 0xEE, Primitive.Attention),
        new(0xED37, 0x20, 0x8E, 0xEE, Primitive.Attention),
        new(0xED41, 0x20, 0x97, 0xEE, Primitive.Send),
        new(0xEE14, 0xA9, 0x00, 0x85, Primitive.Receive),
        new(0xEEA9, 0xAD, 0x00, 0xDD, Primitive.Ready),
    ];

    public KernalSerialTrap(Mos6502 cpu, IBus bus, VirtualDriveServer server)
        : this(cpu, bus, server, 0)
    {
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Bind the clocked registry to the machine's independent device enable flags.
    /// </summary>
    internal KernalSerialTrap(Mos6502 cpu, IBus bus, VirtualDriveServer server, ushort romTrapDriveMask)
        : this(cpu, bus, server, romTrapDriveMask, 0xEDAB, C64Sites)
    {
    }

    /// <summary>2026-11-27, ac-vic20-native-fsdrive-filename. Bind the original ROM sites and successful resume address for the board.</summary>
    internal KernalSerialTrap(Mos6502 cpu, IBus bus, VirtualDriveServer server, ushort romTrapDriveMask,
        ushort resumeAddress, ReadOnlySpan<RomSite> sites)
    {
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(server);

        _cpu = cpu;
        _bus = bus;
        _server = server;
        _romTrapDriveMask = (ushort)(romTrapDriveMask & 0x0F00);
        _resumeAddress = resumeAddress;
        _traps = sites.ToArray();

        _minAddress = ushort.MaxValue;
        _maxAddress = ushort.MinValue;
        foreach (var trap in _traps)
        {
            if (trap.Address < _minAddress) _minAddress = trap.Address;
            if (trap.Address > _maxAddress) _maxAddress = trap.Address;
        }
    }

    /// <summary>Reset all trap and virtual-drive state (called on machine reset).</summary>
    public void Reset()
    {
        _trapDevice = 0;
        _trapSecondary = 0;
        _activeDevice = -1;
        _server.Reset();
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. Native restore rollback image of the virtual trap.</summary>
    internal sealed record Checkpoint(byte Device, byte Secondary, int ActiveDevice, VirtualDriveServer.Checkpoint Server);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. Capture the command latches and channel data.</summary>
    internal Checkpoint CaptureCheckpoint() => new(_trapDevice, _trapSecondary, _activeDevice, _server.CaptureCheckpoint());

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. Resume the specific device and secondary address.</summary>
    internal void RestoreCheckpoint(Checkpoint checkpoint)
    {
        _server.RestoreCheckpoint(checkpoint.Server);
        _trapDevice = checkpoint.Device;
        _trapSecondary = checkpoint.Secondary;
        _activeDevice = checkpoint.ActiveDevice;
    }

    /// <summary>
    /// CPU instruction-boundary hook. Invoked with the address about to be
    /// fetched. Returns true when a serial routine was serviced (the handler has
    /// already set PC to the KERNAL resume point and the trapped instruction must
    /// be skipped), false to let the CPU execute the original instruction.
    /// </summary>
    public bool TryHandle(ushort pc)
    {
        if (FindTrap(pc) is not { } trap)
            return false;

        // The prefetch shortcut checks the unmodified ROM signature without I/O side effects.
        if (!MatchesOriginalSignature(trap))
            return false;

        return ServiceTrap(trap, mapped: false);
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Apply VICE's three signature checks to a fresh private KERNAL fetch image.
    /// </summary>
    internal void InstallRomPatches(byte[] fetchRom)
    {
        if (_romTrapDriveMask == 0)
            return;

        foreach (var trap in _traps)
        {
            var offset = trap.Address - KernalStart;
            if (fetchRom[offset] == trap.Check0 && fetchRom[offset + 1] == trap.Check1 &&
                fetchRom[offset + 2] == trap.Check2)
                fetchRom[offset] = TrapOpcode;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-handled/ac-trap-substitute.
    /// Dispatch a fetched trap by PC. A declined handler returns the packed
    /// original instruction. An unknown address returns the JAM sentinel.
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-rom-trap-admission.
    /// VIC-20 may use the currently attached virtual media rather than a fixed C64 drive mask.
    /// </summary>
    internal uint DispatchRomTrap(ushort pc, bool mapped = true)
    {
        if (FindTrap(pc) is not { } trap)
            return uint.MaxValue;
        return ServiceTrap(trap, mapped) ? 0 : (uint)(trap.Check0 | trap.Check1 << 8 | trap.Check2 << 16);
    }

    /// <summary>2026-12-19, ac-jam-rom-trap-admission. Expose the patch only at an exact registered ROM signature.</summary>
    internal bool HasOriginalTrapSignature(ushort pc) => FindTrap(pc) is { } trap && MatchesOriginalSignature(trap);

    /// <summary>2026-12-19, ac-jam-rom-trap-admission. Check original ROM through its unmodified peek view.</summary>
    private bool MatchesOriginalSignature(RomSite trap) =>
        _bus.Peek(trap.Address) == trap.Check0 && _bus.Peek((ushort)(trap.Address + 1)) == trap.Check1
        && _bus.Peek((ushort)(trap.Address + 2)) == trap.Check2;

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Resolve a PC against the common serial trap definitions.
    /// </summary>
    private RomSite? FindTrap(ushort pc)
    {
        if (pc < _minAddress || pc > _maxAddress)
            return null;
        for (var i = 0; i < _traps.Length; i++)
        {
            if (_traps[i].Address == pc)
                return _traps[i];
        }
        return null;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-handled.
    /// Run the shared serial primitive and commit its resume PC on success.
    /// </summary>
    private bool ServiceTrap(RomSite trap, bool mapped)
    {
        bool handled = trap.Operation switch
        {
            Primitive.Attention => Attention(mapped),
            Primitive.Send => Send(mapped),
            Primitive.Receive => Receive(mapped),
            Primitive.Ready => Ready(mapped),
            _ => throw new InvalidOperationException("The serial trap has no handler.")
        };
        if (handled)
            _cpu.PC = _resumeAddress;
        return handled;
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Mapped traps use the configured virtual drive flags. The legacy hook uses media presence.
    /// </summary>
    private bool DeviceUsesTraps(int device, bool mapped)
    {
        if (device < 8 || device > 11)
            return false;
        return mapped ? (_romTrapDriveMask & (1 << device)) != 0 : _server.HasDisk(device);
    }

    // serial_trap_attention()
    private bool Attention(bool mapped)
    {
        var iecdata = _bus.Read(Bsour);

        if (iecdata is Unlisten or Untalk)
        {
            // transfer ends
        }
        else if ((iecdata & 0xF0) == Open || (iecdata & 0xF0) == Close)
        {
            // open/close for the current ActiveDevice
        }
        else if ((iecdata & 0xF0) == Listen || (iecdata & 0xF0) == Talk)
        {
            _activeDevice = iecdata & DeviceMask;
        }

        { if (TryAttentionPhase35(ref @iecdata, ref @mapped, out var returnedValueAtCall35)) return returnedValueAtCall35; }

        ClearCarry();
        ClearInterrupt();
        return true;
    }

    // send_listen_talk_secondary()
    private void SendListenTalkSecondary(byte b)
    {
        _trapSecondary = b;
        switch (_trapDevice & 0xF0)
        {
            case Listen:
            case Talk:
                SetStatus(_server.ListenTalk(_trapDevice, _trapSecondary));
                break;
        }
    }

    // serial_trap_send()
    private bool Send(bool mapped)
    {
        if (!DeviceUsesTraps(_activeDevice, mapped))
            return false;

        if (_trapSecondary == 0)
            SendListenTalkSecondary(Secondary + 0);

        var iecdata = _bus.Read(Bsour);
        SetStatus(_server.Write(_trapDevice, _trapSecondary, iecdata));

        ClearCarry();
        ClearInterrupt();
        return true;
    }

    // serial_trap_receive()
    private bool Receive(bool mapped)
    {
        if (!DeviceUsesTraps(_activeDevice, mapped))
            return false;

        if (_trapSecondary == 0)
            SendListenTalkSecondary(Secondary + 0);

        var (data, status) = _server.Read(_trapDevice, _trapSecondary);
        SetStatus(status);

        _bus.Write(TmpIn, data);

        // Set registers exactly as the KERNAL ACPTR routine would.
        _cpu.A = data;
        SetSign((data & 0x80) != 0);
        SetZero(data == 0);
        ClearCarry();
        ClearInterrupt();
        return true;
    }

    // serial_trap_ready()
    private bool Ready(bool mapped)
    {
        if (!DeviceUsesTraps(_activeDevice, mapped))
            return false;

        _cpu.A = 1;
        SetSign(false);
        SetZero(false);
        ClearInterrupt();
        return true;
    }

    private void SetStatus(byte status)
        => _bus.Write(StRegister, (byte)(_bus.Read(StRegister) | status));

    private void ClearCarry() => _cpu.P &= unchecked((byte)~FlagCarry);

    private void ClearInterrupt() => _cpu.P &= unchecked((byte)~FlagInterrupt);

    private void SetSign(bool on)
        => _cpu.P = on ? (byte)(_cpu.P | FlagNegative) : (byte)(_cpu.P & unchecked((byte)~FlagNegative));

    private void SetZero(bool on)
        => _cpu.P = on ? (byte)(_cpu.P | FlagZero) : (byte)(_cpu.P & unchecked((byte)~FlagZero));


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Attention operations and their original early-return boundary.</summary>
    private bool TryAttentionPhase35(ref byte @iecdata, ref bool @mapped, out bool returnedValue35)
    {
        returnedValue35 = default;
        if (!DeviceUsesTraps(_activeDevice, mapped))
        {
            if (iecdata is Unlisten or Untalk)
                _activeDevice = 0;
            { returnedValue35 = false; return true; }
        }

        if (iecdata == Unlisten)
        {
            SetStatus(_server.Unlisten(_trapDevice, _trapSecondary));
            _activeDevice = 0;
        }
        else if (iecdata == Untalk)
        {
            _server.Untalk(_trapDevice, _trapSecondary);
            _activeDevice = 0;
        }
        else
        {
            switch (iecdata & 0xF0)
            {
                case Listen:
                case Talk:
                    _trapDevice = iecdata;
                    _trapSecondary = 0;
                    break;
                case Secondary:
                    SendListenTalkSecondary(iecdata);
                    break;
                case Close:
                    _trapSecondary = iecdata;
                    SetStatus(_server.Close(_trapDevice, _trapSecondary));
                    break;
                case Open:
                    _trapSecondary = iecdata;
                    _server.Open(_trapDevice, _trapSecondary);
                    break;
            }
        }

        if (!_server.HasDisk(_trapDevice))
            SetStatus(0x80);
        return false;
    }
}
