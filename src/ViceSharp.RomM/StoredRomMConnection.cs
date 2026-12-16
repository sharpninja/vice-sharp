using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.RomM;

/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-ROMM-CONN-001/ac-05. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed record StoredRomMConnection(
    string BaseUrl,
    RomMAuthMode AuthMode,
    string ProtectedToken,
    string? Username);

