namespace ViceSharp.TestHarness;

/// <summary>
/// The CPU bus access of one half-cycle as the Phase 4 field set names it (PLAN-VICE-IMMUTABLE-001).
/// </summary>
/// <remarks>2026-12-12, TR-CYCLE-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public enum HalfCycleBusAccess
{
    /// <summary>No CPU access on this half-cycle.</summary>
    None,
    /// <summary>The CPU read the bus.</summary>
    Read,
    /// <summary>The CPU wrote the bus.</summary>
    Write
}
