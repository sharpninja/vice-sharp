namespace ViceSharp.Protocol;

/// <summary>One IEC line's live state for the bus monitor: the signal name, its resolved level
/// (high = released), and a display string of the endpoints pulling it low (empty when released).</summary>
/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record IecBusLineDto(string Signal, bool IsHigh, string Pullers);
