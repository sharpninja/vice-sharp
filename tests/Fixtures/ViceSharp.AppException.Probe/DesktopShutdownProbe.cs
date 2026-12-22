using System.Diagnostics;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ViceSharp.Abstractions;
using ViceSharp.Avalonia;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;

namespace ViceSharp.AppException.Probe;

internal static class DesktopShutdownProbe
{
    /// <summary>2026-12-18: runs TEST-APP-EXCEPTION-002/secondary-failure through the native window and its hosted dependencies.</summary>
    /// <remarks>2026-12-19: includes the actual lifetime exit when final host disposal remains pending past the deadline.</remarks>
    internal static int Run(string scratch, bool holdDisposal = false)
    {
        Environment.SetEnvironmentVariable("VICESHARP_DESKTOP_STATE_DIR", scratch);
        Environment.SetEnvironmentVariable("VICESHARP_HOST_URI", null);
        Environment.SetEnvironmentVariable("VICESHARP_ARCHITECTURE", "vic20");
        var publication = DebugAttachFilePublisher.DefaultPath;
        var service = new FailingShutdownService(holdDisposal);
        var logger = new NestedShutdownLogger(service);
        var reporter = new AppExceptionBoundary(logger);
        InProcessGrpcHost? localHost = null;
        var runtime = AppBuilder.Configure(() => new App(() =>
        {
            var window = new MainWindow(new SessionPersistence(scratch), hostClient: null, exceptionReporter: reporter,
                localHostAcquired: host => localHost = host,
                configureLocalHostServices: services => services.AddSingleton<IHostedService>(_ => service));
            window.Closed += (_, _) => Console.WriteLine("desktop-shutdown-probe closed");
            window.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
            {
                Console.WriteLine($"desktop-shutdown-probe attached {File.Exists(publication)} {Program.IsListening(localHost!.Endpoint)}");
                Program.InvalidatePublicationLock(localHost);
                ObserveNativeClose(window);
            });
            return window;
        }, reporter));
        if (OperatingSystem.IsWindows())
        {
            runtime.With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.RedirectionSurface],
            });
        }

        var exitCode = ViceSharp.Avalonia.Program.StartDesktopLifetime(runtime.UsePlatformDetect().WithInterFont().LogToTrace(), []);
        var original = (runtime.Instance as App)?.DesktopShutdownFault;
        Console.WriteLine($"desktop-shutdown-retained {original is ObjectDisposedException && ReferenceEquals(logger.PrimaryFault, original)}");
        if (!holdDisposal)
            Console.WriteLine($"desktop-shutdown-probe exit {File.Exists(publication)} {Program.IsListening(localHost!.Endpoint)}");
        return exitCode;
    }

    /// <summary>2026-12-22: TEST-APP-EXCEPTION-002/secondary-failure injects a failed discovery publication,
    /// then a real hosted-service stop fault followed by held container disposal.</summary>
    internal static async Task<int> RunPrepublicationRollbackAsync(string scratch)
    {
        Environment.SetEnvironmentVariable("VICESHARP_DESKTOP_STATE_DIR", scratch);
        var blockedDirectory = Path.Combine(scratch, "blocked-publication");
        await File.WriteAllTextAsync(blockedDirectory, "publication requires a directory").ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var service = new FailingShutdownService(holdDisposal: true);
        var fallbackSuppressed = false;
        try
        {
            await InProcessGrpcHost.StartForDesktopAsync<int>(
                static _ => throw new InvalidOperationException("Publication unexpectedly reached desktop binding."),
                () => fallbackSuppressed = true, provisionDefaultRoms: false, cancellationToken: timeout.Token,
                debugAttachPath: Path.Combine(blockedDirectory, "debug-attach.json"),
                configureServices: services => services.AddSingleton<IHostedService>(_ => service)).ConfigureAwait(false);
        }
        catch (IOException original)
        {
            Console.WriteLine($"desktop-prepublication-fallback-suppressed {fallbackSuppressed}");
            Console.WriteLine($"desktop-prepublication-original {original.Message.Contains("blocked-publication", StringComparison.Ordinal)}");
            return fallbackSuppressed ? 0 : 3;
        }

        return 2;
    }

    /// <summary>2026-12-18: times the actual close call for TEST-APP-EXCEPTION-002/secondary-failure.</summary>
    private static void ObserveNativeClose(MainWindow window)
    {
        var elapsed = Stopwatch.StartNew();
        try
        {
            window.Close();
        }
        finally
        {
            Console.WriteLine($"desktop-shutdown-duration {elapsed.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    /// <summary>2026-12-18: injects distinct faults via real host stop and container disposal for TEST-APP-EXCEPTION-002/secondary-failure.</summary>
    /// <remarks>2026-12-19: TEST-APP-EXCEPTION-002/secondary-failure can hold disposal after the earlier publication and stop faults.</remarks>
    private sealed class FailingShutdownService(bool holdDisposal) : IHostedService, IAsyncDisposable
    {
        public Exception StopFault { get; } = new InvalidOperationException("Hosted service stop probe fault.");

        public Exception DisposeFault { get; } = new IOException("Hosted service disposal probe fault.");

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("desktop-shutdown-probe stop");
            return Task.FromException(StopFault);
        }

        public ValueTask DisposeAsync()
        {
            if (holdDisposal)
            {
                Console.WriteLine("desktop-shutdown-probe dispose-held");
                return new ValueTask(Task.Delay(Timeout.InfiniteTimeSpan));
            }

            Console.WriteLine("desktop-shutdown-probe dispose");
            return ValueTask.FromException(DisposeFault);
        }
    }

    /// <summary>2026-12-18: records the original cleanup exceptions and dispositions for TEST-APP-EXCEPTION-003/log-before-disposal.</summary>
    private sealed class NestedShutdownLogger(FailingShutdownService service) : ILogger
    {
        public Exception? PrimaryFault { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Critical or LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (state is not IReadOnlyList<KeyValuePair<string, object?>> fields ||
                !fields.Any(static field => field.Key is "Boundary" && field.Value is "desktop-shutdown"))
                return;

            if (eventId.Id == 101 && logLevel == LogLevel.Critical &&
                fields.Any(static field => field.Key is "Disposition" && field.Value is "terminate"))
            {
                PrimaryFault = exception;
                Console.WriteLine($"desktop-shutdown-probe primary {exception is ObjectDisposedException}");
            }
            else if (eventId.Id == 102 && logLevel == LogLevel.Error &&
                fields.Any(static field => field.Key is "Disposition" && field.Value is "cleanup-failed"))
            {
                var stage = ReferenceEquals(service.StopFault, exception) ? "stop" :
                    ReferenceEquals(service.DisposeFault, exception) ? "dispose" : "unknown";
                Console.WriteLine($"desktop-shutdown-probe secondary {stage} {stage is not "unknown"}");
            }
            else if (eventId.Id == 102 && logLevel == LogLevel.Error &&
                fields.Any(static field => field.Key is "Disposition" && field.Value is "cleanup-timeout"))
            {
                Console.WriteLine($"desktop-shutdown-probe secondary timeout {exception is TimeoutException}");
            }
            else
            {
                Console.WriteLine($"desktop-shutdown-probe unexpected-report {eventId.Id}");
            }
        }
    }
}
