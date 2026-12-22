using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using global::Avalonia;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Threading;
using Microsoft.Extensions.Logging;
using ViceSharp.Abstractions;
using ViceSharp.Avalonia;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using ViceSharp.Avalonia.ViewModels;

namespace ViceSharp.AppException.Probe;

/// <summary>
/// Runs CLR probes without the xUnit runner's own process-wide fault handlers.
/// 2026-11-26: TEST-APP-EXCEPTION-001 terminal-and-unobserved and registration-and-task-owner.
/// </summary>
internal static partial class Program
{
    private const string WorkerMarker = "vicesharp-test-fatal-worker";
    private const string PropagatingWorkerMarker = "vicesharp-test-propagating-worker";
    private const string TaskMarker = "vicesharp-test-unobserved-task";
    private const string ContinuedMarker = "vicesharp-test-child-continued";
    private const string NoStderrMarker = "vicesharp-test-no-stderr";

    /// <summary>Runs the selected notification path after two observer-install requests.</summary>
    /// <remarks>2026-12-19: routes TEST-APP-EXCEPTION-002/secondary-failure to the native shutdown probe.</remarks>
    [STAThread]
    private static async Task<int> Main(string[] args)
    {
        if (args is [NoStderrMarker, var logDirectory])
            return OperatingSystem.IsWindows() ? RunWithoutStderr(logDirectory) : 2;
        if (args is ["blocked-log", var route])
            return RunBlockedLog(route);
        if (args is ["saturated-log"])
            return await RunSaturatedLoggingAsync(4).ConfigureAwait(false);
        if (args is ["overlapping-terminal"])
            return await RunSaturatedLoggingAsync(0).ConfigureAwait(false);
        if (args is ["native-desktop-dispatcher-fault", var dispatcherScratch])
            return RunNativeDispatcherFault(dispatcherScratch);
        if (args is ["native-helper-dispatcher-fault"])
            return RunNativeDispatcherFault();

        AppExceptionBoundary.Process.InstallProcessObservers();
        AppExceptionBoundary.Process.InstallProcessObservers();
        if (args is [PropagatingWorkerMarker])
            return RunPropagatingWorker();
        if (args is ["native-desktop", var scratch])
            return RunNativeDesktop(scratch);
        if (args is ["native-desktop-startup-rollback", var rollbackScratch])
            return RunNativeDesktopStartupRollback(rollbackScratch);
        if (args is ["native-desktop-fallback", var fallbackScratch])
            return RunNativeDesktopFallback(fallbackScratch);
        if (args is ["native-desktop-fallback-rejected", var rejectionScratch])
            return RunNativeDesktopFallback(rejectionScratch, failPublicationCleanup: true);
        if (args is ["native-desktop-nested-shutdown" or "native-desktop-shutdown-deadline", var shutdownScratch])
            return DesktopShutdownProbe.Run(shutdownScratch, holdDisposal: args[0] is "native-desktop-shutdown-deadline");
        if (args is ["desktop-host-config-root" or "native-host-prepublication-rollback", var configScratch])
            return await (args[0] is "desktop-host-config-root"
                ? RunDesktopHostConfigRootAsync(configScratch)
                : DesktopShutdownProbe.RunPrepublicationRollbackAsync(configScratch)).ConfigureAwait(false);
        if (args is ["native-helper-close"])
            return RunNativeHelperClose();

        if (args is [WorkerMarker])
        {
            var worker = new Thread(static () => throw new InvalidOperationException(WorkerMarker));
            worker.Start();
            worker.Join();
            Console.WriteLine(ContinuedMarker);
            return 1;
        }

        if (args is not [TaskMarker])
            return 2;

        return await RunUnobservedTaskAsync().ConfigureAwait(false);
    }

