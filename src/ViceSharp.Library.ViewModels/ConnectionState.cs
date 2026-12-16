namespace ViceSharp.Library.ViewModels;

/// <summary>FR-ROMM-CONN-001. The connection state surfaced to the UI.</summary>
/// <remarks>2026-12-12: FR-ROMM-CONN-001/ac-04. Retain connection-state values and UI contracts while placing the declaration in its matching named file.</remarks>
public enum ConnectionState
{
    /// <summary>Not connected.</summary>
    Disconnected = 0,

    /// <summary>Connected and authenticated.</summary>
    Connected = 1,

    /// <summary>The saved credential is no longer valid; the user must re-authenticate.</summary>
    ReauthRequired = 2,
}

