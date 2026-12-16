namespace ViceSharp.RomM;

/// <summary>
/// TR-ROMM-JSON-001. Request body for POST/DELETE /api/collections/{id}/roms (application/json).
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-COLLECT-001/ac-06. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed class RomMCollectionRomsPayload
{
    public List<int> RomIds { get; set; } = new();
}

