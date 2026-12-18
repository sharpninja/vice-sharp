using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;


/// <summary>
/// 2026-11-24, Phase E Step 1, TEST-VICE-001 ac-04.
/// The first difference in a compared window, with the half-cycle and
/// both observed values. An absent observation remains null.
/// </summary>
/// <param name="HalfCycle">The existing HalfCycle input.</param>
/// <param name="Field">The existing Field input.</param>
/// <param name="Managed">The existing Managed input.</param>
/// <param name="Native">The existing Native input.</param>
/// <remarks>2026-12-12: TEST-VICE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal sealed record C64ObserverDifference(long HalfCycle, string Field, object? Managed, object? Native);
