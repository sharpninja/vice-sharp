namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record MonitorBreakpointsResponse(
    RpcStatus Status,
    IReadOnlyList<MonitorBreakpointDto> Breakpoints,
    EmulatorStatusDto? EmulatorStatus) : IRpcResponse;
