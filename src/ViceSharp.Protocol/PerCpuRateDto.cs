namespace ViceSharp.Protocol;

/// <summary>One CPU's speed entry on the status surface: its label, its effective rate (its own
/// executed-cycle delta over wall time), and that as a percent of its own target clock.</summary>
/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record PerCpuRateDto(string Label, double EffectiveClockHz, double EffectiveClockPercent);
