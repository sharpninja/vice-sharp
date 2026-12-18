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
public sealed class GrpcSettingsServiceHost : GrpcContracts.SettingsService.SettingsServiceBase
{
    private readonly ISettingsService _inner;

    public GrpcSettingsServiceHost(ISettingsService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.ListSettingsProfilesResponse> ListProfiles(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ListProfilesAsync(new SessionRequest(request.SessionId), context.CancellationToken)
            .ConfigureAwait(false);
        var result = new GrpcContracts.ListSettingsProfilesResponse { Status = HostMap.Map(response.Status) };
        result.Profiles.AddRange(response.Profiles.Select(HostMap.Map));
        return result;
    }

    public override async Task<GrpcContracts.GetSettingsResponse> GetSettings(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetSettingsAsync(new SessionRequest(request.SessionId), context.CancellationToken)
            .ConfigureAwait(false);
        return new GrpcContracts.GetSettingsResponse
        {
            Status = HostMap.Map(response.Status),
            Settings = HostMap.Map(response.Settings)
        };
    }

    public override async Task<GrpcContracts.UpdateSettingsResponse> UpdateSettings(
        GrpcContracts.UpdateSettingsRequest request,
        ServerCallContext context)
    {
        var response = await _inner.UpdateSettingsAsync(
            new UpdateSettingsRequest(
                request.SessionId,
                request.Limiter is null ? null : HostMap.Map(request.Limiter),
                request.Display is null ? null : HostMap.Map(request.Display),
                request.Input is null ? null : HostMap.Map(request.Input),
                request.ProfileId,
                request.RestartSession,
                request.Audio is null ? null : HostMap.Map(request.Audio),
                request.Resources is null ? null : HostMap.Map(request.Resources),
                request.HasVic20MemorySpec ? request.Vic20MemorySpec : null,
                request.HasFileSystemIecRootPath ? request.FileSystemIecRootPath : null,
                request.HasFileSystemIecUnit ? request.FileSystemIecUnit : null,
                request.HasVic20ExpansionCartKind ? request.Vic20ExpansionCartKind : null,
                request.HasVic20ExpansionWriteBack ? request.Vic20ExpansionWriteBack : null,
                request.HasVic20ExpansionConfigPreset ? request.Vic20ExpansionConfigPreset : null),
            context.CancellationToken).ConfigureAwait(false);

        var result = new GrpcContracts.UpdateSettingsResponse
        {
            Status = HostMap.Map(response.Status),
            Settings = HostMap.Map(response.Settings)
        };
        result.Diagnostics.AddRange(response.Diagnostics.Select(HostMap.Map));
        return result;
    }

    public override async Task<GrpcContracts.ValidateSettingsResourcesResponse> ValidateResources(
        GrpcContracts.ValidateSettingsResourcesRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ValidateResourcesAsync(
            new ValidateSettingsResourcesRequest(
                request.SessionId,
                request.Limiter is null ? null : HostMap.Map(request.Limiter),
                request.Display is null ? null : HostMap.Map(request.Display),
                request.Input is null ? null : HostMap.Map(request.Input),
                request.Audio is null ? null : HostMap.Map(request.Audio),
                request.Resources is null ? null : HostMap.Map(request.Resources)),
            context.CancellationToken).ConfigureAwait(false);

        var result = new GrpcContracts.ValidateSettingsResourcesResponse { Status = HostMap.Map(response.Status) };
        result.Resources.AddRange(response.Resources.Select(HostMap.Map));
        return result;
    }
}
