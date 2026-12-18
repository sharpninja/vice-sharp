namespace ViceSharp.Library.ViewModels;

/// <summary>
/// FR-ROMM-CONN-001 (AC-CONN-02). Runs the device-pairing exchange and persists the resulting connection
/// through the store so the device stays paired.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-CONN-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public sealed class RomMPairingCoordinator
{
    private readonly IRomMPairingExchange _exchange;
    private readonly IRomMConnectionStore _store;

    /// <summary>Creates the coordinator.</summary>
    /// <param name="exchange">The pairing-code exchange.</param>
    /// <param name="store">The connection store.</param>
    public RomMPairingCoordinator(IRomMPairingExchange exchange, IRomMConnectionStore store)
    {
        _exchange = exchange ?? throw new ArgumentNullException(nameof(exchange));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>
    /// AC-CONN-02. Exchanges <paramref name="code"/> for a token, persists the connection, and returns it.
    /// </summary>
    /// <param name="baseUrl">The RomM server base URL.</param>
    /// <param name="code">The pairing code.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    public async Task<RomMConnection> PairAsync(string baseUrl, string code, CancellationToken cancellationToken = default)
    {
        string token = await _exchange.ExchangeAsync(baseUrl, code, cancellationToken).ConfigureAwait(false);
        var connection = new RomMConnection(baseUrl, RomMAuthMode.DevicePair, token);
        await _store.SaveAsync(connection, cancellationToken).ConfigureAwait(false);
        return connection;
    }
}
