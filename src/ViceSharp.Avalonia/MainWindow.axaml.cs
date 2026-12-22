using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Avalonia.Views;
using ViceSharp.Abstractions;
using ViceSharp.Host.Services;
using Protocol = ViceSharp.Protocol;

namespace ViceSharp.Avalonia;

/// <summary>Owns the existing desktop session presentation and UI event wiring.</summary>
/// <remarks>2026-12-12, TR-MVVM-001/ac-3 and FR-SIDEBARUI-001/ac-1: retain captured UI continuations, ordinal profile/options comparisons, enum values, and intentionally discarded dialog completion while making analyzer intent explicit.</remarks>
public partial class MainWindow : Window
{
    private readonly IHostProtocolClient _hostClient;
    private readonly InProcessGrpcHost? _localHost;
    private readonly ILocalVideoFrameSource? _localVideoFrameSource;
    private readonly AttachPanelViewModel _attachViewModel;
    private readonly ShellViewModel _shell;
    private readonly Persistence.SessionPersistence _persistence;
    private readonly AppExceptionBoundary _exceptionReporter;
    private readonly CancellationTokenSource _ownedUiTasks = new();
    private readonly CancellationToken _ownedUiTaskToken;
    private readonly StatusBarViewModel _statusBarViewModel = new();
    private readonly IecMonitorViewModel _iecMonitorViewModel = new();
    private readonly AttachPanelView _attachPanel;
    private readonly VideoSurface _video;
    private readonly DispatcherTimer _renderTimer;
    private readonly DispatcherTimer _statusTimer;
    private IDisposable? _warpModeSubscription;
    private bool _videoRecordingHotkeyActive;
    private bool _isEmulatorFullscreen;
    private WindowState _windowStateBeforeFullscreen = WindowState.Normal;
    private bool _paneOpenBeforeFullscreen = true;
    private DockPanel? _contentPanel;
    private ContentControl? _sidebarHost;
    private ContentControl? _videoHost;
    private Control? _menuBar;
    private Control? _statusBar;
    private Control? _iecMonitor;
    private readonly string? _startupFile;

    /// <summary>Creates the desktop window with its standard host and settings store.</summary>
    public MainWindow() : this(new Persistence.SessionPersistence(), hostClient: null)
    {
    }

    /// <summary>2026-11-26: permits TEST-APP-EXCEPTION-001 native lifetime probes with isolated host and storage.</summary>
    /// <remarks>
    /// 2026-12-18: TEST-APP-EXCEPTION-002/recover-eligible and fault-isolation observe the published host before desktop binding.
    /// TEST-APP-EXCEPTION-002/secondary-failure binds the normal close path to configurable host dependencies.
    /// </remarks>
    internal MainWindow(Persistence.SessionPersistence persistence, IHostProtocolClient? hostClient,
        AppExceptionBoundary? exceptionReporter = null, Action<InProcessGrpcHost>? localHostAcquired = null,
        Action<InProcessGrpcHost>? beforeLocalHostBinding = null, Action<IServiceCollection>? configureLocalHostServices = null)
    {
        _persistence = persistence;
        _exceptionReporter = exceptionReporter ?? AppExceptionBoundary.Process;
        _ownedUiTaskToken = _ownedUiTasks.Token;
        InitializeComponent();
        _startupFile = DesktopFileAssociations.TryGetOpenPath(Environment.GetCommandLineArgs());
        // Opt-in UI-thread pinning (TR-HOST-AFFINITY-001): VICESHARP_UI_CPU names the
        // logical CPU the Avalonia UI thread runs on, complementing VICESHARP_EMU_CPU
        // for the emulation worker. Unset/invalid -> scheduler-managed as before.
        ViceSharp.Host.Services.ThreadAffinity.TryPinCurrentThreadFromEnvironment("VICESHARP_UI_CPU");
        // Show the running build's semantic version in the title bar so a screen capture
        // always identifies which deployed build produced it (removes "did it deploy?" doubt).
        Title = $"ViceSharp {DesktopProductVersion.Read(typeof(MainWindow).Assembly)}";

        var hostConnection = hostClient is null
            ? CreateHostClient(beforeLocalHostBinding, configureLocalHostServices)
            : new HostConnection(hostClient, null);
        _hostClient = hostConnection.Client;
        _localHost = hostConnection.LocalHost;
        _localVideoFrameSource = hostConnection.VideoFrameSource;
        try
        {
            if (_localHost is not null)
                localHostAcquired?.Invoke(_localHost);
            if (_hostClient is GrpcHostProtocolClient grpcClient)
                grpcClient.SessionIdChanged += OnHostClientSessionIdChanged;
            _attachViewModel = new AttachPanelViewModel(_hostClient);
            _shell = new ShellViewModel(_hostClient, _attachViewModel);
            DataContext = _attachViewModel;

            _attachPanel = CreateAttachPanel();
            // VideoSurface measures itself to fill available height (and grow width by display
            // aspect). No Viewbox: a fixed natural size + Uniform Viewbox locked height to ~272px
            // and left black chrome under NTSC.
            _video = new VideoSurface();
            WireDesktopStartup();

            _renderTimer = new DispatcherTimer(
                TimeSpan.FromSeconds(1.0 / 50.0),
                DispatcherPriority.Render,
                OnRenderTick);
            _renderTimer.Start();

            _statusTimer = new DispatcherTimer(
                TimeSpan.FromMilliseconds(500),
                DispatcherPriority.Background,
                OnStatusTick);
            _statusTimer.Start();
        }
        catch (Exception primary)
        {
            RollBackStartup(primary);
            throw;
        }
    }

    private AttachPanelView CreateAttachPanel()
    {
        // PLAN-ROMM-001 (A2/A3): the launcher drives the shell and downloads to the per-user cache.
        var romMLibrary = new RomMLibraryViewModel(_shell, RomMCacheDirectory());
        return new AttachPanelView(_attachViewModel, romMLibrary)
        {
            PickFileAsync = PickMediaFileAsync,
            PickKeyboardMapFileAsync = PickKeyboardMapFileAsync,
            PopOutMonitorRequested = OpenMonitorWindow
        };
    }

    private void WireDesktopStartup()
    {
        WireVideoInput();
        InjectShellHosts();
        WireContentReflow();
        Opened += OnWindowOpened;
        ObserveDesktopTask(InitializeViewModelAsync);
    }

    private void RollBackStartup(Exception primary)
    {
        _exceptionReporter.ReportTerminal("desktop-entry", primary);
        try
        {
            StopDesktopWork();
        }
        catch (Exception secondary)
        {
            _exceptionReporter.ReportSecondary("desktop-entry", "rollback-failed", secondary);
        }

        App.FinishShutdown(_exceptionReporter, recordFault => CloseOwnedResourcesAsync(_ownedUiTasks.CancelAsync(), recordFault),
            TimeSpan.FromSeconds(5), rollingBackStartup: true);
    }

