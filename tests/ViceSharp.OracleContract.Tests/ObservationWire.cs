using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>
/// Phase C step 1 observation record, as received from an external wrapper before any comparison.
/// Every field is nullable so a missing field is representable and is never defaulted or inferred.
/// FR-VICE-001 AC4; TR-VICE-ORACLE-001 AC3/AC5; TEST-VICE-001 AC4. See OBSERVATION-RECORD-SLICE.md.
/// </summary>
/// <param name="HalfCycle">Zero-based half-cycle index since the observed reset.</param>
/// <param name="Phase">Clock phase of the half-cycle: PHI1 or PHI2.</param>
/// <param name="Aec">Address enable control line level (true = high).</param>
/// <param name="Ba">Bus available line level (true = high).</param>
/// <param name="Access">Bus access kind: read, write, idle or dummy.</param>
/// <param name="Address">16-bit bus address.</param>
/// <param name="Data">8-bit data bus value; required for every access kind (fail closed, never inferred).</param>
/// <param name="InterruptMask">VICE enum cpu_int pending mask (interrupt.h: IK_NMI 1 to IK_IRQPEND 64), 0 to 0x7F.</param>
/// <param name="StolenCycle">True when the CPU is held off the bus in this half-cycle.</param>
/// <param name="Clock">VICE CLOCK (types.h: uint64_t) at this half-cycle.</param>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed record ObservationWire(long? HalfCycle, string? Phase, bool? Aec, bool? Ba, string? Access,
    int? Address, int? Data, int? InterruptMask, bool? StolenCycle, ulong? Clock);
