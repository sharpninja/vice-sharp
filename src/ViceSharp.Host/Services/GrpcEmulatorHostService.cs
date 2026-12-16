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
public sealed class GrpcEmulatorHostService : GrpcContracts.EmulatorHost.EmulatorHostBase
{
    private readonly IEmulatorHost _inner;

    public GrpcEmulatorHostService(IEmulatorHost inner)
    {
        _inner = inner;
    }

    public override async Task<GrpcContracts.CreateEmulatorSessionResponse> CreateSession(
        GrpcContracts.CreateEmulatorSessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.CreateSessionAsync(
            new CreateEmulatorSessionRequest(
                request.ArchitectureId,
                request.DisplayName,
                request.TrueDrive,
                request.TrueDriveDevice == 0 ? 8 : request.TrueDriveDevice,
                request.TrueDriveDiskImagePath ?? string.Empty),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.CreateEmulatorSessionResponse
        {
            Status = HostMap.Map(response.Status),
            SessionId = response.SessionId,
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override async Task<GrpcContracts.GetEmulatorStatusResponse> GetStatus(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
    {
        var response = await _inner.GetStatusAsync(Map(request), context.CancellationToken).ConfigureAwait(false);
        return new GrpcContracts.GetEmulatorStatusResponse
        {
            Status = HostMap.Map(response.Status),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override Task<GrpcContracts.EmulatorCommandResponse> Start(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.StartAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> Pause(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.PauseAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> Resume(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.ResumeAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> Reset(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.ResetAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> ColdReset(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.ColdResetAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> WarmReset(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.WarmResetAsync(Map(request), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> ResetAndAutostartDrive8(
        GrpcContracts.ResetAndAutostartDrive8Request request,
        ServerCallContext context)
        => MapCommandAsync(_inner.ResetAndAutostartDrive8Async(new ResetAndAutostartDrive8Request(request.SessionId), context.CancellationToken));

    public override async Task<GrpcContracts.LoadProgramResponse> LoadProgram(
        GrpcContracts.LoadProgramRequest request,
        ServerCallContext context)
    {
        var response = await _inner.LoadProgramAsync(
            new LoadProgramRequest(
                request.SessionId,
                request.FilePath ?? string.Empty,
                request.Payload.IsEmpty ? Array.Empty<byte>() : request.Payload.ToByteArray(),
                request.DisplayName ?? string.Empty),
            context.CancellationToken).ConfigureAwait(false);

        return new GrpcContracts.LoadProgramResponse
        {
            Status = HostMap.Map(response.Status),
            LoadAddress = (uint)Math.Max(0, response.LoadAddress),
            ByteCount = (uint)Math.Max(0, response.ByteCount),
            Ran = response.Ran,
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    public override Task<GrpcContracts.EmulatorCommandResponse> StepCycle(
        GrpcContracts.StepCycleRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.StepCycleAsync(new StepCycleRequest(request.SessionId, request.CycleCount), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> StepFrame(
        GrpcContracts.StepFrameRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.StepFrameAsync(new StepFrameRequest(request.SessionId, request.FrameCount), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> RewindCycle(
        GrpcContracts.RewindCycleRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.RewindCycleAsync(new RewindCycleRequest(request.SessionId, request.CycleCount), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> RewindFrame(
        GrpcContracts.RewindFrameRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.RewindFrameAsync(new RewindFrameRequest(request.SessionId, request.FrameCount), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> SetLimiterRate(
        GrpcContracts.SetLimiterRateRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.SetLimiterRateAsync(new SetLimiterRateRequest(request.SessionId, request.LimiterRatePercent), context.CancellationToken));

    public override Task<GrpcContracts.EmulatorCommandResponse> Shutdown(
        GrpcContracts.SessionRequest request,
        ServerCallContext context)
        => MapCommandAsync(_inner.CloseSessionAsync(Map(request), context.CancellationToken));

    private static async Task<GrpcContracts.EmulatorCommandResponse> MapCommandAsync(ValueTask<EmulatorCommandResponse> task)
    {
        var response = await task.ConfigureAwait(false);
        return new GrpcContracts.EmulatorCommandResponse
        {
            Status = HostMap.Map(response.Status),
            EmulatorStatus = HostMap.Map(response.EmulatorStatus)
        };
    }

    private static SessionRequest Map(GrpcContracts.SessionRequest request) => new(request.SessionId);
}
