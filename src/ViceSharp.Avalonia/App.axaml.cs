using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ViceSharp.Abstractions;
#if REMOTECONTROL
using System.Net;
using Avalonia.Controls.Primitives;
using Avalonia.RemoteControl.Server;
using Avalonia.RemoteControl.Server.Hosting;
using Microsoft.Extensions.DependencyInjection;
#endif

namespace ViceSharp.Avalonia;

/// <summary>Initializes application lifetimes and the existing opt-in development tooling.</summary>
/// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 section 12: explicitly retain the existing Integer/current-culture parsing in the conditional development inspector; runtime defaults and gates are unchanged.</remarks>
public partial class App : Application
{
    private readonly Func<Window> _createMainWindow;
    private readonly AppExceptionBoundary _exceptionReporter;

    /// <summary>Starts the regular ViceSharp desktop shell.</summary>
    public App() : this(static () => new MainWindow())
    {
    }

    /// <summary>2026-11-26: injects an isolated window factory for TEST-APP-EXCEPTION-001 real lifetime probes.</summary>
    internal App(Func<Window> createMainWindow, AppExceptionBoundary? exceptionReporter = null)
    {
        _createMainWindow = createMainWindow;
        _exceptionReporter = exceptionReporter ?? AppExceptionBoundary.Process;
    }

#if REMOTECONTROL
    // UI-REMOTECTRL-001: keep the lifetime registration + provider alive for the
    // process lifetime so the embedded remote-control server is started on
    // Avalonia startup and stopped on exit. Debug-only dev tooling, disabled
    // at runtime by default unless explicitly enabled through configuration.
    private IServiceProvider? _remoteControlServices;
    private IDisposable? _remoteControlLifetime;
#endif

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>2026-11-26: observe escaping UI faults under TR-APP-EXCEPTION-001 notification-semantics.</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var detachObserver = ObserveDispatcher(Dispatcher.UIThread, _exceptionReporter);
            desktop.Exit += (_, _) => detachObserver();
            desktop.MainWindow = _createMainWindow();
#if REMOTECONTROL
            TryStartRemoteControl(desktop);
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Observes escaping UI faults until the lifetime ends. The handler leaves disposition to Avalonia.
    /// 2026-11-26: TR-APP-EXCEPTION-001 registration-lifecycle and notification-semantics.
    /// </summary>
    internal static Action ObserveDispatcher(Dispatcher dispatcher, AppExceptionBoundary reporter)
    {
        void OnFault(object sender, DispatcherUnhandledExceptionEventArgs args) =>
            reporter.ReportTerminal("desktop-dispatch", args.Exception);

        dispatcher.UnhandledException += OnFault;
        return () => dispatcher.UnhandledException -= OnFault;
    }

