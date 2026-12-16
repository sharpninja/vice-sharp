namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IMonitorService
{
    ValueTask<MonitorCommandResponse> ExecuteCommandAsync(
        ExecuteMonitorCommandRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorRegistersResponse> ReadRegistersAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorDisassemblyResponse> DisassembleAsync(
        MonitorDisassemblyRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorBreakpointsResponse> ListBreakpointsAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorBreakpointsResponse> AddBreakpointAsync(
        MonitorBreakpointRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorBreakpointsResponse> RemoveBreakpointAsync(
        MonitorBreakpointRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorMemoryResponse> ReadMemoryAsync(
        MonitorReadMemoryRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<MonitorMemoryWriteResponse> WriteMemoryAsync(
        MonitorWriteMemoryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Time-travel debugger: the last captured CPU instructions (ticks).</summary>
    ValueTask<GetTickHistoryResponse> GetTickHistoryAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Time-travel debugger: a memory window reconstructed as it was at a past tick
    /// (current paused memory with later ticks' write-deltas reverse-applied).</summary>
    ValueTask<MonitorMemoryResponse> ReadMemoryAtTickAsync(
        ReadMemoryAtTickRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Time-travel debugger: each chip's decoded full state as captured at a past tick.</summary>
    ValueTask<GetChipStateAtTickResponse> GetChipStateAtTickAsync(
        GetChipStateAtTickRequest request,
        CancellationToken cancellationToken = default);
}
