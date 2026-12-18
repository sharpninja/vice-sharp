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
public sealed class GrpcCaptureServiceHost : GrpcContracts.CaptureService.CaptureServiceBase
{
    private readonly ICaptureService _inner;

    public GrpcCaptureServiceHost(ICaptureService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.GetCaptureCapabilitiesResponse> GetCaptureCapabilities(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetCaptureCapabilitiesAsync(
            new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);

        var grpc = new GrpcContracts.GetCaptureCapabilitiesResponse { Status = HostMap.Map(response.Status) };
        grpc.ScreenshotFormats.AddRange(response.ScreenshotFormats);
        grpc.AudioFormats.AddRange(response.AudioFormats);
        foreach (var v in response.VideoFormats)
        {
            var dto = new GrpcContracts.CaptureVideoFormatDto
                {
                    Id = v.Id,
                    Container = v.Container,
                    RequiresFfmpeg = v.RequiresFfmpeg,
                    SupportsMicrophone = v.SupportsMicrophone
                };
            dto.VideoCodecs.AddRange(v.VideoCodecs);
            dto.AudioCodecs.AddRange(v.AudioCodecs);
            grpc.VideoFormats.Add(dto);
        }

        return grpc;
    }

    public override async Task<GrpcContracts.ListCapturesResponse> ListCaptures(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ListCapturesAsync(
            new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);

        var grpc = new GrpcContracts.ListCapturesResponse { Status = HostMap.Map(response.Status) };
        foreach (var capture in response.Captures)
            grpc.Captures.Add(Map(capture)!);

        return grpc;
    }

    public override async Task<GrpcContracts.StartCaptureResponse> StartCapture(
        GrpcContracts.StartCaptureRequest request,
        ServerCallContext context)
    {
        var response = await _inner.StartCaptureAsync(
            new StartCaptureRequest(
                request.SessionId,
                (CaptureKind)(int)request.Kind,
                request.TargetPath,
                request.Format,
                request.Options.Count == 0 ? null : new Dictionary<string, string>(request.Options, StringComparer.Ordinal),
                request.CaptureMicrophone,
                request.MicrophoneDevice,
                request.MicrophoneInputFormat),
            context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.StartCaptureResponse { Status = HostMap.Map(response.Status), Capture = Map(response.Capture) };
    }

    public override async Task<GrpcContracts.StopCaptureResponse> StopCapture(
        GrpcContracts.StopCaptureRequest request,
        ServerCallContext context)
    {
        var response = await _inner.StopCaptureAsync(
            new StopCaptureRequest(request.SessionId, request.CaptureId),
            context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.StopCaptureResponse { Status = HostMap.Map(response.Status), Capture = Map(response.Capture) };
    }

    public override async Task<GrpcContracts.CaptureFrameResponse> CaptureFrame(
        GrpcContracts.CaptureFrameRequest request,
        ServerCallContext context)
    {
        var response = await _inner.CaptureFrameAsync(
            new CaptureFrameRequest(
                request.SessionId,
                request.FilePath,
                string.IsNullOrEmpty(request.Format) ? "png" : request.Format),
            context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.CaptureFrameResponse
        {
            Status = HostMap.Map(response.Status),
            Artifact = response.Artifact is null ? null : new GrpcContracts.CaptureArtifactDto
            {
                FilePath = response.Artifact.FilePath,
                Format = response.Artifact.Format,
                Cycle = response.Artifact.Cycle
            }
        };
    }

    private static GrpcContracts.CaptureSessionDto? Map(CaptureSessionDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.CaptureSessionDto
        {
            CaptureId = value.CaptureId,
            Kind = (GrpcContracts.CaptureKind)(int)value.Kind,
            TargetPath = value.TargetPath,
            IsActive = value.IsActive
        };
    }
}
