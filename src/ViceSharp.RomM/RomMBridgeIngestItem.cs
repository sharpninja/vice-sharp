using System.Text.Json.Serialization;

namespace ViceSharp.RomM;

/// <summary>
/// TR-ROMM-JSON-001. One entry in a csdb-bridge ingest request. The bridge (ASP.NET) binds camelCase,
/// so the property names are pinned with <see cref="JsonPropertyNameAttribute"/> to override the
/// context's SnakeCaseLower policy.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CSDB-001/ac-04. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed class RomMBridgeIngestItem
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = string.Empty;

    [JsonPropertyName("csdbId")]
    public int CsdbId { get; set; }
}