    /// <summary>Registers video input and the existing focus callback.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0147:Avoid async void method for delegate", Justification = "The shell focus callback is an Action and resumes on the UI dispatcher.")]
    private void WireVideoInput()
    {
        _video.KeyDown += OnVideoKeyDown;
        _video.KeyUp += OnVideoKeyUp;
        // Autoplay (drop, Library attach+play, Lists attach+play, Run 8) focuses the video surface.
        _shell.FocusEmulator = FocusEmulatorSurface;
        AddHandler(KeyDownEvent, OnGlobalKeyDown, RoutingStrategies.Tunnel);
    }

    private void InjectShellHosts()
    {
        // Inject the live views into the declarative shell's named hosts. The
        // sidebar pane and video content stay code-behind-owned for now; the
        // reusable PeripheralCardView / SidebarView land in S2.
        if (this.FindControl<Panel>("PART_StatusHost") is { } statusHost)
            statusHost.DataContext = _statusBarViewModel;

        _menuBar = this.FindControl<Control>("PART_Menu");
        _statusBar = this.FindControl<Control>("PART_StatusBar");
        if (this.FindControl<Views.IecMonitorView>("PART_IecMonitor") is { } iecMonitor)
        {
            iecMonitor.DataContext = _iecMonitorViewModel;
            _iecMonitor = iecMonitor;
        }

        _sidebarHost = this.FindControl<ContentControl>("PART_SidebarHost");
        if (_sidebarHost is not null)
            _sidebarHost.Content = _attachPanel;
        _videoHost = this.FindControl<ContentControl>("PART_VideoHost");
        if (_videoHost is not null)
        {
            _videoHost.HorizontalContentAlignment = HorizontalAlignment.Left;
            _videoHost.VerticalContentAlignment = VerticalAlignment.Stretch;
            _videoHost.Content = _video;
            ConfigureVideoDropSurface(_videoHost);
        }
        _contentPanel = this.FindControl<DockPanel>("PART_ContentPanel");
    }

