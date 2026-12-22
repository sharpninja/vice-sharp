using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ViceSharp.Abstractions;
using ViceSharp.Avalonia.Host;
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
    private bool _returnsDesktopShutdownStatus;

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

    /// <summary>2026-12-18: preserves the original desktop close fault for TR-APP-EXCEPTION-002/terminal-on-unknown-or-failure.</summary>
    internal Exception? DesktopShutdownFault { get; private set; }

    /// <summary>Registers the entry point that returns the desktop failure status to the process.</summary>
    internal void EnableManagedDesktopShutdownStatus() => _returnsDesktopShutdownStatus = true;

    /// <summary>
    /// 2026-12-18: FR-APP-EXCEPTION-001/terminal-disposition hands a reported close fault to the desktop lifetime.
    /// Allow the native close callback to return so Windows can finish closing the window.
    /// </summary>
    internal bool TryRecordDesktopShutdownFault(Exception fault)
    {
        if (!_returnsDesktopShutdownStatus || ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime)
            return false;

        DesktopShutdownFault ??= fault;
        return true;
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
        FinishShutdown(reporter, _ => cleanup(), budget);

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-002/secondary-faults preserves the first
    /// original fault and reports each subsequent cleanup failure in order.
    /// </summary>
    internal static void FinishShutdown(AppExceptionBoundary reporter,
        Func<Task<IReadOnlyList<Exception>>> cleanup, TimeSpan budget) =>
        FinishShutdown(reporter, async recordFault =>
        {
            foreach (var fault in await cleanup().ConfigureAwait(false))
                recordFault(fault);
        }, budget);

    /// <summary>Finishes shutdown within its budget and reports faults already observed by individual stages.</summary>
    /// <remarks>2026-12-19: TR-APP-EXCEPTION-002/secondary-faults and FR-APP-EXCEPTION-003/log-before-exit.
    /// Keep the first observed fault as the terminal cause even when a later stage misses the deadline.
    /// 2026-12-22: Forward faults caught after the deadline even if finalization stays pending.</remarks>
    internal static void FinishShutdown(AppExceptionBoundary reporter,
        Func<Action<Exception>, Task> cleanup, TimeSpan budget, bool rollingBackStartup = false)
    {
        var boundary = rollingBackStartup ? "desktop-entry" : "desktop-shutdown";
        var faults = new CleanupFaultBuffer(fault => reporter.ReportSecondary(boundary, "late-cleanup-failed", fault));
        var finalization = Task.Run(() => faults.RunAsync(cleanup));
        var finished = Task.WhenAny(finalization, Task.Delay(budget)).GetAwaiter().GetResult() == finalization;
        var observed = faults.Snapshot();
        try
        {
            if (!rollingBackStartup && observed.Length > 0)
                reporter.Run(boundary, () => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(observed[0]));
        }
        finally
        {
            foreach (var fault in observed.Skip(rollingBackStartup ? 0 : 1))
                reporter.ReportSecondary(boundary, rollingBackStartup ? "rollback-failed" : "cleanup-failed", fault);

            if (!finished)
            {
                ReportShutdownDeadline(reporter, boundary, rollingBackStartup, observed.Length > 0);
                faults.ForwardLateFaults(observed.Length);
            }
        }
    }

    /// <summary>Reports the deadline separately from faults already observed at shutdown.</summary>
    /// <remarks>2026-12-22: TR-APP-EXCEPTION-002/secondary-faults records the deadline before forwarding late faults.</remarks>
    private static void ReportShutdownDeadline(AppExceptionBoundary reporter, string boundary, bool rollingBackStartup,
        bool observedFault)
    {
        var timeout = new TimeoutException(rollingBackStartup
            ? "Desktop startup rollback exceeded its exit budget."
            : "Desktop cleanup exceeded its exit budget.");
        if (rollingBackStartup || observedFault)
            reporter.ReportSecondary(boundary, rollingBackStartup ? "rollback-timeout" : "cleanup-timeout", timeout);
        else
            reporter.ReportStopped(boundary, timeout);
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
