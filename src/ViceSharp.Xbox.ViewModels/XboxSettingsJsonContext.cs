using System.Text.Json.Serialization;
using ViceSharp.Protocol;

namespace ViceSharp.Xbox.ViewModels;

/// <summary>
/// Source-generated JSON metadata for <see cref="XboxSettingsStore"/> (reflection-free,
/// Native-AOT-safe serialization of the Protocol settings DTO graph).
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: TR-MVVM-001/ac-3. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(SessionSettingsDto))]
public sealed partial class XboxSettingsJsonContext : JsonSerializerContext
{
}

