using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using ViceSharp.Host.Diagnostics;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.Host;

/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
internal sealed record DebugAttachFilePayload
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; init; }

    [JsonPropertyName("processId")]
    public int ProcessId { get; init; }

    [JsonPropertyName("endpoint")]
    public string Endpoint { get; init; } = string.Empty;

    [JsonPropertyName("currentSessionId")]
    public string? CurrentSessionId { get; init; }

    [JsonPropertyName("protocolPackage")]
    public string ProtocolPackage { get; init; } = string.Empty;

    [JsonPropertyName("appVersion")]
    public string AppVersion { get; init; } = string.Empty;

    [JsonPropertyName("startedAtUtc")]
    public DateTimeOffset StartedAtUtc { get; init; }

    [JsonPropertyName("updatedAtUtc")]
    public DateTimeOffset UpdatedAtUtc { get; init; }

    [JsonPropertyName("authMode")]
    public string AuthMode { get; init; } = string.Empty;
}
