namespace ViceSharp.Library.ViewModels;

/// <summary>FR-ROMM-CONN-001. How a RomM authentication credential was obtained.</summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-CONN-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public enum RomMAuthMode
{
    /// <summary>A Client API Token entered by the user.</summary>
    ClientToken = 0,

    /// <summary>An OAuth password-grant session (auto-refreshed).</summary>
    OAuthPassword = 1,

    /// <summary>A token obtained through the device-pairing flow.</summary>
    DevicePair = 2,

    /// <summary>
    /// AC-CONN-07. Auto-provisioned from a csdb-bridge on the same subnet (GET /romm/v1/connection): the
    /// bridge ensured a RomM user for the Xbox user id, logged in as that user, and returned a PER-USER
    /// access token (never the admin token). The client did not have to pair or type anything; it uses
    /// <see cref="RomMConnection.Token"/> as a bearer and re-requests the endpoint when the token expires.
    /// </summary>
    SubnetShared = 3,
}