    /// <summary>Starts the real desktop host with separate state and launch directories for TEST-CFG-001/desktop-host-config-root.</summary>
    private static async Task<int> RunDesktopHostConfigRootAsync(string scratch)
    {
        var launchDirectory = Directory.CreateDirectory(Path.Combine(scratch, "launch")).FullName;
        Environment.CurrentDirectory = launchDirectory;
        Environment.SetEnvironmentVariable(DesktopStatePaths.OverrideVariable, Path.Combine(scratch, "state"));
        File.WriteAllText(Path.Combine(launchDirectory, "appsettings.json"), "{ invalid JSON");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var host = await InProcessGrpcHost.StartAsync(timeout.Token, Path.Combine(scratch, "attach.json")).ConfigureAwait(false);
        await host.DisposeAsync().ConfigureAwait(false);
        return 0;
    }

    /// <summary>Observe the CLR notification for the deliberately unobserved task fault.</summary>
    private static async Task<int> RunUnobservedTaskAsync()
    {
        using var delivered = new ManualResetEventSlim();
        void ObserveDelivery(object? sender, UnobservedTaskExceptionEventArgs eventArgs)
        {
            if (eventArgs.Exception.InnerExceptions.Any(exception => exception.Message is TaskMarker))
                delivered.Set();
        }

        TaskScheduler.UnobservedTaskException += ObserveDelivery;
        try
        {
            LeaveFaultUnobserved();
            for (var attempt = 0; attempt < 30 && !delivered.IsSet; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Task.Delay(TimeSpan.FromMilliseconds(100)).ConfigureAwait(false);
            }

            if (!delivered.IsSet)
                return 3;

            Console.WriteLine(ContinuedMarker);
            return 0;
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= ObserveDelivery;
        }
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-003/provider-failure. Leave the selected
    /// provider blocked until child exit and report the observed disposition.
    /// </summary>
    private static int RunBlockedLog(string route)
    {
        const string boundary = "blocked-report-probe";
        var fault = new InvalidOperationException("vicesharp-test-blocked-log");
        var attempt = new BlockedAttempt();
        bool ContainsOriginal(string? message) =>
            message is not null && message.Contains(boundary, StringComparison.Ordinal) &&
            message.Contains(fault.Message, StringComparison.Ordinal);
        var provider = route switch
        {
            "provider" => new HeldLogger(attempt, fault),
            "stderr" => AppExceptionBoundary.CreateBootstrapLogger(
                () => new HeldWriter(attempt, ContainsOriginal),
                _ => attempt.Block(false)),
            "fallback" => AppExceptionBoundary.CreateBootstrapLogger(
                static () => null, message => attempt.Block(ContainsOriginal(message))),
            _ => throw new ArgumentOutOfRangeException(nameof(route)),
        };
        var reporter = new AppExceptionBoundary(provider);
        if (route is "provider")
            attempt.Reenter = () => reporter.ReportStopped("nested-provider-report", fault);

        var clock = Stopwatch.StartNew();
        int outcome;
        if (route is "provider")
        {
            outcome = reporter.Recover(boundary, fault, static () => 73, static result => result == 73);
        }
        else
        {
            try
            {
                outcome = reporter.Run<int>(boundary, () => throw fault);
            }
            catch (InvalidOperationException escaping) when (ReferenceEquals(escaping, fault))
            {
                outcome = 17;
            }
        }

        Console.WriteLine(FormattableString.Invariant(
            $"bounded-log {route} {attempt.Count} {attempt.OriginalObserved} {clock.ElapsedMilliseconds}"));
        return outcome;
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/provider-failure and duplicate-incident
    /// hold four recoverable reports and overlap terminal delivery before the sink emits.
    /// </summary>
    private static async Task<int> RunSaturatedLoggingAsync(int blockedReports)
    {
        var primary = new InvalidOperationException("saturated-fatal-report");
        var recoverable = new BlockedAttempt();
        var logger = new SaturatedLogger(recoverable, primary);
        var reporter = new AppExceptionBoundary(logger);
        for (var i = 0; i < blockedReports; i++)
            reporter.ReportStopped("recoverable", new InvalidOperationException("blocked recoverable"));
        if (!SpinWait.SpinUntil(() => recoverable.Count == blockedReports, TimeSpan.FromSeconds(5)))
            return 3;

        var clock = Stopwatch.StartNew();
        var terminalOwner = Task.Run(() =>
        {
            try
            {
                return reporter.Run<int>("desktop-entry", () => throw primary);
            }
            catch (InvalidOperationException fault) when (ReferenceEquals(fault, primary))
            {
                return 17;
            }
        });

        try
        {
            await logger.FatalStarting.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            reporter.ReportTerminal("clr-terminal", primary);
        }
        finally
        {
            logger.AllowFatal.TrySetResult();
        }

        var outcome = await terminalOwner.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await logger.FatalLogged.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Console.WriteLine(FormattableString.Invariant(
            $"saturated-log {recoverable.Count} {logger.CriticalAttempts} {logger.OriginalObserved} {clock.ElapsedMilliseconds}"));
        return outcome;
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident holds the first
    /// Critical attempt at IsEnabled until the competing observer has returned.
    /// </summary>
    private sealed class SaturatedLogger(BlockedAttempt recoverable, Exception primary) : ILogger
    {
        private int _criticalAttempts;
        private int _originalObserved;

        public TaskCompletionSource FatalStarting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource AllowFatal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource FatalLogged { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int CriticalAttempts => Volatile.Read(ref _criticalAttempts);
        public bool OriginalObserved => Volatile.Read(ref _originalObserved) != 0;

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel)
        {
            if (logLevel == LogLevel.Critical)
            {
                Interlocked.Increment(ref _criticalAttempts);
                FatalStarting.TrySetResult();
                AllowFatal.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
            }

            return true;
        }

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
                recoverable.Block(false);
            else if (logLevel == LogLevel.Critical)
            {
                if (eventId.Id == 101 && ReferenceEquals(exception, primary))
                    Volatile.Write(ref _originalObserved, 1);
                FatalLogged.TrySetResult();
            }
        }
    }

    /// <summary>Records a sink attempt and holds it for the rest of the probe process lifetime.</summary>
    private sealed class BlockedAttempt
    {
        private readonly TaskCompletionSource _neverReleased = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _count;
        private int _originalObserved;

        /// <summary>Number of sink attempts, including attempted recursive reports.</summary>
        public int Count => Volatile.Read(ref _count);
        /// <summary>Whether the blocked sink received the original diagnostic.</summary>
        public bool OriginalObserved => Volatile.Read(ref _originalObserved) != 0;
        /// <summary>Allows the probe provider to deliberately re-enter the reporter once.</summary>
        public Action? Reenter { get; set; }

        /// <summary>Records the attempt before blocking the provider without a release.</summary>
        public void Block(bool originalObserved)
        {
            if (originalObserved)
                Interlocked.Exchange(ref _originalObserved, 1);
            if (Interlocked.Increment(ref _count) == 1)
                Reenter?.Invoke();
            _neverReleased.Task.GetAwaiter().GetResult();
        }
    }

    /// <summary>Blocks stderr after retaining the formatted original exception as a test observation.</summary>
    private sealed class HeldWriter(BlockedAttempt attempt, Func<string?, bool> containsOriginal) : TextWriter
    {
        /// <inheritdoc />
        public override Encoding Encoding => Encoding.UTF8;
        /// <inheritdoc />
        public override void WriteLine(string? value) => attempt.Block(containsOriginal(value));
    }

    /// <summary>Blocks ILogger after observing the original exception and structured event.</summary>
    private sealed class HeldLogger(BlockedAttempt attempt, Exception original) : ILogger
    {
        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;
        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter) =>
            attempt.Block(logLevel == LogLevel.Error && eventId.Id == 101 && ReferenceEquals(original, exception));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident rethrows through
    /// two real owners and then out of a worker thread to the CLR.
    /// </summary>
    private static int RunPropagatingWorker()
    {
        var reporter = AppExceptionBoundary.Process;
        var fault = new InvalidOperationException(PropagatingWorkerMarker);
        var worker = new Thread(() => reporter.Run("enclosing-worker",
            () => reporter.Run("owned-worker", () => throw fault)));
        worker.Start();
        worker.Join();
        Console.WriteLine(ContinuedMarker);
        return 1;
    }

    /// <summary>2026-11-26: tests the production bootstrap code after explicitly removing the Windows error handle.</summary>
    private static int RunWithoutStderr(string logDirectory)
    {
        if (!SetStdHandle(-12, nint.Zero))
            return 3;
        using var stream = Console.OpenStandardError();
        if (!ReferenceEquals(stream, Stream.Null))
            return 4;

        var reporter = new AppExceptionBoundary(AppExceptionBoundary.CreateBootstrapLogger(() => logDirectory));
        var fault = new InvalidOperationException(NoStderrMarker);
        try
        {
            return reporter.Run<int>("desktop-entry", () => throw fault);
        }
        catch (InvalidOperationException original) when (ReferenceEquals(original, fault))
        {
            return 17;
        }
    }

    /// <summary>Changes only the current disposable probe process's standard handle.</summary>
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetStdHandle(int standardHandle, nint handle);

    /// <summary>Runs the native Avalonia lifetime using the actual window and an isolated settings store.</summary>
    private static int RunNativeDesktop(string scratch) => AppExceptionBoundary.Process.Run("desktop-entry", () =>
    {
        Console.WriteLine("vicesharp-test-desktop-initializing");
        var application = AppBuilder.Configure(() => new App(() =>
        {
            var window = new MainWindow(new SessionPersistence(scratch),
                new DisconnectedHostProtocolClient("APP-EXCEPTION-001 isolated validation"));
            window.Opened += (_, _) =>
            {
                Console.WriteLine("vicesharp-test-desktop-opened");
                Dispatcher.UIThread.Post(window.Close);
            };
            window.Closed += (_, _) => Console.WriteLine("vicesharp-test-desktop-closed");
            return window;
        }));
        // Win32 remains native, but SSH Session 0 has no stable GPU compositor.
        application.With(new Win32PlatformOptions
        {
            RenderingMode = [Win32RenderingMode.Software],
            CompositionMode = [Win32CompositionMode.RedirectionSurface],
        });
        return application.UsePlatformDetect().WithInterFont().LogToTrace().StartWithClassicDesktopLifetime([]);
    });

    /// <summary>TEST-APP-EXCEPTION-002/fault-isolation checks the actual window's host handoff before process exit.</summary>
    private static int RunNativeDesktopStartupRollback(string scratch)
    {
        Environment.SetEnvironmentVariable("VICESHARP_DESKTOP_STATE_DIR", scratch);
        Environment.SetEnvironmentVariable("VICESHARP_HOST_URI", null);
        Environment.SetEnvironmentVariable("VICESHARP_ARCHITECTURE", "vic20");
        var publication = Path.Combine(scratch, "data", "ViceSharp", "debug-attach.json");
        var primary = new IOException("vicesharp-test-window-handoff-fault");
        Uri? endpoint = null;

        try
        {
            return AppExceptionBoundary.Process.Run("desktop-entry", () =>
            {
                var application = AppBuilder.Configure(() => new App(() =>
                    new MainWindow(new SessionPersistence(scratch), hostClient: null, localHostAcquired: host =>
                    {
                        endpoint = host.Endpoint;
                        Console.WriteLine($"handoff-published {File.Exists(publication)} {IsListening(endpoint)}");
                        throw primary;
                    })));
                if (OperatingSystem.IsWindows())
                {
                    application.With(new Win32PlatformOptions
                    {
                        RenderingMode = [Win32RenderingMode.Software],
                        CompositionMode = [Win32CompositionMode.RedirectionSurface],
                    });
                }

                return application.UsePlatformDetect().WithInterFont().LogToTrace().StartWithClassicDesktopLifetime([]);
            });
        }
        catch (IOException caught) when (ReferenceEquals(primary, caught) && endpoint is not null)
        {
            Console.WriteLine($"handoff-rollback {File.Exists(publication)} {IsListening(endpoint)}");
            return 17;
        }
    }

    /// <summary>2026-12-18: TEST-APP-EXCEPTION-002/recover-eligible observes real window recovery after binding failure.</summary>
    private static int RunNativeDesktopFallback(string scratch, bool failPublicationCleanup = false)
    {
        Environment.SetEnvironmentVariable("VICESHARP_DESKTOP_STATE_DIR", scratch);
        Environment.SetEnvironmentVariable("VICESHARP_HOST_URI", null);
        Environment.SetEnvironmentVariable("VICESHARP_ARCHITECTURE", "vic20");
        var publication = DebugAttachFilePublisher.DefaultPath;
        var original = new IOException("vicesharp-test-window-binding-fault");
        Uri? endpoint = null;
        var reports = new ConcurrentQueue<bool>();
        var reporter = new AppExceptionBoundary(new RecoveryProbeLogger(reports.Enqueue, original));

        var application = AppBuilder.Configure(() => new App(() =>
        {
            var window = new MainWindow(new SessionPersistence(scratch), hostClient: null, exceptionReporter: reporter,
                beforeLocalHostBinding: host =>
                {
                    endpoint = host.Endpoint;
                    Console.WriteLine($"desktop-fallback published {File.Exists(publication)} {IsListening(endpoint)}");
                    if (failPublicationCleanup)
                        InvalidatePublicationLock(host);
                    throw original;
                });
            window.Opened += (_, _) => ObserveFallbackAtOpen(window, reports.ToArray(), publication, endpoint!, original);
            window.Closed += (_, _) =>
            {
                if (reports.Count != 1)
                    Console.WriteLine($"desktop-fallback report-count {reports.Count}");
                Console.WriteLine("desktop-fallback closed");
            };
            return window;
        }, reporter));
        if (OperatingSystem.IsWindows())
        {
            application.With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.RedirectionSurface],
            });
        }

