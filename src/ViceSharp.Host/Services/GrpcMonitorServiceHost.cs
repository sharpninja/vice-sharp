using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ViceSharp.Host.Diagnostics;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using HostMap = ViceSharp.Host.Services.GrpcHostMapping;
using GrpcContracts = ViceSharp.Protocol.Grpc;

namespace ViceSharp.Host.Services;

/// <remarks>2026-12-12, TR-GRPC-BOUNDARY-001/tr-grpc-boundary-ac-1: separate the existing declaration while preserving its versioned host boundary, public API, mapping order, and defaults.</remarks>
public sealed class GrpcMonitorServiceHost : GrpcContracts.MonitorService.MonitorServiceBase
{
    private readonly IMonitorService _inner;

    public GrpcMonitorServiceHost(IMonitorService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.MonitorCommandResponse> ExecuteCommand(
        GrpcContracts.ExecuteMonitorCommandRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ExecuteCommandAsync(
            new ExecuteMonitorCommandRequest(request.SessionId, request.Command),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.MonitorCommandResponse
        {
            Status = HostMap.Map(response.Status),
            Output = response.Output,
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.MonitorRegistersResponse> ReadRegisters(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ReadRegistersAsync(
            new SessionRequest(request.SessionId),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.MonitorRegistersResponse
        {
            Status = HostMap.Map(response.Status),
            Registers = HostMap.Map(response.Registers),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.MonitorDisassemblyResponse> Disassemble(
        GrpcContracts.MonitorDisassemblyRequest request,
        ServerCallContext context)
    {
        var response = await _inner.DisassembleAsync(
            new MonitorDisassemblyRequest(request.SessionId, (int)request.Address, (int)request.Count),
            context.CancellationToken).ConfigureAwait(false);

        var result = new GrpcContracts.MonitorDisassemblyResponse
        {
            Status = HostMap.Map(response.Status),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
        result.Lines.AddRange(response.Lines.Select(HostMap.Map));
        return result;
    }

    public override Task<GrpcContracts.MonitorBreakpointsResponse> ListBreakpoints(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapBreakpointsAsync(_inner.ListBreakpointsAsync(new SessionRequest(request.SessionId), context.CancellationToken));

    public override Task<GrpcContracts.MonitorBreakpointsResponse> AddBreakpoint(
        GrpcContracts.MonitorBreakpointRequest request,
        ServerCallContext context)
        => MapBreakpointsAsync(_inner.AddBreakpointAsync(new MonitorBreakpointRequest(request.SessionId, (int)request.Address), context.CancellationToken));

    public override Task<GrpcContracts.MonitorBreakpointsResponse> RemoveBreakpoint(
        GrpcContracts.MonitorBreakpointRequest request,
        ServerCallContext context)
        => MapBreakpointsAsync(_inner.RemoveBreakpointAsync(new MonitorBreakpointRequest(request.SessionId, (int)request.Address), context.CancellationToken));

    public override async Task<GrpcContracts.MonitorMemoryResponse> ReadMemory(
        GrpcContracts.MonitorReadMemoryRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ReadMemoryAsync(
            new MonitorReadMemoryRequest(request.SessionId, (int)request.Address, (int)request.Length),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.MonitorMemoryResponse
        {
            Status = HostMap.Map(response.Status),
            Address = (uint)Math.Max(0, response.Address),
            Data = ByteString.CopyFrom(response.Data),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.MonitorMemoryWriteResponse> WriteMemory(
        GrpcContracts.MonitorWriteMemoryRequest request,
        ServerCallContext context)
    {
        var response = await _inner.WriteMemoryAsync(
            new MonitorWriteMemoryRequest(request.SessionId, (int)request.Address, request.Data.ToByteArray()),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.MonitorMemoryWriteResponse
        {
            Status = HostMap.Map(response.Status),
            Address = (uint)Math.Max(0, response.Address),
            BytesWritten = (uint)Math.Max(0, response.BytesWritten),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.GetTickHistoryResponse> GetTickHistory(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetTickHistoryAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        var result = new GrpcContracts.GetTickHistoryResponse { Status = HostMap.Map(response.Status) };
        result.Ticks.AddRange(response.Ticks.Select(HostMap.Map));
        return result;
    }

    public override async Task<GrpcContracts.MonitorMemoryResponse> ReadMemoryAtTick(
        GrpcContracts.ReadMemoryAtTickRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ReadMemoryAtTickAsync(
            new ReadMemoryAtTickRequest(request.SessionId, request.TickIndex, request.Address, request.Length),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.MonitorMemoryResponse
        {
            Status = HostMap.Map(response.Status),
            Address = (uint)Math.Max(0, response.Address),
            Data = ByteString.CopyFrom(response.Data),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.GetChipStateAtTickResponse> GetChipStateAtTick(
        GrpcContracts.GetChipStateAtTickRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetChipStateAtTickAsync(
            new GetChipStateAtTickRequest(request.SessionId, request.TickIndex),
            context.CancellationToken).ConfigureAwait(false);

        var result = new GrpcContracts.GetChipStateAtTickResponse { Status = HostMap.Map(response.Status) };
        result.Chips.AddRange(response.Chips.Select(HostMap.Map));
        return result;
    }

    private static async Task<GrpcContracts.MonitorBreakpointsResponse> MapBreakpointsAsync(ValueTask<MonitorBreakpointsResponse> task)
    {
        var response = await task.ConfigureAwait(false);
        var result = new GrpcContracts.MonitorBreakpointsResponse
        {
            Status = HostMap.Map(response.Status),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
        result.Breakpoints.AddRange(response.Breakpoints.Select(HostMap.Map));
        return result;
    }
}
