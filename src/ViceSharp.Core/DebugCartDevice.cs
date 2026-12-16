using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Vic;
using ViceSharp.Chips.VicIi;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Tape;
using ViceSharp.Core.Vic20;
using ViceSharp.Core.Wiring;
using ViceSharp.Peripherals.C64;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class DebugCartDevice : IAddressSpace, IDevice
{
    private readonly ExitState _exit;

    public DebugCartDevice(ExitState exit)
    {
        _exit = exit;
        Id = new DeviceId(0xD7C0DE);
        Name = "DebugCart (ARCH-TESTBENCH-001)";
    }

    public DeviceId Id { get; }
    public string Name { get; }

    public void Reset() { }

    public bool HandlesAddress(ushort address) => address == 0xD7FF;

    public byte Read(ushort address) => 0xFF;
    public byte Peek(ushort address) => 0xFF;

    public void Write(ushort address, byte value)
    {
        if (address == 0xD7FF && !_exit.Requested)
        {
            _exit.Requested = true;
            _exit.Code = value;
        }
    }
}