        try
        {
            return AppExceptionBoundary.Process.Run("desktop-entry",
                () => application.UsePlatformDetect().WithInterFont().LogToTrace().StartWithClassicDesktopLifetime([]));
        }
        catch (IOException caught) when (failPublicationCleanup && endpoint is not null)
        {
            Console.WriteLine($"desktop-fallback rejected {ReferenceEquals(original, caught)} {File.Exists(publication)} {IsListening(endpoint)}");
            return 17;
        }
    }

    /// <summary>2026-12-18: verifies TEST-APP-EXCEPTION-002/fault-isolation at first open, outside the bounded logger callback.</summary>
    private static void ObserveFallbackAtOpen(MainWindow window, bool[] reportsAtOpen, string publication,
        Uri endpoint, Exception original)
    {
        var stillPublished = File.Exists(publication);
        var stillListening = IsListening(endpoint);
        foreach (var same in reportsAtOpen)
            Console.WriteLine($"desktop-fallback recovered {same} {stillPublished} {stillListening}");
        var expected = $"Could not start local emulator host: {original.Message}";
        var reason = ((AttachPanelViewModel)window.DataContext!).StatusText;
        Console.WriteLine($"desktop-fallback opened {string.Equals(expected, reason, StringComparison.Ordinal)}");
        Dispatcher.UIThread.Post(window.Close);
    }

    /// <summary>2026-12-18: forces TEST-APP-EXCEPTION-002/secondary-failure at the acquired publication's disposal step.</summary>
    internal static void InvalidatePublicationLock(InProcessGrpcHost host)
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var publisher = typeof(InProcessGrpcHost).GetField("_debugAttachFilePublisher", fields)!.GetValue(host);
        var publicationLock = (SemaphoreSlim)typeof(DebugAttachFilePublisher).GetField("_writeLock", fields)!.GetValue(publisher)!;
        publicationLock.Dispose();
    }

    /// <summary>2026-12-18: TEST-APP-EXCEPTION-002/fault-isolation independently probes the actual listener.</summary>
    internal static bool IsListening(Uri endpoint)
    {
        using var client = new TcpClient();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            client.ConnectAsync(endpoint.Host, endpoint.Port, deadline.Token).AsTask().GetAwaiter().GetResult();
            return true;
        }
        catch (SocketException fault) when (fault.SocketErrorCode == SocketError.ConnectionRefused)
        {
            return false;
        }
    }

    /// <summary>2026-12-18: captures real recovery disposition and exception identity for TEST-APP-EXCEPTION-002/recover-eligible.</summary>
    private sealed class RecoveryProbeLogger(Action<bool> recovery, Exception original) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error && eventId.Id == 101 &&
                state is IReadOnlyList<KeyValuePair<string, object?>> fields &&
                fields.Any(static field => field.Key is "Boundary" && field.Value is "host-session") &&
                fields.Any(static field => field.Key is "Disposition" && field.Value is "recovered"))
                recovery(ReferenceEquals(original, exception));
        }
    }

    /// <summary>Exercises the native helper lifetime for TEST-APP-EXCEPTION-001 and TEST-APP-EXCEPTION-002.</summary>
    private static int RunNativeHelperClose() => AppExceptionBoundary.Process.Run("helper-entry", () =>
    {
        var application = ViceSharp.AdhocHelper.Program.BuildAvaloniaApp();
        if (OperatingSystem.IsWindows())
        {
            application.With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.RedirectionSurface],
            });
        }

        application.AfterSetup(builder => Dispatcher.UIThread.Post(() =>
        {
            var lifetime = (IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;
            var helper = (ViceSharp.AdhocHelper.MainWindow)lifetime.MainWindow!;
            helper.Closed += (_, _) => Console.Error.WriteLine("vicesharp-test-helper-close-completed");
            _ = helper.RunOwnedFileTaskAsync("helper-open", token =>
            {
                token.Register(static () =>
                {
                    Thread.Sleep(125);
                    throw new InvalidOperationException("vicesharp-test-helper-close-callback");
                });
                return Task.CompletedTask;
            });
            helper.Close();
        }, DispatcherPriority.Background));

        return application.StartWithClassicDesktopLifetime([]);
    });

    /// <summary>TEST-APP-EXCEPTION-001/terminal-and-unobserved exercises the running native dispatcher.</summary>
    private static int RunNativeDispatcherFault(string? settingsPath = null)
    {
        var fault = new InvalidOperationException("vicesharp-test-native-dispatcher-fault");
        var reporter = new AppExceptionBoundary(new DispatcherProbeLogger(fault));
        reporter.InstallProcessObservers();
        return settingsPath is null
            ? ViceSharp.AdhocHelper.Program.RunDesktopLifetime(
                () => ConfigureDispatcherProbe(ViceSharp.AdhocHelper.Program.BuildAvaloniaApp(), fault), [], reporter)
            : reporter.Run("desktop-entry", () => ConfigureDispatcherProbe(
                AppBuilder.Configure(() => new App(() => new MainWindow(new SessionPersistence(settingsPath),
                    new DisconnectedHostProtocolClient("APP-EXCEPTION-001 dispatcher probe")), reporter))
                    .UsePlatformDetect().WithInterFont().LogToTrace(), fault).StartWithClassicDesktopLifetime([]));
    }

    /// <summary>Posts a fault and separate continuation after the native application has initialized.</summary>
    private static AppBuilder ConfigureDispatcherProbe(AppBuilder application, Exception fault)
    {
        if (OperatingSystem.IsWindows())
        {
            application.With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.RedirectionSurface],
            });
        }

        return application.AfterSetup(_ => Dispatcher.UIThread.Post(() =>
        {
            Dispatcher.UIThread.UnhandledException += (_, args) =>
                Console.Error.WriteLine($"dispatcher-observed {args.Handled} {ReferenceEquals(fault, args.Exception)}");
            Console.Error.WriteLine("dispatcher-entered");
            Dispatcher.UIThread.Post(() => Console.Error.WriteLine("dispatcher-continued"), DispatcherPriority.Background);
            throw fault;
        }, DispatcherPriority.Background));
    }

    /// <summary>Reports in-process ILogger object identity at the terminal boundary.</summary>
    private sealed class DispatcherProbeLogger(Exception original) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Critical;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Critical && eventId.Id == 101 &&
                state is IReadOnlyList<KeyValuePair<string, object?>> fields)
            {
                var boundary = fields.First(field => field.Key is "Boundary").Value;
                Console.Error.WriteLine($"dispatcher-report {boundary} {ReferenceEquals(original, exception)}");
            }
        }
    }

    /// <summary>Drops the only strong task reference without reading its exception.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void LeaveFaultUnobserved()
    {
        var task = Task.FromException(new InvalidOperationException(TaskMarker));
        GC.KeepAlive(task);
    }
}
