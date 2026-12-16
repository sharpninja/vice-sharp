namespace ViceSharp.TestHarness;

/// <summary>
/// The first difference between two half-cycle states: which half-cycle, which field, both values formatted the way the
/// comparator formats them, and a message that names the half-cycle.
/// </summary>
/// <remarks>2026-12-12, TR-CYCLE-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class HalfCycleMismatch
{
    /// <summary>Half-cycle index of the difference.</summary>
    public long HalfCycle { get; init; }
    /// <summary>Name of the first differing field in the fixed comparison order.</summary>
    public string Field { get; init; } = "";
    /// <summary>Managed value, formatted.</summary>
    public string Managed { get; init; } = "";
    /// <summary>Native value, formatted.</summary>
    public string Native { get; init; } = "";
    /// <summary>Human-readable summary naming the half-cycle, the field and both values.</summary>
    public string Message { get; init; } = "";
}
