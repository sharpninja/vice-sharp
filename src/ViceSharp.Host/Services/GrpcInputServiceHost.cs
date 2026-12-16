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
public sealed class GrpcInputServiceHost : GrpcContracts.InputService.InputServiceBase
{
    private readonly IInputService _inner;

    public GrpcInputServiceHost(IInputService inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.InputCommandResponse> SetKeyState(
        GrpcContracts.SetKeyStateRequest request,
        ServerCallContext context)
    {
        var response = await _inner.SetKeyStateAsync(
            new SetKeyStateRequest(request.SessionId, request.Key, request.IsPressed, request.PhysicalKey, request.Text, request.Modifiers),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.InputCommandResponse { Status = HostMap.Map(response.Status), InputState = HostMap.Map(response.InputState) };
    }

    public override async Task<GrpcContracts.InputCommandResponse> SetJoystickState(
        GrpcContracts.SetJoystickStateRequest request,
        ServerCallContext context)
    {
        var response = await _inner.SetJoystickStateAsync(
            new SetJoystickStateRequest(request.SessionId, (InputPort)(int)request.Port, (byte)request.DirectionMask, request.FireButton),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.InputCommandResponse { Status = HostMap.Map(response.Status), InputState = HostMap.Map(response.InputState) };
    }

    public override async Task<GrpcContracts.GetInputStateResponse> GetInputState(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetInputStateAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.GetInputStateResponse { Status = HostMap.Map(response.Status), InputState = HostMap.Map(response.InputState) };
    }

    public override async Task<GrpcContracts.ListKeyboardMapsResponse> ListKeyboardMaps(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.ListKeyboardMapsAsync(new SessionRequest(request.SessionId), context.CancellationToken).ConfigureAwait(false);
        var result = new GrpcContracts.ListKeyboardMapsResponse { Status = HostMap.Map(response.Status) };
        result.KeyboardMaps.AddRange(response.KeyboardMaps.Select(HostMap.Map));
        return result;
    }

    public override async Task<GrpcContracts.KeyboardMapResponse> SetKeyboardMap(
        GrpcContracts.SetKeyboardMapRequest request,
        ServerCallContext context)
    {
        var response = await _inner.SetKeyboardMapAsync(
            new SetKeyboardMapRequest(
                request.SessionId,
                request.KeyboardMapId,
                request.Payload.Length == 0 ? null : request.Payload.ToByteArray(),
                request.DisplayName,
                request.SourcePath),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.KeyboardMapResponse
        {
            Status = HostMap.Map(response.Status),
            KeyboardMap = HostMap.Map(response.KeyboardMap),
            InputState = HostMap.Map(response.InputState)
        };
    }
}
