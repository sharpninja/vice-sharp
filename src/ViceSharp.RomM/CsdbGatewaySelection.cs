namespace ViceSharp.RomM;

/// <summary>
/// FR-CSDB-001 (AC-CSDB-06). Selects the CSDb gateway from configuration: use the co-located
/// <see cref="LocalCsdbGateway"/> when the RomM roms root exists and is writable, otherwise the
/// <see cref="BridgeCsdbGateway"/>.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CSDB-001/ac-04. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public static class CsdbGatewaySelection
{
    /// <summary>Picks the gateway mode for the given local RomM roms root.</summary>
    /// <param name="localRomsRoot">The local RomM roms root path, or <c>null</c> when unavailable.</param>
    public static CsdbGatewayMode Select(string? localRomsRoot)
    {
        if (string.IsNullOrWhiteSpace(localRomsRoot) || !Directory.Exists(localRomsRoot))
        {
            return CsdbGatewayMode.Bridge;
        }

        return CanWrite(localRomsRoot) ? CsdbGatewayMode.Local : CsdbGatewayMode.Bridge;
    }

    private static bool CanWrite(string directory)
    {
        try
        {
            string probe = Path.Combine(directory, ".vs-romm-write-probe");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
