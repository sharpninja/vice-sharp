using System.Text.Json.Serialization;

namespace ViceSharp.RomM;

/// <summary>TR-ROMM-JSON-001. The csdb-bridge ingest request body (POST /csdb/v1/ingest).</summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CSDB-001/ac-04. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed class RomMBridgeIngestRequest
{
    [JsonPropertyName("items")]
    public List<RomMBridgeIngestItem> Items { get; set; } = new();

    [JsonPropertyName("force")]
    public bool Force { get; set; }
}

