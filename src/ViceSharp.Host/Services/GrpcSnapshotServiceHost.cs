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
public sealed class GrpcSnapshotServiceHost : GrpcContracts.SnapshotService.SnapshotServiceBase
{
    private readonly ISnapshotService _inner;

    public GrpcSnapshotServiceHost(ISnapshotService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.CaptureSnapshotResponse> CaptureSnapshot(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.CaptureSnapshotAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.CaptureSnapshotResponse
        {
            Status = HostMap.Map(response.Status),
            Snapshot = response.Snapshot is null ? null : new GrpcContracts.SnapshotDto
            {
                Format = response.Snapshot.Format,
                Cycle = response.Snapshot.Cycle,
                Payload = ByteString.CopyFrom(response.Snapshot.Payload)
            }
        };
    }

    public override async Task<GrpcContracts.RestoreSnapshotResponse> RestoreSnapshot(
        GrpcContracts.RestoreSnapshotRequest request,
        ServerCallContext context)
    {
        var snapshot = new SnapshotDto(request.Snapshot.Format, request.Snapshot.Cycle, request.Snapshot.Payload.ToByteArray());
        var response = await _inner.RestoreSnapshotAsync(
            new RestoreSnapshotRequest(request.SessionId, snapshot),
            context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.RestoreSnapshotResponse
        {
            Status = HostMap.Map(response.Status),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }
}