    private void WireContentReflow()
    {
        // The sidebar stretches to fill the width the aspect-sized display does not use.
        // Re-flow when the sidebar is collapsed/opened or flipped to the other edge.
        // FIX-XASPECT-002: also re-feed the video surface's display aspect whenever the
        // machine profile (PAL <-> NTSC) or the aspect-mode setting changes; both are raised
        // by the picker AND by settings adopt-back after Apply/restart.
        _attachViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AttachPanelViewModel.IsPaneOpen)
                or nameof(AttachPanelViewModel.PanePlacement)
                or nameof(AttachPanelViewModel.DockSide)
                or nameof(AttachPanelViewModel.ActiveTab))
            {
                ApplyContentLayout();
            }

            if (e.PropertyName is nameof(AttachPanelViewModel.SelectedMachineProfile)
                or nameof(AttachPanelViewModel.SelectedAspectMode))
            {
                UpdateVideoAspect();
            }
        };
        UpdateVideoAspect();
        ApplyContentLayout();
    }

    /// <summary>
    /// Reduce a raw informational version to its semantic-version core: drop GitVersion's
    /// "+Branch.Sha..." build metadata (keeping any "-prerelease" tag). Testable in isolation.
    /// </summary>
    public static string FormatSemVer(string rawVersion) => DesktopProductVersion.FromInformationalVersion(rawVersion);

    // FIX-XASPECT-002 (operator 2026-07-14: PAL -> NTSC switch did not change the pixel size):
    // feed the video surface the ACTIVE machine profile's composite pixel aspect (VICE vicii.c
    // vicii_get_pixel_aspect via the Chips VideoRenderer table) and the aspect-mode setting.
    // FIX-XNTSCFILL-001: crop NTSC to written rows (246) so the in-frame black band does not
    // waste vertical space; MeasureOverride then fills available panel height.
    private void UpdateVideoAspect()
    {
        // TR-MVVM-001 / AvaloniaBoundaryTests: do not reference Architectures or Chips
        // from the Avalonia head. PAR / content-height literals mirror VICE + VideoRenderer
        // (PAL 0.93650794 / 272, PAL-N 0.90769231 / 272, NTSC 0.75 / 246).
        // Profile id is the host-canonical selector
        // already on the attach panel.
        var profileId = _attachViewModel.SelectedMachineProfile?.Id ?? string.Empty;
        // Vic20 aliases: vic20, vic20pal, vic20ntsc, xvic-ntsc (not bare C64 "pal"/"ntsc").
        var isVic20 = profileId.Contains("vic20", StringComparison.OrdinalIgnoreCase)
            || profileId.Contains("xvic", StringComparison.OrdinalIgnoreCase);
        // Regional models such as the Japanese C64 and Ultimax are NTSC even
        // though their canonical ids do not contain a video-standard suffix.
        var canonicalProfileId = profileId.ToLowerInvariant();
        var isNtsc = canonicalProfileId is "ntsc" or "newntsc" or "oldntsc"
            or "sx64ntsc" or "pet64ntsc" or "ultimax" or "c64jap";

        // VIC-I is near-square pixels; C64 VIC-II uses classic PAL/NTSC PAR tables.
        var pixelAspect = isVic20 ? 1.0
            : isNtsc ? 0.75
            : string.Equals(canonicalProfileId, "paln", StringComparison.Ordinal) ? 0.90769231
            : 0.93650794;

        _video.PixelAspect = pixelAspect;
        _video.AspectMode = _attachViewModel.SelectedAspectMode;
        // C64 NTSC crops the unused black rows in the fixed 272-high buffer.
        // VIC-20 publishes its own canvas (NTSC 400x234, PAL 448x284); 0 means use that height.
        _video.ContentHeight = isVic20
            ? 0
            : (isNtsc ? VideoSurface.NtscContentHeight : VideoSurface.SourceHeight);
        _video.InvalidateMeasure();
        _video.InvalidateVisual();
    }

    // Lay out the content panel: the emulator display is docked to an edge and aspect-sized
    // (VideoSurface.MeasureOverride), and the sidebar is the stretched fill (last) child that
    // consumes the rest. Flipping DockSide moves the display's dock edge; collapsing hides the
    // sidebar and reorders so the display becomes the fill child and covers the window.
    // Emulator fullscreen (F11 / Alt+Enter): chrome hidden, video fills and is centered.
    private void ApplyContentLayout()
    {
        if (_contentPanel is null || _sidebarHost is null || _videoHost is null)
            return;

        var showSettings = !_isEmulatorFullscreen && _attachViewModel.IsPaneOpen
            && _attachViewModel.ActiveTab == SidebarTab.Settings;
        _videoHost.IsVisible = !showSettings;
        if (_iecMonitor is not null)
            _iecMonitor.IsVisible = !_isEmulatorFullscreen && !showSettings;

        if (_isEmulatorFullscreen)
        {
            _sidebarHost.IsVisible = false;
            _videoHost.ClearValue(DockPanel.DockProperty);
            MoveToEnd(_videoHost); // undocked last child fills the content area
            _videoHost.HorizontalContentAlignment = HorizontalAlignment.Center;
            _videoHost.VerticalContentAlignment = VerticalAlignment.Center;
            _video.HorizontalAlignment = HorizontalAlignment.Center;
            _video.VerticalAlignment = VerticalAlignment.Center;
            return;
        }

        if (showSettings)
        {
            _sidebarHost.IsVisible = true;
            MoveToEnd(_sidebarHost);
            return;
        }

        _videoHost.HorizontalContentAlignment = HorizontalAlignment.Left;
        _videoHost.VerticalContentAlignment = VerticalAlignment.Stretch;
        _video.HorizontalAlignment = HorizontalAlignment.Left;
        _video.VerticalAlignment = VerticalAlignment.Stretch;

        if (_attachViewModel.IsPaneOpen)
        {
            _sidebarHost.IsVisible = true;
            var sidebarLeft = _attachViewModel.DockSide == AttachDockSide.Left;
            DockPanel.SetDock(_videoHost, sidebarLeft ? Dock.Right : Dock.Left);
            MoveToFront(_videoHost); // display docked first; sidebar is last => fills/stretches
        }
        else
        {
            _sidebarHost.IsVisible = false;
            _videoHost.ClearValue(DockPanel.DockProperty);
            MoveToEnd(_videoHost); // display is last => fills the window
        }
    }

    /// <summary>
    /// True for F11 (no Ctrl/Alt/Shift) or Alt+Enter / Alt+Return. Used by the shell hotkeys
    /// that toggle emulator-only fullscreen.
    /// </summary>
    public static bool IsEmulatorFullscreenHotkey(Key key, KeyModifiers modifiers)
    {
        var relevant = modifiers & (KeyModifiers.Alt | KeyModifiers.Control | KeyModifiers.Shift);
        if (key == Key.F11)
            return relevant == KeyModifiers.None;

        return (key is Key.Return or Key.Enter)
            && (relevant & KeyModifiers.Alt) != KeyModifiers.None
            && (relevant & (KeyModifiers.Control | KeyModifiers.Shift)) == KeyModifiers.None;
    }

    /// <summary>
    /// Toggle emulator-only fullscreen: full-screen window, chrome (menu/status/sidebar) hidden,
    /// video surface centered. F11 and Alt+Enter both toggle.
    /// </summary>
    public void ToggleEmulatorFullscreen()
    {
        if (_isEmulatorFullscreen)
            ExitEmulatorFullscreen();
        else
            EnterEmulatorFullscreen();
    }

    private void EnterEmulatorFullscreen()
    {
        if (_isEmulatorFullscreen)
            return;

        _isEmulatorFullscreen = true;
        _windowStateBeforeFullscreen = WindowState == WindowState.FullScreen
            ? WindowState.Normal
            : WindowState;
        _paneOpenBeforeFullscreen = _attachViewModel.IsPaneOpen;

        if (_menuBar is not null)
            _menuBar.IsVisible = false;
        if (_statusBar is not null)
            _statusBar.IsVisible = false;
        if (_iecMonitor is not null)
            _iecMonitor.IsVisible = false;

        ApplyContentLayout();
        WindowState = WindowState.FullScreen;
        FocusEmulatorSurface();
    }

    private void ExitEmulatorFullscreen()
    {
        if (!_isEmulatorFullscreen)
            return;

        _isEmulatorFullscreen = false;

        if (_menuBar is not null)
            _menuBar.IsVisible = true;
        if (_statusBar is not null)
            _statusBar.IsVisible = true;
        // IEC monitor visibility is driven by true-drive presence elsewhere; restore visible
        // so its own bindings can re-collapse if unused.
        if (_iecMonitor is not null)
            _iecMonitor.IsVisible = true;

        WindowState = _windowStateBeforeFullscreen;
        if (_paneOpenBeforeFullscreen != _attachViewModel.IsPaneOpen)
            _attachViewModel.IsPaneOpen = _paneOpenBeforeFullscreen;

        ApplyContentLayout();
        FocusEmulatorSurface();
    }

    private void MoveToEnd(Control child)
    {
        var children = _contentPanel!.Children;
        var index = children.IndexOf(child);
        if (index >= 0 && index < children.Count - 1)
            children.Move(index, children.Count - 1);
    }

    private void MoveToFront(Control child)
    {
        var children = _contentPanel!.Children;
        var index = children.IndexOf(child);
        if (index > 0)
            children.Move(index, 0);
    }

    /// <summary>2026-11-26: TR-APP-EXCEPTION-001/observe-on-owner binds initialization to the desktop window.</summary>
    private async Task InitializeViewModelAsync(CancellationToken cancellationToken)
    {
        await _attachViewModel.RefreshAsync(cancellationToken).ConfigureAwait(true);

        Persistence.PersistedState persisted;
        try
        {
            persisted = _persistence.Load();
        }
        catch
        {
            return; // first run / unreadable config: nothing to restore
        }

        _attachViewModel.SaveSettingsOnExit = persisted.SaveSettingsOnExit;
        _attachViewModel.SaveTransientValuesOnExit = persisted.SaveTransientValuesOnExit;

        try
        {
            if (persisted.Settings is not null)
                await _attachViewModel.ApplyPersistedSettingsAsync(persisted.Settings, cancellationToken).ConfigureAwait(true);
            if (persisted.Transient is not null)
                await _attachViewModel.ApplyPersistedTransientAsync(persisted.Transient, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception fault) when (!IsUiOwnerCancellation(fault, cancellationToken))
        {
            // Restoring persisted state must never break startup.
        }

        await TryOpenStartupFileAsync(cancellationToken).ConfigureAwait(true);
    }

    private void OnWindowOpened(object? sender, EventArgs e) => _video.Focus();

    /// <summary>2026-11-26: forward the desktop owner token through startup-file work.</summary>
    private async Task TryOpenStartupFileAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_startupFile))
            return;

        try
        {
            await _shell.DropAndStartFileAsync(_startupFile, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception fault) when (!IsUiOwnerCancellation(fault, cancellationToken))
        {
            // Explorer Open must not crash startup if the image fails to attach.
        }
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        try
        {
            var state = new Persistence.PersistedState(
                _attachViewModel.SaveSettingsOnExit,
                _attachViewModel.SaveTransientValuesOnExit,
                _attachViewModel.SaveSettingsOnExit ? _attachViewModel.CapturePersistedSettings() : null,
                _attachViewModel.SaveTransientValuesOnExit ? _attachViewModel.CapturePersistedTransient() : null);
            _persistence.Save(state);
        }
        catch
        {
            // Persistence must never block window close.
        }

        base.OnClosing(e);
    }

    /// <summary>2026-11-26: stop desktop work and report finalization failures before lifetime exit under
    /// FR-APP-EXCEPTION-003 log-before-exit and TR-APP-EXCEPTION-003 early-and-terminal.</summary>
    /// <remarks>2026-12-18: FR-APP-EXCEPTION-001/terminal-disposition delivers a reported fault to the desktop lifetime without unwinding through a native close callback.</remarks>
    protected override void OnClosed(EventArgs e)
    {
        StopDesktopWork();

        ExceptionDispatchInfo? shutdownFailure = null;
        try
        {
            var cancellation = _ownedUiTasks.CancelAsync();
            App.FinishShutdown(_exceptionReporter, recordFault => CloseOwnedResourcesAsync(cancellation, recordFault),
                TimeSpan.FromSeconds(5));
        }
        catch (Exception fault)
        {
            shutdownFailure = ExceptionDispatchInfo.Capture(fault);
        }

        try
        {
            base.OnClosed(e);
        }
        catch (Exception fault)
        {
            if (shutdownFailure is null)
            {
                _exceptionReporter.ReportTerminal("desktop-shutdown", fault);
                shutdownFailure = ExceptionDispatchInfo.Capture(fault);
            }
            else
            {
                _exceptionReporter.ReportSecondary("desktop-shutdown", "cleanup-failed", fault);
            }
        }

        if (shutdownFailure is not null &&
            (global::Avalonia.Application.Current is not App desktopApp ||
                !desktopApp.TryRecordDesktopShutdownFault(shutdownFailure.SourceException)))
            shutdownFailure.Throw();
    }

    private void StopDesktopWork()
    {
        _renderTimer?.Stop();
        _statusTimer?.Stop();
        if (_hostClient is GrpcHostProtocolClient grpcClient)
            grpcClient.SessionIdChanged -= OnHostClientSessionIdChanged;
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-002/secondary-faults. Finish cancellation and
    /// release every window-owned resource while retaining each original fault.
    /// </summary>
    /// <remarks>2026-12-19: TR-APP-EXCEPTION-002/secondary-faults records each fault before the next stage can stall.</remarks>
    private async Task CloseOwnedResourcesAsync(Task cancellation, Action<Exception> recordFault)
    {
        try
        {
            await cancellation.ConfigureAwait(false);
        }
        catch (AggregateException cancellationFaults)
        {
            foreach (var fault in cancellationFaults.InnerExceptions)
                recordFault(fault);
        }
        catch (Exception fault)
        {
            recordFault(fault);
        }

        DisposeResource(_ownedUiTasks);
        DisposeResource(_hostClient as IDisposable);
        var subscription = _warpModeSubscription;
        _warpModeSubscription = null;
        DisposeResource(subscription);
        if (_localHost is not null)
            await _localHost.RunShutdownStagesAsync(recordFault).ConfigureAwait(false);

        void DisposeResource(IDisposable? resource)
        {
            try
            {
                resource?.Dispose();
            }
            catch (Exception fault)
            {
                recordFault(fault);
            }
        }
    }

    /// <summary>PLAN-ROMM-001: the per-user cache directory RomM downloads land in.</summary>
    private static string RomMCacheDirectory() => System.IO.Path.Combine(
        DesktopStatePaths.Current.LocalDataDirectory,
        "ViceSharp",
        "romm-cache");

    /// <summary>
    /// 2026-11-26: preserve the disconnected fallback under FR-APP-EXCEPTION-002 recover-safe.
    /// 2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume binds video and the
    /// client before transferring ownership of the published host to the window.
    /// 2026-12-18: TEST-APP-EXCEPTION-002/recover-eligible observes the handoff and uses
    /// the same exception reporter as the window that owns recovery.
    /// TEST-APP-EXCEPTION-002/secondary-failure registers dependencies on that same host.
    /// </summary>
    private HostConnection CreateHostClient(Action<InProcessGrpcHost>? beforeLocalHostBinding,
        Action<IServiceCollection>? configureLocalHostServices)
    {
        var endpoint = Environment.GetEnvironmentVariable("VICESHARP_HOST_URI");
        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            var sessionId = Environment.GetEnvironmentVariable("VICESHARP_SESSION_ID") ?? string.Empty;
            return new HostConnection(new GrpcHostProtocolClient(uri, sessionId), null);
        }

        var rollbackFailed = false;
        try
        {
            return InProcessGrpcHost.StartForDesktopAsync(localHost =>
            {
                beforeLocalHostBinding?.Invoke(localHost);
                var video = localHost.VideoFrameSource;
                return new HostConnection(new GrpcHostProtocolClient(localHost.Endpoint), localHost, video);
            }, () => rollbackFailed = true, configureServices: configureLocalHostServices).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (!rollbackFailed)
        {
            return _exceptionReporter.Recover("host-session", ex,
                () => new HostConnection(new DisconnectedHostProtocolClient($"Could not start local emulator host: {ex.Message}"), null),
                static connection => connection.Client is DisconnectedHostProtocolClient);
        }
    }

    // ---- Shell commands (single side-toggle + flyout open/close) -------------

    private void OnToggleSidebar(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _attachViewModel.ToggleSidebar();
        _video.Focus();
    }

    private void OnToggleDockSide(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _attachViewModel.ToggleDockSide();
        _video.Focus();
    }

    // ---- Menu + transport commands ------------------------------------------

    private void OnMenuExit(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e) => Close();

    private void OnMenuToggleFullscreen(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ToggleEmulatorFullscreen();

    private void OnMenuPause(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.PauseAsync(ct).AsTask(), ct));

    private void OnMenuResume(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.ResumeAsync(ct).AsTask(), ct));

    private void OnStepCycle(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.StepCycleAsync(1, ct).AsTask(), ct));

    private void OnStepFrame(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.StepFrameAsync(1, ct).AsTask(), ct));

    private void OnRewindCycle(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.RewindCycleAsync(1, ct).AsTask(), ct));

    private void OnRewindFrame(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.RewindFrameAsync(1, ct).AsTask(), ct));

    private void OnMenuColdReset(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.ColdResetAsync(ct).AsTask(), ct));

    private void OnMenuWarmReset(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.WarmResetAsync(ct).AsTask(), ct));

    private void OnRunDrive8(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RunCommandAsync(() => _shell.AutostartDrive8Async(ct).AsTask(), ct));

    /// <summary>Focus the emulator display so autoplay leaves keyboard/gamepad on the machine.</summary>
    private void FocusEmulatorSurface()
    {
        void focus() => _video.Focus();

        if (Dispatcher.UIThread.CheckAccess())
            focus();
        else
            Dispatcher.UIThread.Post(focus);
    }

    private void OnMenuToggleWarp(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(_shell.ToggleWarpAsync);

    private void OnMenuSwapJoysticks(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(_shell.SwapJoysticksAsync);

    private async void OnMenuSaveScreenshot(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var file = await ShowSaveFilePickerAsync(topLevel, new FilePickerSaveOptions
        {
            Title = "Save screenshot",
            SuggestedFileName = "vicesharp",
            DefaultExtension = "png",
            FileTypeChoices =
            [
                new FilePickerFileType("PNG image") { Patterns = ["*.png"] },
                new FilePickerFileType("BMP image") { Patterns = ["*.bmp"] }
            ]
        }).ConfigureAwait(true);

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        var format = global::System.IO.Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        if (format is not ("png" or "bmp"))
            format = "png";

        try
        {
            var response = await _shell.CaptureScreenshotAsync(path, format).ConfigureAwait(true);
            if (!response.Status.IsSuccess)
                ApplyStatus(null, response.Status);
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
    }

    private async void OnMenuRecordSound(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Toggle: stop an active recording, otherwise pick a target and start one.
        if (_shell.IsRecordingSound)
        {
            await StopRecordingAsync(_shell.StopSoundRecordingAsync()).ConfigureAwait(true);
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var file = await ShowSaveFilePickerAsync(topLevel, new FilePickerSaveOptions
        {
            Title = "Record sound",
            SuggestedFileName = "vicesharp",
            DefaultExtension = "wav",
            FileTypeChoices = [new FilePickerFileType("WAV audio") { Patterns = ["*.wav"] }]
        }).ConfigureAwait(true);

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            var status = await _shell.StartSoundRecordingAsync(path).ConfigureAwait(true);
            if (!status.IsSuccess)
                ApplyStatus(null, status);
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
    }

    private async void OnMenuRecordVideoMp4(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => await RecordMuxedVideoAsync(captureMicrophone: false).ConfigureAwait(true);

    private async void OnMenuRecordVideoMp4WithMicrophone(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => await RecordMuxedVideoAsync(captureMicrophone: true).ConfigureAwait(true);

    private async global::System.Threading.Tasks.Task RecordMuxedVideoAsync(bool captureMicrophone)
    {
        // Toggle: stop an active recording, otherwise pick an output file and start
        // a muxed MP4 (H.264 + AAC) recording with sound, via ffmpeg. The narration
        // variant asks ffmpeg to add the host microphone as an extra mixed audio input.
        if (_shell.IsRecordingVideo)
        {
            await StopRecordingAsync(_shell.StopVideoRecordingAsync()).ConfigureAwait(true);
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var file = await ShowSaveFilePickerAsync(topLevel, new FilePickerSaveOptions
        {
            Title = captureMicrophone
                ? "Record video (MP4 + sound + microphone)"
                : "Record video (MP4 + sound)",
            SuggestedFileName = "vicesharp",
            DefaultExtension = "mp4",
            FileTypeChoices =
            [
                new FilePickerFileType("MP4 video") { Patterns = ["*.mp4"] },
                new FilePickerFileType("Matroska video") { Patterns = ["*.mkv"] },
                new FilePickerFileType("AVI video") { Patterns = ["*.avi"] }
            ]
        }).ConfigureAwait(true);

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        var format = global::System.IO.Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        if (format is not ("mp4" or "mkv" or "avi"))
            format = "mp4";

        try
        {
            var status = await _shell.StartVideoRecordingAsync(
                path, format, captureMicrophone: captureMicrophone).ConfigureAwait(true);
            if (!status.IsSuccess)
                ApplyStatus(null, status);
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }

        RefreshRecordingIndicator();
    }

    private void OnMenuRecordVideoBmpAll(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RecordBmpSequenceAsync(uniqueFrames: false, ct));

    private void OnMenuRecordVideoBmpUnique(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => RecordBmpSequenceAsync(uniqueFrames: true, ct));

    /// <summary>2026-11-26: use the desktop owner's cancellation for recording commands and picker results.</summary>
    private async Task RecordBmpSequenceAsync(bool uniqueFrames, CancellationToken cancellationToken)
    {
        // Toggle: stop an active recording, otherwise pick an output folder and
        // start a numbered-BMP frame sequence. "unique" deduplicates consecutive
        // identical frames; "all" writes one BMP per emulated frame.
        if (_shell.IsRecordingVideo)
        {
            await StopRecordingAsync(_shell.StopVideoRecordingAsync(cancellationToken), cancellationToken).ConfigureAwait(true);
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var folders = await ShowOpenFolderPickerAsync(topLevel, new FolderPickerOpenOptions
        {
            Title = uniqueFrames
                ? "Choose output folder (unique BMP frames)"
                : "Choose output folder (all BMP frames)",
            AllowMultiple = false
        }).ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();
        var dir = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        if (string.IsNullOrWhiteSpace(dir))
            return;

        var options = new global::System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["frames"] = uniqueFrames ? "unique" : "all",
        };

        try
        {
            var status = await _shell.StartVideoRecordingAsync(dir, "bmpseq", options, cancellationToken).ConfigureAwait(true);
            if (!status.IsSuccess)
                ApplyStatus(null, status);
        }
        catch (Exception ex) when (!IsUiOwnerCancellation(ex, cancellationToken))
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }

        RefreshRecordingIndicator();
    }

    /// <summary>2026-11-26: a canceled recording command does not update a closed window.</summary>
    private async Task StopRecordingAsync(ValueTask<Protocol.RpcStatus> stopOperation, CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await stopOperation.ConfigureAwait(true);
            if (!status.IsSuccess)
                ApplyStatus(null, status);
        }
        catch (Exception ex) when (!IsUiOwnerCancellation(ex, cancellationToken))
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
        finally
        {
            // Whatever the outcome, reflect the live recording state on the toolbar
            // Stop button (covers every stop path: MP4, BMP sequence, and sound).
            if (!cancellationToken.IsCancellationRequested)
                RefreshRecordingIndicator();
        }
    }

    // The toolbar Stop button: one obvious click to end a running video recording,
    // without hunting back through the Snapshot menu's toggle. Stops the active
    // video capture; the shell call is a safe no-op if nothing is recording.
    private async void OnStopRecording(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => await StopRecordingAsync(_shell.StopVideoRecordingAsync()).ConfigureAwait(true);

    // Shows the Stop button while a video recording is active and hides it otherwise.
    // ShellViewModel is not observable, so the menu/stop handlers call this after each
    // start/stop instead of binding.
    private void RefreshRecordingIndicator()
    {
        if (this.FindControl<global::Avalonia.Controls.Button>("PART_StopRecording") is { } stop)
            stop.IsVisible = _shell.IsRecordingVideo;
    }

    private async Task<IStorageFile?> ShowSaveFilePickerAsync(TopLevel topLevel, FilePickerSaveOptions options)
    {
        if (!await PauseBeforeSystemPickerAsync().ConfigureAwait(true))
            return null;

        return await topLevel.StorageProvider.SaveFilePickerAsync(options).ConfigureAwait(true);
    }

    private async Task<IReadOnlyList<IStorageFile>> ShowOpenFilePickerAsync(TopLevel topLevel, FilePickerOpenOptions options)
    {
        if (!await PauseBeforeSystemPickerAsync().ConfigureAwait(true))
            return [];

        return await topLevel.StorageProvider.OpenFilePickerAsync(options).ConfigureAwait(true);
    }

    private async Task<IReadOnlyList<IStorageFolder>> ShowOpenFolderPickerAsync(TopLevel topLevel, FolderPickerOpenOptions options)
    {
        if (!await PauseBeforeSystemPickerAsync().ConfigureAwait(true))
            return [];

        return await topLevel.StorageProvider.OpenFolderPickerAsync(options).ConfigureAwait(true);
    }

    /// <summary>Register the existing drag-over and drop event handlers.</summary>
    /// <remarks>2026-12-12, TR-MVVM-001/ac-3: retain Avalonia's existing void routed-event subscription and async drop-handler behavior.</remarks>
    /// <param name="control">Original video drop surface receiving both handlers.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0147:Avoid async void method for delegate", Justification = "The existing Avalonia routed Drop event requires a void handler. Preserve its UI context, exception behavior, and event ordering without changing the routed-event contract.")]
    private void ConfigureVideoDropSurface(Control control)
    {
        DragDrop.SetAllowDrop(control, true);
        control.AddHandler(DragDrop.DragOverEvent, OnVideoHostDragOver);
        control.AddHandler(DragDrop.DropEvent, OnVideoHostDrop);
    }


    private static string? GetDroppedLocalFilePath(DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is null)
            return null;

        foreach (var item in files)
        {
            if (item is IStorageFile file)
                return file.TryGetLocalPath();
        }

        return null;
    }

    private void OnVideoHostDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = _shell.IsDropStartSupported(GetDroppedLocalFilePath(e))
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnVideoHostDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        var path = GetDroppedLocalFilePath(e);
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            var status = await _shell.DropAndStartFileAsync(path).ConfigureAwait(true);
            if (!status.IsSuccess && !string.IsNullOrWhiteSpace(status.Message))
                _attachViewModel.ReportStatus(status.Message);
        }
        catch (Exception ex)
        {
            _attachViewModel.ReportStatus(ex.Message);
        }
        finally
        {
            _video.Focus();
        }
    }

    private async Task<bool> PauseBeforeSystemPickerAsync()
    {
        try
        {
            var response = await _shell.PauseAsync().ConfigureAwait(true);
            ApplyStatus(response.EmulatorStatus, response.Status);
            return response.Status.IsSuccess;
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
            return false;
        }
    }

    private void OnMenuTrueDrive8(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => _shell.ToggleTrueDrive(Protocol.MediaSlot.Drive8);

    private void OnMenuTrueDrive9(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => _shell.ToggleTrueDrive(Protocol.MediaSlot.Drive9);

    private void OnMenuAttachDrive9(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => _shell.AttachAsync(Protocol.MediaSlot.Drive9, ct));

    private void OnMenuDetachDrive9(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => _shell.DetachAsync(Protocol.MediaSlot.Drive9, ct));

    private void OnMenuShowSettings(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => _shell.ShowSettings();

    private void OnMenuOpenMonitor(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => OpenMonitorWindow();

    private async void OnMenuCopyDebugAttachInfo(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            var response = await _hostClient.GetStatusAsync().ConfigureAwait(true);
            ApplyStatus(response.EmulatorStatus, response.Status);
            var attachJson = _localHost is null
                ? string.Empty
                : await _localHost.ReadDebugAttachInfoAsync().ConfigureAwait(true);
            var text = DebugAttachInfoProvider.BuildClipboardText(attachJson, response.EmulatorStatus);
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
                await clipboard.SetTextAsync(text).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
    }

    private void OnMenuAbout(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        var closeButton = new Button
        {
            Content = "Close",
            MinWidth = 80,
            Margin = new global::Avalonia.Thickness(16),
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true
        };
        DockPanel.SetDock(closeButton, Dock.Bottom);
        var content = new DockPanel();
        content.Children.Add(closeButton);
        // Legal text shared with the Xbox About surface (AboutInfo) so attributions
        // cannot drift between heads.
        var about = new Window
        {
            Title = "About ViceSharp",
            Width = 520,
            Height = 360,
            CanResize = true,
            Content = content
        };
        content.Children.Add(new ScrollViewer
        {
            Content = new TextBlock
            {
                Margin = new global::Avalonia.Thickness(16),
                TextWrapping = global::Avalonia.Media.TextWrapping.Wrap,
                Text =
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.ProjectName + "\n" +
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.LicenseIdentifier + "\n\n" +
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.AttributionText + "\n\n" +
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.LogoAttributionText + "\n\n" +
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.SourceOfferText + "\n" +
                    global::ViceSharp.Xbox.ViewModels.AboutInfo.SourceUrl
            }
        });
        closeButton.Click += (_, _) => about.Close();
        _ = about.ShowDialog(this);
    }

    private void OnMenuSmartAttach(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => _shell.AttachAsync(Protocol.MediaSlot.Drive8, ct));

    private void OnMenuAttachDrive8(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => _shell.AttachAsync(Protocol.MediaSlot.Drive8, ct));

    private void OnMenuDetachDrive8(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        => ObserveDesktopTask(ct => _shell.DetachAsync(Protocol.MediaSlot.Drive8, ct));

    /// <summary>2026-11-26: await a desktop UI callback through its owning window.</summary>
    private async void ObserveDesktopTask(Func<CancellationToken, Task> operation) =>
        await RunOwnedDesktopTaskAsync(operation).ConfigureAwait(true);

    /// <summary>
    /// 2026-11-26: TR-APP-EXCEPTION-001/observe-on-owner. Propagate the window token
    /// to the client.
    /// 2026-11-28: TR-APP-EXCEPTION-001/observe-on-owner preserves received
    /// server cancellation as a fault, including after the window closes.
    /// </summary>
    internal Task RunOwnedDesktopTaskAsync(Func<CancellationToken, Task> operation) =>
        _exceptionReporter.ObserveCallbackAsync("desktop-owned-async", operation, _ownedUiTaskToken);

    /// <summary>
    /// 2026-11-26: distinguish this window's cancellation from escaping non-owner faults.
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel requires the exact owner token.
    /// </summary>
    private static bool IsUiOwnerCancellation(Exception fault, CancellationToken token) =>
        token.IsCancellationRequested && fault is OperationCanceledException canceled && canceled.CancellationToken == token;

    /// <summary>2026-11-26: report failed shell actions and return owner cancellation to the callback boundary.</summary>
    private async Task RunCommandAsync(Func<Task<Protocol.EmulatorCommandResponse>> action, CancellationToken cancellationToken)
    {
        try
        {
            var response = await action().ConfigureAwait(true);
            ApplyStatus(response.EmulatorStatus, response.Status);
            _video.Focus();
        }
        catch (Exception ex) when (!IsUiOwnerCancellation(ex, cancellationToken))
        {
            _exceptionReporter.ReportStopped("desktop-command", ex);
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
    }

    private void OnRenderTick(object? sender, EventArgs e) => ObserveDesktopPoll(RefreshFrameAsync());

    private void OnStatusTick(object? sender, EventArgs e) => ObserveDesktopPoll(UpdateStatusAsync());

    // Polls use the window token and report terminal faults before they escape to the UI dispatcher.
    private static async void ObserveDesktopPoll(Task poll) => await poll.ConfigureAwait(true);

    private async Task RefreshFrameAsync()
    {
        if (_ownedUiTaskToken.IsCancellationRequested)
            return;

        try
        {
            // In-process: zero-allocation, lock-free copy of the emulation thread's
            // published frame straight into the render surface (BUG-THROTTLE-001 /
            // FR-1132) - the UI render tick never touches the emulation lock.
            if (_localVideoFrameSource is not null)
            {
                var sessionId = _hostClient.SessionId;
                if (string.IsNullOrWhiteSpace(sessionId))
                {
                    await ReadDesktopPollAsync(_hostClient.ListMediaAsync).ConfigureAwait(true);
                    _ownedUiTaskToken.ThrowIfCancellationRequested();
                    sessionId = _hostClient.SessionId;
                }

                if (!string.IsNullOrWhiteSpace(sessionId))
                {
                    _video.UpdateFrom(_localVideoFrameSource, sessionId);
                    _localHost?.DiagnosticsState.MarkFrameUpdated();
                }
                return;
            }

            var requestedSessionId = _hostClient.SessionId;
            var frame = await ReadDesktopPollAsync(_hostClient.GetFrameAsync).ConfigureAwait(true);
            _ownedUiTaskToken.ThrowIfCancellationRequested();
            if (frame?.Status.IsSuccess == true
                && (string.IsNullOrWhiteSpace(requestedSessionId)
                    || StringComparer.Ordinal.Equals(requestedSessionId, _hostClient.SessionId)))
            {
                _video.SetFrame(frame.Frame);
            }
        }
        catch (Exception fault) when (IsUiOwnerCancellation(fault, _ownedUiTaskToken))
        {
        }
        catch (Exception fault)
        {
            _exceptionReporter.ReportTerminal("desktop-render-tick", fault);
            throw;
        }
    }

    private async Task UpdateStatusAsync()
    {
        if (_ownedUiTaskToken.IsCancellationRequested)
            return;

        try
        {
            var response = await ReadDesktopPollAsync(_hostClient.GetStatusAsync).ConfigureAwait(true);
            _ownedUiTaskToken.ThrowIfCancellationRequested();
            if (response is null)
                return;

            if (response.Status.IsSuccess && response.EmulatorStatus is { } status
                && !string.IsNullOrWhiteSpace(status.SessionId)
                && !StringComparer.Ordinal.Equals(status.SessionId, _hostClient.SessionId))
            {
                return;
            }

            ApplyStatus(response.EmulatorStatus, response.Status);
            _localHost?.DiagnosticsState.MarkStatusUpdated();
        }
        catch (Exception fault) when (IsUiOwnerCancellation(fault, _ownedUiTaskToken))
        {
        }
        catch (Exception fault)
        {
            _exceptionReporter.ReportTerminal("desktop-status-tick", fault);
            throw;
        }
    }

    /// <summary>Only transport unavailability in the RPC itself is an expected missed poll.</summary>
    private async ValueTask<T?> ReadDesktopPollAsync<T>(Func<CancellationToken, ValueTask<T>> read) where T : class
    {
        try
        {
            return await read(_ownedUiTaskToken).ConfigureAwait(true);
        }
        catch (global::Grpc.Core.RpcException fault) when (fault.StatusCode is global::Grpc.Core.StatusCode.Unavailable
            or global::Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return null;
        }
    }

    private void ApplyStatus(Protocol.EmulatorStatusDto? status, Protocol.RpcStatus rpcStatus)
    {
        _statusBarViewModel.ApplyStatus(status, rpcStatus);
        _iecMonitorViewModel.ApplyStatus(status, rpcStatus);
        if (rpcStatus.IsSuccess && status is not null)
            _attachViewModel.ApplyStatus(status);
    }

    private async void OnHostClientSessionIdChanged(object? sender, string sessionId)
    {
        if (_localHost is { } host && !string.IsNullOrWhiteSpace(sessionId))
            await Dispatcher.UIThread.InvokeAsync(() =>
                UpdateDiagnosticsSessionAsync(sessionId, host.UpdateCurrentSessionAsync, host.SubscribeWarpMode))
                .ConfigureAwait(false);
    }

    /// <summary>TR-APP-EXCEPTION-001/observe-on-owner keeps publication and subscription within the window lifetime.</summary>
    internal Task UpdateDiagnosticsSessionAsync(string sessionId, Func<string, CancellationToken, ValueTask> publish,
        Func<string, Action<WarpModeEvent>, IDisposable?> subscribe) =>
        _exceptionReporter.ObserveCallbackAsync("desktop-session-changed", async token =>
        {
            if (!StringComparer.Ordinal.Equals(_hostClient.SessionId, sessionId))
                return;

            await publish(sessionId, token).ConfigureAwait(true);
            token.ThrowIfCancellationRequested();
            if (!StringComparer.Ordinal.Equals(_hostClient.SessionId, sessionId))
                return;

            var previous = _warpModeSubscription;
            _warpModeSubscription = null;
            previous?.Dispose();
            _statusBarViewModel.ResetWarpModeEvent();
            var subscription = subscribe(sessionId, OnWarpModePublished);
            if (token.IsCancellationRequested)
                subscription?.Dispose();
            else
                _warpModeSubscription = subscription;
        }, _ownedUiTaskToken);

    private void OnWarpModePublished(WarpModeEvent warpMode)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_ownedUiTaskToken.IsCancellationRequested)
                return;

            _statusBarViewModel.ApplyWarpMode(warpMode);
            _attachViewModel.ApplyWarpMode(warpMode);
        });
    }

    private async void OnVideoKeyDown(object? sender, KeyEventArgs e)
    {
        // Fullscreen before host key inject so Alt+Enter / F11 never reach the C64.
        if (IsEmulatorFullscreenHotkey(e.Key, e.KeyModifiers))
        {
            e.Handled = true;
            ToggleEmulatorFullscreen();
            return;
        }

        // Warp toggle: Alt+W (or Ctrl+W as fallback), like classic VICE
        if ((e.Key == Key.W) && (e.KeyModifiers.HasFlag(KeyModifiers.Alt) || e.KeyModifiers.HasFlag(KeyModifiers.Control)))
        {
            _attachViewModel.IsWarpMode = !_attachViewModel.IsWarpMode;
            await _attachViewModel.ApplySettingsAsync(false).ConfigureAwait(true);
            e.Handled = true;
            return;
        }

        await SendKeyStateAsync(e, true).ConfigureAwait(true);
    }

    private async void OnGlobalKeyDown(object? sender, KeyEventArgs e)
    {
        if (IsEmulatorFullscreenHotkey(e.Key, e.KeyModifiers))
        {
            e.Handled = true;
            ToggleEmulatorFullscreen();
            return;
        }

        if (!IsVideoRecordingHotkey(e))
            return;

        e.Handled = true;
        if (_videoRecordingHotkeyActive)
            return;

        _videoRecordingHotkeyActive = true;
        try
        {
            await RecordMuxedVideoAsync(captureMicrophone: false).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            ApplyStatus(null, Protocol.RpcStatus.Unavailable(ex.Message));
        }
        finally
        {
            _videoRecordingHotkeyActive = false;
        }
    }

    private static bool IsVideoRecordingHotkey(KeyEventArgs e)
    {
        const KeyModifiers required = KeyModifiers.Control | KeyModifiers.Shift;
        return e.Key == Key.R
            && (e.KeyModifiers & required) == required
            && (e.KeyModifiers & KeyModifiers.Alt) == KeyModifiers.None;
    }

    private async void OnVideoKeyUp(object? sender, KeyEventArgs e)
    {
        // Do not inject F11 / Alt+Enter release into the emulated keyboard.
        if (IsEmulatorFullscreenHotkey(e.Key, e.KeyModifiers)
            || e.Key is Key.F11
            || ((e.Key is Key.Return or Key.Enter) && e.KeyModifiers.HasFlag(KeyModifiers.Alt)))
        {
            e.Handled = true;
            return;
        }

        await SendKeyStateAsync(e, false).ConfigureAwait(true);
    }

    private async Task SendKeyStateAsync(KeyEventArgs e, bool isPressed)
    {
        var key = ToHostKeyName(e);
        if (key is null)
            return;

        e.Handled = true;

        try
        {
            await _hostClient.SetKeyStateAsync(
                key,
                isPressed,
                physicalKey: e.Key.ToString(),
                text: ToHostText(e, key),
                modifiers: (int)e.KeyModifiers).ConfigureAwait(true);
        }
        catch
        {
            // Host connectivity failures are reflected by the attach/status panel.
        }
    }

    private static string ToHostText(KeyEventArgs e, string key)
    {
        if (key.Length == 1)
            return key;

        return e.Key switch
        {
            Key.Space => " ",
            Key.Return or Key.Enter => "\r",
            Key.Tab => "\t",
            _ => string.Empty
        };
    }

    private static string? ToHostKeyName(KeyEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Alt) != KeyModifiers.None && e.Key == Key.F4)
            return null;

        var shift = (e.KeyModifiers & KeyModifiers.Shift) != KeyModifiers.None;
        return e.Key switch
        {
            Key.None => null,
            Key.Return or Key.Enter => "Enter",
            Key.Back => "Backspace",
            Key.LeftShift => "LeftShift",
            Key.RightShift => "RightShift",
            Key.LeftCtrl => "LeftCtrl",
            Key.RightCtrl => "RightCtrl",
            Key.LeftAlt => "LeftAlt",
            Key.RightAlt => "RightAlt",
            Key.OemPlus => shift ? "+" : "=",
            Key.OemSemicolon or Key.Oem1 => shift ? ":" : ";",
            Key.OemQuestion or Key.Oem2 => shift ? "?" : "/",
            Key.OemQuotes or Key.Oem7 => "\"",
            Key.Multiply => "*",
            Key.Add => "+",
            Key.Subtract => "-",
            Key.Divide => "/",
            Key.Decimal => ".",
            _ => e.Key.ToString()
        };
    }

    private async Task<string?> PickMediaFileAsync(AttachSlotViewModel slot)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return null;

        var fileTypes = new[]
        {
            new FilePickerFileType(slot.MediaKind)
            {
                Patterns = slot.FilePatterns
            }
        };

        var files = await ShowOpenFilePickerAsync(topLevel, new FilePickerOpenOptions
        {
            AllowMultiple = false,
            FileTypeFilter = fileTypes,
            Title = $"Attach {slot.Title}"
        }).ConfigureAwait(true);

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    private async Task<string?> PickKeyboardMapFileAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return null;

        var files = await ShowOpenFilePickerAsync(topLevel, new FilePickerOpenOptions
        {
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("VICE keymap")
                {
                    Patterns = ["*.vkm"]
                }
            ],
            Title = "Select VICE keyboard map"
        }).ConfigureAwait(true);

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    private void OpenMonitorWindow()
    {
        var monitorWindow = new Window
        {
            Title = "ViceSharp Monitor",
            Width = 680,
            Height = 520,
            Content = _attachPanel.CreateMonitorPanel(includePopOut: false)
        };
        monitorWindow.Show(this);
    }

    private sealed record HostConnection(
        IHostProtocolClient Client,
        InProcessGrpcHost? LocalHost,
        ILocalVideoFrameSource? VideoFrameSource = null);
}
