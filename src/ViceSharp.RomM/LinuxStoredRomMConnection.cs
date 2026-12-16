using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.RomM;
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: TR-ROMM-SEC-001/ac-6. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
internal sealed record LinuxStoredRomMConnection(string BaseUrl, RomMAuthMode AuthMode, string? Username, string SecretId);

