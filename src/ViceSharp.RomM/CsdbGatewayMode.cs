namespace ViceSharp.RomM;

/// <summary>FR-CSDB-001 (AC-CSDB-06). Which CSDb gateway a head should use.</summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CSDB-001/ac-04. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public enum CsdbGatewayMode
{
    /// <summary>Co-located ingest (the RomM roms root is locally writable).</summary>
    Local = 0,

    /// <summary>The csdb-bridge sidecar (roms root not locally writable; e.g. Xbox).</summary>
    Bridge = 1,
}

