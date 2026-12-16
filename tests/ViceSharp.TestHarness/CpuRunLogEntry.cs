using System.Globalization;

namespace ViceSharp.TestHarness;


/// <summary>
/// One per-cycle CPU-state record of a lockstep run log (TR-LOCKSTEP-VSF-001): the
/// master-cycle counter plus the full 6502 register file at that cycle boundary,
/// captured BEFORE the cycle executes.
/// </summary>
/// <param name="Cycle">Master-cycle counter (0 = the resume point, before any step).</param>
/// <param name="PC">Program counter.</param>
/// <param name="A">Accumulator.</param>
/// <param name="X">X index register.</param>
/// <param name="Y">Y index register.</param>
/// <param name="S">Stack pointer.</param>
/// <param name="P">Processor status flags.</param>
/// <remarks>2026-12-12: TR-DET-001/ac-1. Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract; this documentation does not claim acceptance.</remarks>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Extracted into its matching file with declaration tokens, public contract, layout and existing documentation retained; no behavior or acceptance change.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct CpuRunLogEntry(long Cycle, ushort PC, byte A, byte X, byte Y, byte S, byte P);
