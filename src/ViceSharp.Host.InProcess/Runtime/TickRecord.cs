using System.Linq;
using ViceSharp.Abstractions;

namespace ViceSharp.Host.Runtime;

/// <summary>One captured tick: a completed CPU instruction, the memory write-deltas that
/// occurred during it, and a snapshot of each stateful chip's full state (empty when no
/// stateful chips are wired).</summary>
/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed record TickRecord(CpuInstructionCompletedEvent Registers, TickMemoryWrite[] Writes, byte[] ChipState);
