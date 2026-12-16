using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using ViceSharp.Host.Diagnostics;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.Host;

/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
[JsonSerializable(typeof(DebugAttachFilePayload))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal sealed partial class DebugAttachJsonContext : JsonSerializerContext
{
}
