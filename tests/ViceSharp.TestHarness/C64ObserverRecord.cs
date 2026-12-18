using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;


/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04 and TR-CYCLE-001 ac-04.
/// One observed x64sc half-cycle in VICE_OBS wire order. A null data byte
/// is permitted only for an idle PHI2 with no observed access.
/// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras. Retain the ordered
/// additional reset transfers alongside their closing PHI2.
/// </summary>
/// <param name="HalfCycle">The existing HalfCycle input.</param>
/// <param name="Phase">The existing Phase input.</param>
/// <param name="Aec">The existing Aec input.</param>
/// <param name="Ba">The existing Ba input.</param>
/// <param name="Access">The existing Access input.</param>
/// <param name="Address">The existing Address input.</param>
/// <param name="Data">The existing Data input.</param>
/// <param name="InterruptMask">The existing InterruptMask input.</param>
/// <param name="Stolen">The existing Stolen input.</param>
/// <param name="Clock">The existing Clock input.</param>
/// <param name="ResetTransfers">The existing ResetTransfers input.</param>
/// <remarks>2026-12-12: FR-VICE-001 (ac-04); TEST-VICE-001 (ac-04, ac-ordered-reset-bus-extras); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal readonly record struct C64ObserverRecord(
    long HalfCycle, ClockPhase Phase, bool Aec, bool Ba, C64ObserverAccess Access,
    ushort Address, byte? Data, byte InterruptMask, bool Stolen, ulong Clock,
    IReadOnlyList<C64ObserverRawAccess>? ResetTransfers = null);
