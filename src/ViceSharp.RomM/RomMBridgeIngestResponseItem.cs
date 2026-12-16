using System.Text.Json.Serialization;

namespace ViceSharp.RomM;

/// <summary>TR-ROMM-JSON-001. One item in a csdb-bridge ingest response.</summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CSDB-001/ac-04. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed class RomMBridgeIngestResponseItem
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

