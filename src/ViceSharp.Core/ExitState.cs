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

// ARCH-TESTBENCH-001 / CLI-LAUNCHER-001: minimal debugcart device (or equivalent) for harness smoke.
// $D7FF write triggers exit signaling (pattern from debugcart.c:74). Registered on bus in launcher
// entry for C64 topology when -debugcart supplied. Enables process-level testbench exit codes.
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class ExitState
{
    public bool Requested { get; set; }
    public int Code { get; set; }
}
