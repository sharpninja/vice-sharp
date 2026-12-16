using System.Globalization;

namespace ViceSharp.Tests.Shared;

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
/// Fields parsed directly from one immutable VICE observation record.
/// Only the C64 comparison projection accepts absent idle PHI2 data.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record ObservationWireRecord(long HalfCycle, string Phase, bool Aec, bool Ba, string Access,
    ushort Address, byte? Data, byte InterruptMask, bool StolenCycle, ulong Clock);
