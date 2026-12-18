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
public sealed class GrpcVideoServiceHost : GrpcContracts.VideoService.VideoServiceBase
{
    private readonly IVideoService _inner;

    public GrpcVideoServiceHost(IVideoService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.GetVideoStatusResponse> GetVideoStatus(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetVideoStatusAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.GetVideoStatusResponse
        {
            Status = HostMap.Map(response.Status),
            VideoStatus = response.VideoStatus is null ? null : new GrpcContracts.VideoStatusDto
            {
                IsAvailable = response.VideoStatus.IsAvailable,
                Width = response.VideoStatus.Width,
                Height = response.VideoStatus.Height,
                Cycle = response.VideoStatus.Cycle
            }
        };
    }

    public override async Task<GrpcContracts.GetVideoFrameResponse> GetFrame(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetFrameAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        return Map(response);
    }

    public override async Task WatchFrames(
        GrpcContracts.SessionRequest request,
        IServerStreamWriter<GrpcContracts.GetVideoFrameResponse> responseStream,
        ServerCallContext context)
    {
        var response = await _inner.GetFrameAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        await responseStream.WriteAsync(Map(response)).ConfigureAwait(false);
    }

    private static GrpcContracts.GetVideoFrameResponse Map(GetVideoFrameResponse response)
    {
        return new GrpcContracts.GetVideoFrameResponse
        {
            Status = HostMap.Map(response.Status),
            Frame = response.Frame is null ? null : new GrpcContracts.VideoFrameDto
            {
                Width = response.Frame.Width,
                Height = response.Frame.Height,
                Cycle = response.Frame.Cycle,
                Bgra = ByteString.CopyFrom(response.Frame.Bgra)
            }
        };
    }
}
