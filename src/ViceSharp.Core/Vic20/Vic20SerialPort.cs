using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;

namespace ViceSharp.Core.Vic20;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-fsdrive-filename. Supply the
/// pinned vic20/vic20.c serial trap sites and virtual drive slots to the shared
/// KERNAL serial implementation. The same server owns the live FSDRIVE state.
/// </summary>
internal sealed class Vic20SerialPort : IDevice
{
    private static readonly KernalSerialTrap.RomSite[] Sites =
    [
        new(0xEE2E, 0x20, 0xA0, 0xE4, KernalSerialTrap.Primitive.Attention),
        new(0xEE40, 0x20, 0x8D, 0xEF, KernalSerialTrap.Primitive.Attention),
        new(0xEE49, 0x78, 0x20, 0xA0, KernalSerialTrap.Primitive.Send),
        new(0xEF19, 0x78, 0xA9, 0x00, KernalSerialTrap.Primitive.Receive),
        new(0xE4B2, 0xAD, 0x1F, 0x91, KernalSerialTrap.Primitive.Ready),
    ];

    private readonly IecDrive _drive8;
    private readonly IecDrive _drive9;
    private int? _trueDriveUnit;
    private IBusEndpoint? _trueDriveEndpoint;

    /// <summary>Connect the shared traps to virtual IEC media on the existing legacy CPU path.</summary>
    internal Vic20SerialPort(Mos6502 cpu, IBus bus, IecDrive drive8, IecDrive drive9)
    {
        _drive8 = drive8;
        _drive9 = drive9;
        Server = new VirtualDriveServer(unit => unit switch
        {
            8 when _trueDriveUnit != 8 && _drive8.IsOnline => _drive8.DiskImage,
            9 when _trueDriveUnit != 9 && _drive9.IsOnline => _drive9.DiskImage,
            _ => null
        });
        Traps = new KernalSerialTrap(cpu, bus, Server, 0, 0xEEB2, Sites);
        cpu.SerialTrapHook = pc => (Server.HasDisk(8) || Server.HasDisk(9)) && Traps.TryHandle(pc);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-true-drive-iec.
    /// Connect VIA1 PA and VIA2 PCR to the shared IEC endpoint. Synchronize
    /// the drive at the current host source clock immediately before guest I/O.
    /// </summary>
    internal void ConnectTrueDrive(Via6522 via1, Via6522 via2, IBusEndpoint iec, int unit, Action synchronize)
    {
        if (_trueDriveUnit.HasValue)
            throw new InvalidOperationException("The VIC-20 serial port already has a true drive.");
        _trueDriveUnit = unit;
        _trueDriveEndpoint = iec;
        iec.Pull(IecInterSystemBus.Clk, low: true);
        var previousInput = via1.PortAInput;
        via1.PortAInput = () =>
        {
            int input = (previousInput?.Invoke() ?? 0x7E) & 0x7C;
            if (iec.ReadLine(IecInterSystemBus.Clk))
                input |= 0x01;
            if (iec.ReadLine(IecInterSystemBus.Data))
                input |= 0x02;
            if (!iec.ReadLine(IecInterSystemBus.Atn))
                input |= 0x80;
            return (byte)input;
        };
        via1.PortAReading += synchronize;
        via1.PortAOutputChanged += output =>
        {
            synchronize();
            iec.Pull(IecInterSystemBus.Atn, low: (output & 0x80) != 0);
        };
        via2.PeripheralControlWriting += pcr =>
        {
            if (pcr == via2.Peek((ushort)(via2.BaseAddress + 0x0C)))
                return;
            synchronize();
            // Pinned vic20via2.c store_pcr forces inputs and handshake modes high.
            iec.Pull(IecInterSystemBus.Clk, low: (pcr & 0x0C) != 0x0C || (pcr & 0x02) != 0);
            iec.Pull(IecInterSystemBus.Data, low: (pcr & 0xC0) != 0xC0 || (pcr & 0x20) != 0);
        };
    }

    /// <summary>2026-11-27, ac-vic20-native-public-ready-restore. Publish the exact host pulls with line notifications suspended.</summary>
    internal void RestoreNativeIecPulls(byte pulls)
    {
        var iec = _trueDriveEndpoint ?? throw new InvalidOperationException("The VIC-20 has no true-drive IEC endpoint.");
        iec.Pull(IecInterSystemBus.Clk, low: (pulls & 0x01) != 0);
        iec.Pull(IecInterSystemBus.Data, low: (pulls & 0x02) != 0);
        iec.Pull(IecInterSystemBus.Atn, low: (pulls & 0x80) != 0);
    }

    /// <inheritdoc />
    public DeviceId Id => new(0x0E20);

    /// <inheritdoc />
    public string Name => "VIC-20 virtual IEC serial port";

    /// <summary>Get the live filename workspace used by guest serial commands.</summary>
    internal VirtualDriveServer Server { get; }

    /// <summary>Get the shared command and channel owner for rollback.</summary>
    internal KernalSerialTrap Traps { get; }

    /// <inheritdoc />
    public void Reset()
    {
        _drive8.Reset();
        _drive9.Reset();
        Traps.Reset();
    }
}
