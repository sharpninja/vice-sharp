namespace ViceSharp.Library.ViewModels;

/// <summary>
/// FR-ROMM-CONN-001 (AC-CONN-02). Exchanges a device-pairing code for a token. The actual exchange
/// (RomM endpoint or bridge) is a head/config detail behind this seam so the coordinator stays portable
/// and testable.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-CONN-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public interface IRomMPairingExchange
{
    /// <summary>Exchanges a pairing code for a bearer token.</summary>
    /// <param name="baseUrl">The RomM server base URL.</param>
    /// <param name="code">The pairing code shown on the device.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<string> ExchangeAsync(string baseUrl, string code, CancellationToken cancellationToken = default);
}

