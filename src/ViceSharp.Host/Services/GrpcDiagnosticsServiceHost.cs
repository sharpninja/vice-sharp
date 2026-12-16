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
public sealed class GrpcDiagnosticsServiceHost : GrpcContracts.DiagnosticsService.DiagnosticsServiceBase
{
    private readonly IDiagnosticsService _inner;

    public GrpcDiagnosticsServiceHost(IDiagnosticsService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.GetHostInfoResponse> GetHostInfo(
        GrpcContracts.EmptyRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetHostInfoAsync(context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.GetHostInfoResponse
        {
            Status = HostMap.Map(response.Status),
            HostInfo = HostMap.Map(response.HostInfo)
        };
    }

    public override async Task<GrpcContracts.ListSessionsResponse> ListSessions(
        GrpcContracts.EmptyRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ListSessionsAsync(context.CancellationToken).ConfigureAwait(false);
        var grpc = new GrpcContracts.ListSessionsResponse { Status = HostMap.Map(response.Status) };
        grpc.Sessions.AddRange(response.Sessions.Select(HostMap.Map));
        return grpc;
    }

    public override async Task<GrpcContracts.GetCurrentSessionResponse> GetCurrentSession(
        GrpcContracts.EmptyRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetCurrentSessionAsync(context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.GetCurrentSessionResponse
        {
            Status = HostMap.Map(response.Status),
            Session = HostMap.Map(response.Session)
        };
    }

    public override async Task<GrpcContracts.PerformanceSnapshotResponse> GetPerformanceSnapshot(
        GrpcContracts.PerformanceSnapshotRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetPerformanceSnapshotAsync(
            new PerformanceSnapshotRequest(request.SessionId, request.IntervalMs),
            context.CancellationToken).ConfigureAwait(false);
        return HostMap.Map(response);
    }

    public override async Task WatchPerformance(
        GrpcContracts.WatchPerformanceRequest request,
        IServerStreamWriter<GrpcContracts.PerformanceSnapshotResponse> responseStream,
        ServerCallContext context)
    {
        await foreach (var response in _inner.WatchPerformanceAsync(
                           new WatchPerformanceRequest(request.SessionId, request.IntervalMs),
                           context.CancellationToken).ConfigureAwait(false))
        {
            await responseStream.WriteAsync(HostMap.Map(response), context.CancellationToken).ConfigureAwait(false);
        }
    }
}
