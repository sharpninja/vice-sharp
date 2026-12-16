namespace ViceSharp.Library.ViewModels;

/// <summary>
/// FR-ROMM-CONN-001. A persisted RomM connection: the server base URL, how its credential was obtained,
/// the credential itself, and (for OAuth-password / bridge-provisioned connections) the username to log
/// in with.
/// </summary>
/// <param name="BaseUrl">The RomM server base URL.</param>
/// <param name="AuthMode">How the credential was obtained.</param>
/// <param name="Token">The bearer token, or the password for OAuth-password / bridge-provisioned modes.</param>
/// <param name="Username">The login username for OAuth-password / bridge-provisioned modes; else <c>null</c>.</param>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-CONN-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public sealed record RomMConnection(string BaseUrl, RomMAuthMode AuthMode, string Token, string? Username = null);
