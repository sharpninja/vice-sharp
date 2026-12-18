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

public static class GrpcHostServiceAdapters
{
    public static IServiceCollection AddViceSharpGrpcHost(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddGrpc();
        services.AddGrpcReflection();
        services.AddSingleton<EmulatorRuntimeRegistry>();
        services.AddSingleton<IEmulatorRuntimeFactory, DefaultEmulatorRuntimeFactory>();
        services.AddSingleton<EmulatorHostService>();
        services.AddSingleton<MediaServiceHost>();
        services.AddSingleton<VideoServiceHost>();
        services.AddSingleton<InputServiceHost>();
        services.AddSingleton<SettingsServiceHost>();
        services.AddSingleton<MonitorServiceHost>();
        services.AddSingleton<SnapshotServiceHost>();
        services.AddSingleton<CaptureServiceHost>();
        services.AddSingleton<HostDiagnosticsState>();
        services.AddSingleton<DiagnosticsServiceHost>();
        services.AddSingleton<ILocalVideoFrameSource, LocalVideoFrameSource>();
        // Host-owned emulation worker thread (docs/Decoupling.md): advances Running
        // sessions in real time off the UI thread. GetFrameAsync is a pure pull.
        services.AddSingleton<EmulationPumpService>();
        services.AddHostedService(provider => provider.GetRequiredService<EmulationPumpService>());
        services.AddSingleton<IEmulatorHost>(provider => provider.GetRequiredService<EmulatorHostService>());
        services.AddSingleton<IMediaService>(provider => provider.GetRequiredService<MediaServiceHost>());
        services.AddSingleton<IVideoService>(provider => provider.GetRequiredService<VideoServiceHost>());
        services.AddSingleton<IInputService>(provider => provider.GetRequiredService<InputServiceHost>());
        services.AddSingleton<ISettingsService>(provider => provider.GetRequiredService<SettingsServiceHost>());
        services.AddSingleton<IMonitorService>(provider => provider.GetRequiredService<MonitorServiceHost>());
        services.AddSingleton<ISnapshotService>(provider => provider.GetRequiredService<SnapshotServiceHost>());
        services.AddSingleton<ICaptureService>(provider => provider.GetRequiredService<CaptureServiceHost>());
        services.AddSingleton<IDiagnosticsService>(provider => provider.GetRequiredService<DiagnosticsServiceHost>());
        return services;
    }

    public static IEndpointRouteBuilder MapViceSharpGrpcHost(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGrpcService<GrpcEmulatorHostService>();
        endpoints.MapGrpcService<GrpcMediaServiceHost>();
        endpoints.MapGrpcService<GrpcVideoServiceHost>();
        endpoints.MapGrpcService<GrpcInputServiceHost>();
        endpoints.MapGrpcService<GrpcSettingsServiceHost>();
        endpoints.MapGrpcService<GrpcMonitorServiceHost>();
        endpoints.MapGrpcService<GrpcSnapshotServiceHost>();
        endpoints.MapGrpcService<GrpcCaptureServiceHost>();
        endpoints.MapGrpcService<GrpcDiagnosticsServiceHost>();
        return endpoints;
    }
}
