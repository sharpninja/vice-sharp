using System.Linq;
using ViceSharp.Abstractions;

namespace ViceSharp.Host.Runtime;

/// <summary>One memory write captured for time-travel: the address and the byte that was
/// there BEFORE the write (so it can be reverse-applied to undo the write).</summary>
/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct TickMemoryWrite(ushort Address, byte OldValue);