    /// <summary>
    /// Finishes app-owned cleanup within the supplied budget, reporting failures before returning to the exit path.
    /// 2026-11-26: TEST-APP-EXCEPTION-003 log-before-disposal and TR-APP-EXCEPTION-003 early-and-terminal.
    /// 2026-11-26: TR-APP-EXCEPTION-002 secondary-faults and TEST-APP-EXCEPTION-002
    /// secondary-failure. Preserve the timeout and report later cleanup faults off the exit path.
    /// </summary>
    internal static void FinishShutdown(AppExceptionBoundary reporter, Func<Task> cleanup, TimeSpan budget) =>
        FinishShutdown(reporter, async () =>
        {
            await cleanup().ConfigureAwait(false);
            return Array.Empty<Exception>();
        }, budget);

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-002/secondary-faults preserves the first
    /// original fault and reports each subsequent cleanup failure in order.
    /// </summary>
    internal static void FinishShutdown(AppExceptionBoundary reporter,
        Func<Task<IReadOnlyList<Exception>>> cleanup, TimeSpan budget, bool rollingBackStartup = false)
    {
        var boundary = rollingBackStartup ? "desktop-entry" : "desktop-shutdown";
        var secondaryDisposition = rollingBackStartup ? "rollback-failed" : "cleanup-failed";
        var finalization = Task.Run(cleanup);
        IReadOnlyList<Exception> faults = [];
        try
        {
            if (rollingBackStartup)
                Finish();
            else
                reporter.Run("desktop-shutdown", Finish);
        }
        catch (Exception fault) when (rollingBackStartup)
        {
            reporter.ReportSecondary("desktop-entry", "rollback-failed", fault);
        }
        finally
        {
            foreach (var fault in faults.Skip(rollingBackStartup ? 0 : 1))
                reporter.ReportSecondary(boundary, secondaryDisposition, fault);
        }

        void Finish()
        {
            if (Task.WhenAny(finalization, Task.Delay(budget)).GetAwaiter().GetResult() == finalization)
            {
                faults = finalization.GetAwaiter().GetResult();
                if (!rollingBackStartup && faults.Count > 0)
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(faults[0]);
                return;
            }

            if (rollingBackStartup)
                reporter.ReportSecondary("desktop-entry", "rollback-timeout", new TimeoutException("Desktop startup rollback exceeded its exit budget."));
            else
                reporter.ReportStopped("desktop-shutdown", new TimeoutException("Desktop cleanup exceeded its exit budget."));

            // Work that misses its budget can still fail while managed execution remains available.
            _ = finalization.ContinueWith(task =>
            {
                var lateFaults = task.IsCompletedSuccessfully ? task.Result : task.Exception?.InnerExceptions;
                if (lateFaults is not null)
                {
                    foreach (var fault in lateFaults)
                        reporter.ReportSecondary(boundary, "late-cleanup-failed", fault);
                }
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

#if REMOTECONTROL
    /// <summary>
    /// UI-REMOTECTRL-001: optionally start the embeddable Avalonia.RemoteControl
    /// gRPC server for live visual-tree inspection. Disabled by default; it only
    /// runs when <c>VICESHARP_REMOTECONTROL_ENABLE</c> is truthy, and then only
    /// with a bearer token so the loopback transport is never anonymous.
    /// </summary>
    private void TryStartRemoteControl(IClassicDesktopStyleApplicationLifetime desktop)
    {
        if (!IsTruthy(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_ENABLE")))
            return;

        var token = Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
        {
            // Fail closed: an enabled-but-tokenless transport would be rejected by
            // startup validation anyway, so do not even register the host.
            return;
        }

        var services = new ServiceCollection();
        services.AddAvaloniaRemoteControl(options =>
        {
            options.IsEnabled = true;
            options.AuthenticationToken = token;
            options.AuthenticatedClientIdentity = "vicesharp-inspector";

            if (TryParseHost(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_HOST"), out var host))
                options.Host = host;

            // 2026-12-12: retain the existing Integer/current-culture port parsing explicitly.
            if (int.TryParse(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_PORT"), global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.CurrentCulture, out var port) && port > 0)
                options.Port = port;

            // Interaction + live frames stay deny-by-default; opt in explicitly.
            var allowActions = IsTruthy(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_ALLOW_ACTIONS"));
            options.AllowRemoteFrames = IsTruthy(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_ALLOW_FRAMES"));
            options.AllowRemoteInput = allowActions
                && IsTruthy(Environment.GetEnvironmentVariable("VICESHARP_REMOTECONTROL_ALLOW_INPUT"));
            ApplyRemoteControlActionGates(options, allowActions);
        });

        // Override the default no-op root provider so snapshots see the live window.
        services.AddSingleton<IRemoteControlRootProvider>(new MainWindowRootProvider(desktop));

        _remoteControlServices = services.BuildServiceProvider();
        _remoteControlLifetime = desktop.AttachAvaloniaRemoteControl(_remoteControlServices);
    }

    /// <summary>
    /// TEST-UISET-002: fail-closed property mutation unless remote actions are
    /// enabled. When actions are on, allow-list the Settings inventory writes
    /// (IsChecked, SelectedIndex, SelectedItem, Value, Text).
    /// </summary>
    public static void ApplyRemoteControlActionGates(AvaloniaRemoteControlOptions options, bool allowActions)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.AllowRemoteActions = allowActions;
        if (!allowActions)
            return;

        options.AllowedMutableProperties.Add(nameof(CheckBox.IsChecked));
        options.AllowedMutableProperties.Add(nameof(ComboBox.SelectedIndex));
        options.AllowedMutableProperties.Add(nameof(ComboBox.SelectedItem));
        options.AllowedMutableProperties.Add(nameof(RangeBase.Value));
        options.AllowedMutableProperties.Add(nameof(TextBox.Text));
    }

    private static bool IsTruthy(string? value)
        => value is not null
            && (value.Equals("1", StringComparison.OrdinalIgnoreCase)
                || value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                || value.Equals("on", StringComparison.OrdinalIgnoreCase));

    private static bool TryParseHost(string? value, out IPAddress host)
    {
        if (!string.IsNullOrWhiteSpace(value) && IPAddress.TryParse(value, out var parsed))
        {
            host = parsed;
            return true;
        }

        host = IPAddress.Loopback;
        return false;
    }

    /// <summary>
    /// Returns the desktop main window as the remote-control inspection root.
    /// </summary>
    private sealed class MainWindowRootProvider(IClassicDesktopStyleApplicationLifetime desktop)
        : IRemoteControlRootProvider
    {
        public Control? GetRootControl() => desktop.MainWindow;
    }
#endif
}
