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
public sealed class GrpcMediaServiceHost : GrpcContracts.MediaService.MediaServiceBase
{
    private readonly IMediaService _inner;

    public GrpcMediaServiceHost(IMediaService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.ListMediaResponse> ListMedia(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ListMediaAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        var result = new GrpcContracts.ListMediaResponse { Status = HostMap.Map(response.Status) };
        result.Attachments.AddRange(response.Attachments.Select(HostMap.Map));
        return result;
    }

    public override async Task<GrpcContracts.AttachMediaResponse> AttachMedia(
        GrpcContracts.AttachMediaRequest request,
        ServerCallContext context)
    {
        var response = await _inner.AttachMediaAsync(
            new AttachMediaRequest(
                request.SessionId,
                HostMap.Map(request.Slot),
                request.FilePath,
                request.DisplayName,
                request.IsReadOnly,
                request.Payload.ToByteArray()),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.AttachMediaResponse
        {
            Status = HostMap.Map(response.Status),
            Attachment = HostMap.Map(response.Attachment)
        };
    }

    public override async Task<GrpcContracts.DetachMediaResponse> EjectMedia(
        GrpcContracts.DetachMediaRequest request,
        ServerCallContext context)
    {
        var response = await _inner.DetachMediaAsync(
            new DetachMediaRequest(request.SessionId, HostMap.Map(request.Slot)),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.DetachMediaResponse
        {
            Status = HostMap.Map(response.Status),
            Attachment = HostMap.Map(response.Attachment)
        };
    }

    public override async Task WatchMediaStatus(
        GrpcContracts.SessionRequest request,
        IServerStreamWriter<GrpcContracts.MediaStatusEvent> responseStream,
        ServerCallContext context)
    {
        var response = await _inner.ListMediaAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        foreach (var attachment in response.Attachments)
        {
            await responseStream.WriteAsync(new GrpcContracts.MediaStatusEvent { Attachment = HostMap.Map(attachment) }).ConfigureAwait(false);
        }
    }
}
