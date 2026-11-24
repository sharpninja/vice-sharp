using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, Phase E Step 1, TR-VICE-ORACLE-001 ac-03.
/// The access kinds emitted by the immutable x64sc observer.
/// </summary>
internal enum C64ObserverAccess
{
    Idle,
    Read,
    Write,
    Dummy
}

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04 and TR-CYCLE-001 ac-04.
/// One observed x64sc half-cycle in VICE_OBS wire order. A null data byte
/// is permitted only for an idle PHI2 with no observed access.
/// </summary>
internal readonly record struct C64ObserverRecord(
    long HalfCycle, ClockPhase Phase, bool Aec, bool Ba, C64ObserverAccess Access,
    ushort Address, byte? Data, byte InterruptMask, bool Stolen, ulong Clock);

/// <summary>
/// 2026-11-24, Phase E Step 1, TEST-VICE-001 ac-04.
/// The first difference in a compared window, with the half-cycle and
/// both observed values. An absent observation remains null.
/// </summary>
internal sealed record C64ObserverDifference(long HalfCycle, string Field, object? Managed, object? Native);
