using ViceSharp.Protocol;

namespace ViceSharp.Host.Diagnostics;

/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed record HostDiagnosticsStateSnapshot(
    Uri? Endpoint,
    string CurrentSessionId,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastStatusUpdateUtc,
    DateTimeOffset LastFrameUpdateUtc);
