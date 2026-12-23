using System.Net;
using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using ViceSharp.Abstractions;
using ViceSharp.Host.Diagnostics;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Host.Startup;

namespace ViceSharp.Avalonia.Host;

/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed class InProcessGrpcHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly DebugAttachFilePublisher _debugAttachFilePublisher;

    private InProcessGrpcHost(
        WebApplication app,
        Uri endpoint,
        bool reflectionEnabled,
        DebugAttachFilePublisher debugAttachFilePublisher)
    {
        _app = app;
        Endpoint = endpoint;
        ReflectionEnabled = reflectionEnabled;
        _debugAttachFilePublisher = debugAttachFilePublisher;
    }

    public Uri Endpoint { get; }

    public bool ReflectionEnabled { get; }

    public HostDiagnosticsState DiagnosticsState => _app.Services.GetRequiredService<HostDiagnosticsState>();

    public ILocalVideoFrameSource VideoFrameSource => _app.Services.GetRequiredService<ILocalVideoFrameSource>();

    public static Task<InProcessGrpcHost> StartAsync(
        CancellationToken cancellationToken = default,
        string? debugAttachPath = null)
        => StartAsync(false, cancellationToken, debugAttachPath);

    /// <summary>FR-CFG-002: desktop startup can opt into verified default ROM acquisition.</summary>
    public static Task<InProcessGrpcHost> StartAsync(
        bool provisionDefaultRoms,
        CancellationToken cancellationToken = default,
        string? debugAttachPath = null) =>
        StartCoreAsync(static host => host, provisionDefaultRoms, cancellationToken, debugAttachPath);

    /// <summary>
    /// 2026-11-26: exposes rollback failure to the desktop owner under TR-APP-EXCEPTION-002 isolate-before-resume.
    /// 2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume includes desktop binding
    /// in startup ownership so failed binding releases the published host before fallback.
    /// 2026-12-18: TEST-APP-EXCEPTION-002/secondary-failure can register a hosted
    /// dependency whose stop and disposal participate in normal host shutdown.
    /// </summary>
    internal static Task<T> StartForDesktopAsync<T>(Func<InProcessGrpcHost, T> bind, Action rollbackFailed,
        bool provisionDefaultRoms = true, CancellationToken cancellationToken = default, string? debugAttachPath = null,
        Action<IServiceCollection>? configureServices = null) =>
        StartCoreAsync(bind, provisionDefaultRoms, cancellationToken, debugAttachPath, rollbackFailed, configureServices);

    /// <summary>
    /// Starts a host and transfers ownership only after publication and binding both succeed.
    /// 2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume rolls back the
    /// published host and its discovery file when the binding throws.
    /// </summary>
    /// <remarks>
    /// 2026-12-18: FR-CFG-001/desktop-host-config-root scopes file-backed configuration and its watcher to the ViceSharp settings directory.
    /// TEST-APP-EXCEPTION-002/secondary-failure registers probe dependencies before the real host builds its service provider.
    /// </remarks>
    private static async Task<T> StartCoreAsync<T>(Func<InProcessGrpcHost, T> bind,
        bool provisionDefaultRoms, CancellationToken cancellationToken, string? debugAttachPath,
        Action? rollbackFailed = null, Action<IServiceCollection>? configureServices = null)
    {
        // FR-CFG-002: provision before DI creates the runtime factory. Failure flows
        // to the desktop's disconnected status instead of a video-less minimal session.
        if (provisionDefaultRoms)
            await C64RomBootstrap.EnsureAsync(cancellationToken,
                Environment.GetEnvironmentVariable("VICESHARP_ARCHITECTURE")).ConfigureAwait(false);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = [],
            ApplicationName = typeof(InProcessGrpcHost).Assembly.FullName,
            ContentRootPath = Directory.CreateDirectory(DesktopStatePaths.Current.SettingsDirectory).FullName
        });

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, 0, listenOptions =>
            {
                listenOptions.Protocols = HttpProtocols.Http2;
            });
        });
        builder.Services.AddViceSharpGrpcHost();
        configureServices?.Invoke(builder.Services);
        var reflectionEnabled = IsReflectionEnabled(builder);

        var app = builder.Build();
        InProcessGrpcHost? published = null;
        return await WithStartupRollbackAsync(
            async () =>
            {
                published = await PublishAsync(app, reflectionEnabled, debugAttachPath, cancellationToken).ConfigureAwait(false);
                return bind(published);
            },
            recordFault => RunShutdownStagesAsync(app, published?._debugAttachFilePublisher, recordFault),
            AppExceptionBoundary.Process,
            rollbackFailed).ConfigureAwait(false);
    }

    /// <summary>Publishes an endpoint only after the application has started successfully.</summary>
    private static async Task<InProcessGrpcHost> PublishAsync(WebApplication app, bool reflectionEnabled,
        string? debugAttachPath, CancellationToken cancellationToken)
    {
        app.MapViceSharpGrpcHost();
        if (reflectionEnabled)
            app.MapGrpcReflectionService();
        await app.StartAsync(cancellationToken).ConfigureAwait(false);

        var addresses = app.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()?
            .Addresses;
        var address = addresses?.SingleOrDefault()
            ?? throw new InvalidOperationException("The in-process gRPC host did not publish a listening address.");
        var endpoint = new Uri(address);
        var diagnosticsState = app.Services.GetRequiredService<HostDiagnosticsState>();
        diagnosticsState.UpdateEndpoint(endpoint);
        var publisher = new DebugAttachFilePublisher(debugAttachPath ?? DebugAttachFilePublisher.DefaultPath, diagnosticsState);
        await publisher.WriteAsync(cancellationToken).ConfigureAwait(false);

        return new InProcessGrpcHost(app, endpoint, reflectionEnabled, publisher);
    }

    /// <summary>
    /// Rolls back failed publication before returning the initiating fault to the owner.
    /// 2026-11-26: TR-APP-EXCEPTION-002 isolate-before-resume and secondary-faults.
    /// A rollback that outlives the deadline can report a later failure on its own.
    /// 2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume starts the deadline
    /// before invoking cleanup, including synchronous work before it returns a task.
    /// </summary>
    internal static Task<T> WithStartupRollbackAsync<T>(Func<Task<T>> publish, Func<Task> rollback,
        AppExceptionBoundary reporter, Action? rollbackFailed, TimeSpan? rollbackBudget = null) =>
        WithStartupRollbackAsync(publish, _ => rollback(), reporter, rollbackFailed, rollbackBudget);

    /// <summary>Releases startup ownership by the deadline, retaining stage faults and the original publication failure.</summary>
    /// <remarks>2026-12-22: TR-APP-EXCEPTION-002/secondary-faults reports faults independently of later rollback stages.</remarks>
    internal static async Task<T> WithStartupRollbackAsync<T>(Func<Task<T>> publish, Func<Action<Exception>, Task> rollback,
        AppExceptionBoundary reporter, Action? rollbackFailed, TimeSpan? rollbackBudget = null)
    {
        try
        {
            return await publish().ConfigureAwait(false);
        }
        catch (Exception primary)
        {
            using var deadlineCancellation = new CancellationTokenSource();
            var deadline = Task.Delay(rollbackBudget ?? TimeSpan.FromSeconds(5), deadlineCancellation.Token);
            var faults = new CleanupFaultBuffer(fault => reporter.ReportSecondary("host-startup", "rollback-late-failed", fault));
            var rollbackWork = Task.Run(() => faults.RunAsync(rollback));
            var expired = await Task.WhenAny(rollbackWork, deadline).ConfigureAwait(false) == deadline;
            deadlineCancellation.Cancel();
            var observed = faults.Snapshot();
            if (expired || observed.Length > 0)
            {
                rollbackFailed?.Invoke();
                reporter.ReportTerminal("host-startup", primary);
                foreach (var fault in observed)
                    reporter.ReportSecondary("host-startup", "rollback-failed", fault);
                if (expired)
                {
                    reporter.ReportSecondary("host-startup", "rollback-failed",
                        new TimeoutException("Host startup rollback exceeded its exit budget."));
                    faults.ForwardLateFaults(observed.Length);
                }
            }

            throw;
        }
    }

    public async ValueTask UpdateCurrentSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await _debugAttachFilePublisher.UpdateCurrentSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    public IDisposable? SubscribeWarpMode(string sessionId, Action<WarpModeEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (string.IsNullOrWhiteSpace(sessionId))
            return null;

        var registry = _app.Services.GetRequiredService<EmulatorRuntimeRegistry>();
        var subscription = new LocalWarpModeSubscription(registry, sessionId, handler);
        if (subscription.TryAttach())
            return subscription;

        subscription.Dispose();
        return null;
    }

    public Task<string> ReadDebugAttachInfoAsync(CancellationToken cancellationToken = default)
    {
        return _debugAttachFilePublisher.ReadAsync(cancellationToken);
    }

    private static bool IsReflectionEnabled(WebApplicationBuilder builder)
    {
        var value = Environment.GetEnvironmentVariable("VICESHARP_GRPC_REFLECTION");
        return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(builder.Environment.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase);
    }

    public async ValueTask DisposeAsync()
    {
        var faults = await CollectShutdownFaultsAsync().ConfigureAwait(false);
        foreach (var secondary in faults.Skip(1))
            AppExceptionBoundary.Process.ReportSecondary("desktop-host-shutdown", "cleanup-failed", secondary);

        if (faults.Count > 0)
            ExceptionDispatchInfo.Throw(faults[0]);
    }

    /// <summary>
    /// TR-APP-EXCEPTION-002/secondary-faults. Attempt each owned shutdown stage and
    /// retain the original failures in order for the enclosing boundary to report.
    /// </summary>
    internal async Task<IReadOnlyList<Exception>> CollectShutdownFaultsAsync()
    {
        var faults = new List<Exception>();
        await RunShutdownStagesAsync(faults.Add).ConfigureAwait(false);
        return faults;
    }

    /// <summary>Attempts all owned host cleanup stages in order and reports each original exception as soon as it is caught.</summary>
    /// <remarks>2026-12-19: TR-APP-EXCEPTION-002/secondary-faults exposes faults before subsequent cleanup can stall.</remarks>
    internal Task RunShutdownStagesAsync(Action<Exception> recordFault) =>
        RunShutdownStagesAsync(_app, _debugAttachFilePublisher, recordFault);

    /// <summary>Stops and disposes the application even when startup failed before handing off a published host.</summary>
    /// <remarks>2026-12-22: TR-APP-EXCEPTION-002/secondary-faults reports each rollback stage while later cleanup can still be pending.</remarks>
    private static async Task RunShutdownStagesAsync(WebApplication app, DebugAttachFilePublisher? publisher,
        Action<Exception> recordFault)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        if (publisher is not null)
            await AttemptAsync(publisher.DisposeAsync).ConfigureAwait(false);
        await AttemptAsync(() => new ValueTask(app.StopAsync(timeout.Token))).ConfigureAwait(false);
        await AttemptAsync(app.DisposeAsync).ConfigureAwait(false);

        async ValueTask AttemptAsync(Func<ValueTask> stage)
        {
            try
            {
                await stage().ConfigureAwait(false);
            }
            catch (Exception fault)
            {
                recordFault(fault);
            }
        }
    }

    private sealed class LocalWarpModeSubscription : IDisposable
    {
        private readonly EmulatorRuntimeRegistry _registry;
        private readonly string _sessionId;
        private readonly Action<WarpModeEvent> _handler;
        private readonly System.Threading.Lock _syncRoot = new();
        private IPubSub? _pubSub;
        private SubscriptionHandle _handle = SubscriptionHandle.Invalid;
        private bool _disposed;

        public LocalWarpModeSubscription(
            EmulatorRuntimeRegistry registry,
            string sessionId,
            Action<WarpModeEvent> handler)
        {
            _registry = registry;
            _sessionId = sessionId;
            _handler = handler;
            _registry.SessionChanged += OnSessionChanged;
        }

        public bool TryAttach()
        {
            if (!_registry.TryGet(_sessionId, out var session))
                return false;

            Attach(session);
            return _pubSub is not null;
        }

        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                _disposed = true;
                _registry.SessionChanged -= OnSessionChanged;
                Detach();
            }
        }

        private void OnSessionChanged(object? sender, EmulatorRuntimeSession session)
        {
            if (!string.Equals(session.SessionId, _sessionId, StringComparison.OrdinalIgnoreCase))
                return;

            Attach(session);
        }

        private void Attach(EmulatorRuntimeSession session)
        {
            lock (_syncRoot)
            {
                if (_disposed)
                    return;

                Detach();
                if (session.Machine.PubSub is not { } pubSub)
                    return;

                _pubSub = pubSub;
                _handle = pubSub.Subscribe(WarpModeEvent.Topic, _handler);
            }
        }

        private void Detach()
        {
            if (_pubSub is not null && _handle.IsValid)
                _pubSub.Unsubscribe(_handle);

            _pubSub = null;
            _handle = SubscriptionHandle.Invalid;
        }
    }
}
