using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Threading;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

public sealed class AttachPanelViewModel : ObservableObject
{
    public const double LimiterMinimumPercent = 1;
    public const double LimiterMaximumPercent = 1000;

    private readonly IHostProtocolClient _hostClient;
    private readonly AppExceptionBoundary _exceptionReporter;
    private AttachDockSide _dockSide = AttachDockSide.Left;
    private bool _isPaneOpen = true;
    private double _sidebarWidth = 260;
    private bool _muted;
    private double _masterVolumePercent = 100;
    private bool _applyingTrueDrive;
    private SidebarTab _activeTab = SidebarTab.Peripherals;
    private string _statusText = "Disconnected";
    private KeyboardMapDto? _selectedKeyboardMap;
    private string _keyboardMapStatus = "No keyboard map selected.";
    private double _limiterRatePercent = 100;
    private bool _limiterEnabled = true;
    private MachineProfileOption _selectedMachineProfile;
    private string _selectedRenderer = "Host direct";
    private string _selectedDisplayScale = "2x";
    private string _selectedCropMode = "Visible area";
    private string _selectedAspectMode = "VICE pixel aspect";
    private string _selectedPalette = "VICE default";
    private string _activePaletteId = "vice";
    private string _paletteRgb = "";
    private readonly Dictionary<string, string> _discoveredPalettes = new(StringComparer.OrdinalIgnoreCase);
    private string _selectedAudioMode = "Enabled";
    private string _selectedInputMode = "Keyboard + joystick";
    private string _selectedPrimaryJoystickPort = "Joystick 2";
    private bool _swapJoystickPorts;
    private string _selectedResourceMode = "Auto detect";
    private string _selectedPacingStrategy = "VICE";
    private readonly Vic20MemoryUiState _vic20Memory = new("none");
    private string _fileSystemIecRootPath = "";
    private int _fileSystemIecUnit = 9;
    private readonly ExpansionCartManageState _expansionCart = new();
    private bool _saveSettingsOnExit;
    private bool _saveTransientValuesOnExit;
    private string _settingsStatusText = "Settings will load from the connected host.";
    private bool _hasPendingSettingsChanges;
    private bool _requiresRestart;
    private bool _refreshingSettingsFromHost;
    private SettingsSnapshot _appliedSettings;
    private string _monitorOutput = "Monitor ready.";
    private string _monitorCommand = "r";

    /// <summary>Creates the attach panel with the process exception reporter.</summary>
    public AttachPanelViewModel(IHostProtocolClient hostClient) : this(hostClient, AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-11-27: binds the UI owner for TEST-APP-EXCEPTION-001/registration-and-task-owner.</summary>
    internal AttachPanelViewModel(IHostProtocolClient hostClient, AppExceptionBoundary exceptionReporter)
    {
        ArgumentNullException.ThrowIfNull(hostClient);
        _hostClient = hostClient;
        _exceptionReporter = exceptionReporter;
        TickHistory = new TickHistoryViewModel(hostClient, exceptionReporter);

        Slots =
        [
            // *.t64: archive of PRGs; media host converts to single-file D64 on Drive 8.
            new AttachSlotViewModel(MediaSlot.Drive8, "Drive 8", "Disk", ["*.d64", "*.g64", "*.t64"], trueDrive: true),
            new AttachSlotViewModel(MediaSlot.Drive9, "Drive 9", "Disk", ["*.d64", "*.g64"]),
            new AttachSlotViewModel(MediaSlot.Tape, "Tape", "Tape", ["*.tap"]),
            new AttachSlotViewModel(MediaSlot.Cartridge, "Cartridge", "Cart", ["*.crt", "*.bin", "*.rom"])
        ];

        MachineProfiles =
        [
            new MachineProfileOption("c64", "C64 PAL", "Placeholder until host profile enumeration is available.", true),
            new MachineProfileOption("ntsc", "C64 NTSC", "Placeholder until host profile enumeration is available.", true),
            new MachineProfileOption("c64c", "C64C PAL", "Placeholder until host profile enumeration is available.", true),
            new MachineProfileOption("vic20", "VIC-20 PAL", "Placeholder until host profile enumeration is available.", true),
            new MachineProfileOption("vic20ntsc", "VIC-20 NTSC", "Placeholder until host profile enumeration is available.", true)
        ];
        _selectedMachineProfile = MachineProfiles[0];
        _appliedSettings = CaptureSettings();

        // FR-DRVTRUE-001: when a drive's True Drive toggle flips (from the card
        // checkbox or the menu), drive the host to (re)build the session as a
        // true-drive rig. Only one true-drive rig is supported at a time, so
        // enabling one drive disables the other.
        foreach (var slot in Slots)
        {
            if (slot.SupportsTrueDrive)
                slot.PropertyChanged += OnSlotPropertyChanged;
        }
    }

    /// <summary>
    /// Host-supplied file picker used by <see cref="AttachFromPickerAsync"/> so a
    /// reusable peripheral card can request an attach without owning the dialog.
    /// Set by the shell (the Avalonia window provides the StorageProvider).
    /// </summary>
    public Func<AttachSlotViewModel, Task<string?>>? FilePicker { get; set; }

    public ObservableCollection<AttachSlotViewModel> Slots { get; }

    public ObservableCollection<KeyboardMapDto> KeyboardMaps { get; } = new();

    public ObservableCollection<MachineProfileOption> MachineProfiles { get; }

    public ObservableCollection<SettingsResourceValidationDto> SettingsValidationResults { get; } = new();

    public IReadOnlyList<string> RendererModes { get; } = ["Host direct", "Software"];

    public IReadOnlyList<string> DisplayScales { get; } = ["1x", "2x", "3x", "Fit window"];

    public IReadOnlyList<string> CropModes { get; } = ["Full frame", "Visible area", "Borderless"];

    public IReadOnlyList<string> AspectModes { get; } = ["Square pixels", "VICE pixel aspect", "Force 4:3"];

    public IReadOnlyList<string> PaletteModes { get; } = ["VICE default", "Pepto", "Monochrome green", "Amber"];

    public IReadOnlyList<string> AudioModes { get; } = ["Enabled", "Muted", "Unavailable"];

    public IReadOnlyList<string> InputModes { get; } = ["Keyboard + joystick", "Keyboard only", "Disabled"];

    public IReadOnlyList<string> PrimaryJoystickPorts { get; } = ["Joystick 2", "Joystick 1"];

    public IReadOnlyList<string> ResourceModes { get; } = ["Auto detect", "Use configured paths", "Missing resources"];

    public IReadOnlyList<string> PacingStrategies { get; } = ["Semaphore", "VICE"];

    public AttachDockSide DockSide
    {
        get => _dockSide;
        private set
        {
            if (SetProperty(ref _dockSide, value))
            {
                OnPropertyChanged(nameof(PanePlacement));
                OnPropertyChanged(nameof(SplitterDock));
            }
        }
    }

    /// <summary>
    /// Which edge of the sidebar the resize splitter sits on - the INNER edge facing the
    /// video: Right when the panel is anchored Left, Left when anchored Right.
    /// </summary>
    public global::Avalonia.Controls.Dock SplitterDock =>
        _dockSide == AttachDockSide.Left
            ? global::Avalonia.Controls.Dock.Right
            : global::Avalonia.Controls.Dock.Left;

    /// <summary>Smallest / largest sidebar pane width the splitter allows (bound to OpenPaneLength).</summary>
    public const double SidebarMinWidth = 200;
    public const double SidebarMaxWidth = 560;

    /// <summary>
    /// Resizable sidebar pane width, bound to <c>SplitView.OpenPaneLength</c>. Dragging the
    /// inner-edge splitter adjusts it within [<see cref="SidebarMinWidth"/>, <see cref="SidebarMaxWidth"/>].
    /// </summary>
    public double SidebarWidth
    {
        get => _sidebarWidth;
        private set => SetProperty(ref _sidebarWidth, System.Math.Clamp(value, SidebarMinWidth, SidebarMaxWidth));
    }

    /// <summary>
    /// Apply a horizontal drag delta from the inner-edge splitter. When anchored Left the
    /// splitter is on the pane's right edge, so a rightward (positive) drag widens; anchored
    /// Right it is on the left edge, so a rightward drag narrows.
    /// </summary>
    public void ResizeSidebar(double deltaX) =>
        SidebarWidth += _dockSide == AttachDockSide.Left ? deltaX : -deltaX;

    /// <summary>
    /// Mutes the emulator's audio output (the status-bar mute toggle). Drives the process-wide
    /// <see cref="global::ViceSharp.Abstractions.MasterAudioControl"/> the audio backend reads.
    /// </summary>
    public bool Muted
    {
        get => _muted;
        set
        {
            if (SetProperty(ref _muted, value))
                global::ViceSharp.Abstractions.MasterAudioControl.Muted = value;
        }
    }

    /// <summary>
    /// Master output volume as a percentage 0-100 (the status-bar volume slider). Drives
    /// <see cref="global::ViceSharp.Abstractions.MasterAudioControl"/>.Volume (percent / 100).
    /// </summary>
    public double MasterVolumePercent
    {
        get => _masterVolumePercent;
        set
        {
            var clamped = System.Math.Clamp(value, 0, 100);
            if (SetProperty(ref _masterVolumePercent, clamped))
                global::ViceSharp.Abstractions.MasterAudioControl.Volume = (float)(clamped / 100.0);
        }
    }

    /// <summary>
    /// Avalonia <c>SplitView.PanePlacement</c> value derived from
    /// <see cref="DockSide"/>: Left maps to the left edge, Right to the right.
    /// Lets the AXAML shell bind the flyout side without a converter.
    /// </summary>
    public global::Avalonia.Controls.SplitViewPanePlacement PanePlacement =>
        _dockSide == AttachDockSide.Left
            ? global::Avalonia.Controls.SplitViewPanePlacement.Left
            : global::Avalonia.Controls.SplitViewPanePlacement.Right;

    /// <summary>
    /// Whether the sidebar flyout pane is open. Bound to
    /// <c>SplitView.IsPaneOpen</c>; the single toggle button flips it.
    /// </summary>
    public bool IsPaneOpen
    {
        get => _isPaneOpen;
        set => SetProperty(ref _isPaneOpen, value);
    }

    public SidebarTab ActiveTab
    {
        get => _activeTab;
        set
        {
            if (SetProperty(ref _activeTab, value) && value == SidebarTab.History)
            {
                // BUG-TICKHIST-PERF-001: selecting History arms the opt-in recorder (the
                // refresh hits GetTickHistory, which enables capture host-side). Leaving the
                // tab unopened keeps the recorder off so emulation runs at full speed.
                _ = TickHistory.RunOwnedHistoryAsync("tick-history-refresh", () => TickHistory.RefreshAsync());
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public void ReportStatus(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
            StatusText = message;
    }

    /// <summary>
    /// 2026-11-27: TR-APP-EXCEPTION-001/observe-on-owner. Observe detached
    /// media actions at their originating card while retaining the mounted state.
    /// </summary>
    internal Task RunOwnedMediaAsync(string boundary, AttachSlotViewModel slot, Func<Task> operation) =>
        _exceptionReporter.ObserveStoppedAsync(boundary, operation, fault =>
        {
            var message = $"Media operation failed: {fault.Message}";
            slot.MarkError(message);
            ReportStatus(message);
        });

    /// <summary>2026-11-28: TR-APP-EXCEPTION-001/observe-on-owner keeps detached Settings RPC failures on the Settings surface.</summary>
    internal Task RunOwnedSettingsAsync(string boundary, Func<Task> operation) =>
        _exceptionReporter.ObserveStoppedAsync(boundary, operation, fault =>
        {
            var message = $"Host operation failed: {fault.Message}";
            SettingsStatusText = message;
            ReportStatus(message);
        });

    public KeyboardMapDto? SelectedKeyboardMap
    {
        get => _selectedKeyboardMap;
        set
        {
            if (SetProperty(ref _selectedKeyboardMap, value) && value is not null)
                _ = _exceptionReporter.ObserveStoppedAsync("keyboard-map", () => SelectKeyboardMapAsync(value.Id),
                    fault => KeyboardMapStatus = $"Host operation failed: {fault.Message}");
        }
    }

    public string KeyboardMapStatus
    {
        get => _keyboardMapStatus;
        private set => SetProperty(ref _keyboardMapStatus, value);
    }

    public double LimiterRatePercent
    {
        get => _limiterRatePercent;
        set
        {
            if (SetSettingsProperty(ref _limiterRatePercent, Math.Clamp(value, LimiterMinimumPercent, LimiterMaximumPercent)))
            {
                OnPropertyChanged(nameof(SpeedCycleLabel));
                ScheduleLiveLimiterApply();
            }
        }
    }

    private CancellationTokenSource? _liveLimiterApplyCts;

    // The Limiter slider applies LIVE (TR-AUDIO-SPEED-001): a debounced
    // trailing call through the rate-only limiter RPC, so dragging to 50%
    // actually reaches 50% without the Apply button - same live semantics as
    // the Warp and speed buttons. Host echoes come back through
    // ApplyWarpMode/ApplySettingsFromHost, which write the field directly
    // (never this setter), so echoes cannot re-trigger the apply.
    private void ScheduleLiveLimiterApply()
    {
        _liveLimiterApplyCts?.Cancel();
        var cts = new CancellationTokenSource();
        _liveLimiterApplyCts = cts;
        var token = cts.Token;
        _ = _exceptionReporter.ObserveStoppedAsync("live-limiter", () => ApplyLimiterLiveAsync(token),
            fault =>
            {
                if (!token.IsCancellationRequested)
                    StatusText = $"Host operation failed: {fault.Message}";
            }, token);
    }

    /// <summary>
    /// 2026-11-27: leave only owner-superseded live limiter work quiet.
    /// 2026-11-28: TR-APP-EXCEPTION-001/observe-on-owner leaves received server
    /// cancellation visible to the detached operation reporter after supersession.
    /// </summary>
    private async Task ApplyLimiterLiveAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(300, cancellationToken).ConfigureAwait(true);
        var applied = LimiterRatePercent;
        var response = await _hostClient.SetLimiterRateAsync(applied, cancellationToken).ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            StatusText = response.Status.Message;
            return;
        }

        // The limiter portion is now applied; refresh the applied snapshot so a
        // slider-only change does not linger as a pending settings delta.
        _appliedSettings = _appliedSettings with { LimiterRatePercent = applied, LimiterEnabled = true };
        HasPendingSettingsChanges = !CaptureSettings().Equals(_appliedSettings);
    }

    public bool LimiterEnabled
    {
        get => _limiterEnabled;
        set
        {
            if (SetSettingsProperty(ref _limiterEnabled, value))
                OnPropertyChanged(nameof(SpeedCycleLabel));
        }
    }

    /// <summary>
    /// Label of the Limiter speed button - always the speed a click will
    /// APPLY: "200%" only while the limiter is enabled at exactly 100
    /// percent, otherwise "100%" (warp, fast-forward, or any other rate).
    /// Dragging the slider past 200 therefore reads "100%", matching the
    /// host-side rule that suspends live SID output above 200 percent.
    /// </summary>
    public string SpeedCycleLabel =>
        LimiterEnabled && LimiterRatePercent == 100 ? "200%" : "100%";

    /// <summary>
    /// Apply the speed the button shows: "100%" leaves warp, sets the
    /// limiter to 100 (which re-enables live sound host-side); "200%" moves
    /// to 200 leaving the SID enabled (200 is the live-audio boundary).
    /// Applies live through the host protocol like the Alt+W warp toggle.
    /// </summary>
    /// <remarks>2026-12-12, FR-CFG-008/ac-01: Make the original ordinal label comparison explicit. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="cancellationToken">Original cancellation token forwarded to the existing requests.</param>
    /// <returns>A task completing after the original host operations and UI updates.</returns>
    public async Task CycleSpeedAsync(CancellationToken cancellationToken = default)
    {
        if (string.Equals(SpeedCycleLabel, "100%", StringComparison.Ordinal))
        {
            IsWarpMode = false;
            LimiterRatePercent = 100;
        }
        else
        {
            LimiterRatePercent = 200;
        }

        await ApplySettingsAsync(restartRequired: false, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// When true, the speed limiter is disabled and the emulator runs
    /// as fast as the host allows (equivalent to VICE warp mode).
    /// This is the recommended mode for profiling with dotTrace.
    /// </summary>
    public bool IsWarpMode
    {
        get => !LimiterEnabled;
        set
        {
            if (IsWarpMode != value)
            {
                LimiterEnabled = !value;           // will raise PropertyChanged for LimiterEnabled + HasPending...
                OnPropertyChanged();               // raise for "IsWarpMode" itself
            }
        }
    }

    public MachineProfileOption SelectedMachineProfile
    {
        get => _selectedMachineProfile;
        set
        {
            if (value is null)
                return;

            if (SetSettingsProperty(ref _selectedMachineProfile, value))
                OnPropertyChanged(nameof(IsVic20Selected));
        }
    }

    public string SelectedRenderer
    {
        get => _selectedRenderer;
        set => SetSettingsProperty(ref _selectedRenderer, value);
    }

    public string SelectedDisplayScale
    {
        get => _selectedDisplayScale;
        set => SetSettingsProperty(ref _selectedDisplayScale, value);
    }

    public string SelectedCropMode
    {
        get => _selectedCropMode;
        set => SetSettingsProperty(ref _selectedCropMode, value);
    }

    public string SelectedAspectMode
    {
        get => _selectedAspectMode;
        set => SetSettingsProperty(ref _selectedAspectMode, value);
    }

    public string SelectedPalette
    {
        get => _selectedPalette;
        set => SetSettingsProperty(ref _selectedPalette, value);
    }

    /// <summary>
    /// FR-CFG-003: find VICE palette files (<c>*.vpl</c>) in
    /// <paramref name="directory"/> so a later apply can send the file name
    /// without its extension instead of the generic "vice" fallback.
    /// </summary>
    /// <param name="directory">Directory to scan. Missing directories yield no files.</param>
    /// <returns>Full paths of the palette files that were found.</returns>
    public IReadOnlyList<string> DiscoverPalettes(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return [];

        var found = new List<string>();
        foreach (var path in Directory.EnumerateFiles(directory, "*.vpl"))
        {
            var id = Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            _discoveredPalettes[Path.GetFullPath(path)] = id;
            found.Add(path);
        }

        return found;
    }

    public string SelectedAudioMode
    {
        get => _selectedAudioMode;
        set => SetSettingsProperty(ref _selectedAudioMode, value);
    }

    public string SelectedInputMode
    {
        get => _selectedInputMode;
        set => SetSettingsProperty(ref _selectedInputMode, value);
    }

    public string SelectedPrimaryJoystickPort
    {
        get => _selectedPrimaryJoystickPort;
        set => SetSettingsProperty(ref _selectedPrimaryJoystickPort, value);
    }

    public bool SwapJoystickPorts
    {
        get => _swapJoystickPorts;
        set => SetSettingsProperty(ref _swapJoystickPorts, value);
    }

    public string SelectedResourceMode
    {
        get => _selectedResourceMode;
        set => SetSettingsProperty(ref _selectedResourceMode, value);
    }

    /// <summary>Emulation pacing strategy ("Semaphore" | "VICE"). Applies live.</summary>
    public string SelectedPacingStrategy
    {
        get => _selectedPacingStrategy;
        set => SetSettingsProperty(ref _selectedPacingStrategy, value);
    }

    /// <summary>True when the selected machine profile is VIC-20 (xvic).</summary>
    public bool IsVic20Selected =>
        SelectedMachineProfile.Id is "vic20" or "vic20ntsc"
        || SelectedMachineProfile.Id.StartsWith("vic20", StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<string> Vic20MemoryPresets => SettingsOptionCatalog.Vic20MemoryPresets;

    public string SelectedVic20MemoryPreset
    {
        get => _vic20Memory.PresetLabel;
        set
        {
            // ComboBox TwoWay may write null/empty mid-update; ignore to avoid All<->none oscillation.
            if (_vic20MemoryNotifyBusy || string.IsNullOrWhiteSpace(value))
                return;
            if (string.Equals(value, _vic20Memory.PresetLabel, StringComparison.Ordinal))
                return;
            if (!_vic20Memory.SetFromPresetLabel(value))
                return;
            NotifyVic20MemoryChanged();
        }
    }

    public bool Vic20Blk0
    {
        get => _vic20Memory.Blk0;
        set
        {
            if (_vic20MemoryNotifyBusy)
                return;
            if (_vic20Memory.TrySetBit(Vic20MemoryUiState.Blk0Bit, value))
                NotifyVic20MemoryChanged();
        }
    }

    public bool Vic20Blk1
    {
        get => _vic20Memory.Blk1;
        set
        {
            if (_vic20MemoryNotifyBusy)
                return;
            if (_vic20Memory.TrySetBit(Vic20MemoryUiState.Blk1Bit, value))
                NotifyVic20MemoryChanged();
        }
    }

    public bool Vic20Blk2
    {
        get => _vic20Memory.Blk2;
        set
        {
            if (_vic20MemoryNotifyBusy)
                return;
            if (_vic20Memory.TrySetBit(Vic20MemoryUiState.Blk2Bit, value))
                NotifyVic20MemoryChanged();
        }
    }

    public bool Vic20Blk3
    {
        get => _vic20Memory.Blk3;
        set
        {
            if (_vic20MemoryNotifyBusy)
                return;
            if (_vic20Memory.TrySetBit(Vic20MemoryUiState.Blk3Bit, value))
                NotifyVic20MemoryChanged();
        }
    }

    public bool Vic20Blk5
    {
        get => _vic20Memory.Blk5;
        set
        {
            if (_vic20MemoryNotifyBusy)
                return;
            if (_vic20Memory.TrySetBit(Vic20MemoryUiState.Blk5Bit, value))
                NotifyVic20MemoryChanged();
        }
    }

    public string Vic20MemorySpec => _vic20Memory.MemorySpec;

    public string FileSystemIecRootPath
    {
        get => _fileSystemIecRootPath;
        set => SetSettingsProperty(ref _fileSystemIecRootPath, value ?? "");
    }

    public int FileSystemIecUnit
    {
        get => _fileSystemIecUnit;
        set => SetSettingsProperty(ref _fileSystemIecUnit, value);
    }

    public IReadOnlyList<string> ExpansionCartKinds => ExpansionCartManageState.CartKinds;

    public string SelectedExpansionCartKind
    {
        get => _expansionCart.CartKind;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? "none" : value;
            if (string.Equals(_expansionCart.CartKind, next, StringComparison.Ordinal))
                return;

            _expansionCart.CartKind = next;
            var presets = _expansionCart.AvailablePresets;
            if (presets.Count > 0
                && !presets.Contains(_expansionCart.ConfigPreset, StringComparer.Ordinal))
            {
                _expansionCart.ConfigPreset = presets[0];
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(ExpansionCartPresets));
            OnPropertyChanged(nameof(SelectedExpansionCartPreset));
            MarkSettingsDirty();
        }
    }

    public bool ExpansionCartWriteBack
    {
        get => _expansionCart.WriteBack;
        set
        {
            if (_expansionCart.WriteBack == value)
                return;
            _expansionCart.WriteBack = value;
            OnPropertyChanged();
            MarkSettingsDirty();
        }
    }

    public IReadOnlyList<string> ExpansionCartPresets => _expansionCart.AvailablePresets;

    public string SelectedExpansionCartPreset
    {
        get => _expansionCart.ConfigPreset;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                return;
            if (string.Equals(_expansionCart.ConfigPreset, value, StringComparison.Ordinal))
                return;
            if (!_expansionCart.AvailablePresets.Contains(value, StringComparer.Ordinal))
                return;

            _expansionCart.ConfigPreset = value;
            OnPropertyChanged();
            MarkSettingsDirty();
        }
    }

    private bool _vic20MemoryNotifyBusy;

    private void NotifyVic20MemoryChanged()
    {
        if (_vic20MemoryNotifyBusy)
            return;

        _vic20MemoryNotifyBusy = true;
        try
        {
            OnPropertyChanged(nameof(SelectedVic20MemoryPreset));
            OnPropertyChanged(nameof(Vic20Blk0));
            OnPropertyChanged(nameof(Vic20Blk1));
            OnPropertyChanged(nameof(Vic20Blk2));
            OnPropertyChanged(nameof(Vic20Blk3));
            OnPropertyChanged(nameof(Vic20Blk5));
            OnPropertyChanged(nameof(Vic20MemorySpec));
        }
        finally
        {
            _vic20MemoryNotifyBusy = false;
        }

        MarkSettingsDirty(restart: true);
    }

    private void MarkSettingsDirty(bool restart = false)
    {
        if (_refreshingSettingsFromHost)
            return;
        _hasPendingSettingsChanges = true;
        if (restart)
            _requiresRestart = true;
        OnPropertyChanged(nameof(HasPendingSettingsChanges));
        OnPropertyChanged(nameof(RequiresRestart));
    }

    public string SettingsStatusText
    {
        get => _settingsStatusText;
        private set => SetProperty(ref _settingsStatusText, value);
    }

    public bool HasPendingSettingsChanges
    {
        get => _hasPendingSettingsChanges;
        private set => SetProperty(ref _hasPendingSettingsChanges, value);
    }

    public bool RequiresRestart
    {
        get => _requiresRestart;
        private set => SetProperty(ref _requiresRestart, value);
    }

    public bool HasSettingsValidationResults => SettingsValidationResults.Count > 0;

    public string MonitorOutput
    {
        get => _monitorOutput;
        private set => SetProperty(ref _monitorOutput, value);
    }

    public string MonitorCommand
    {
        get => _monitorCommand;
        set => SetProperty(ref _monitorCommand, value);
    }

    public void DockLeft() => DockSide = AttachDockSide.Left;

    public void DockRight() => DockSide = AttachDockSide.Right;

    /// <summary>Flip the sidebar flyout between the left and right edges.
    /// Backs the single side-toggle icon button (FR-UIFLYOUT-001).</summary>
    public void ToggleDockSide() =>
        DockSide = _dockSide == AttachDockSide.Left ? AttachDockSide.Right : AttachDockSide.Left;

    /// <summary>Open or close the sidebar flyout pane (FR-UIFLYOUT-001).</summary>
    public void ToggleSidebar() => IsPaneOpen = !IsPaneOpen;

    public void ShowPeripherals() => ActiveTab = SidebarTab.Peripherals;

    public void ShowSettings() => ActiveTab = SidebarTab.Settings;

    public void ShowMonitor() => ActiveTab = SidebarTab.Monitor;

    public void ShowHistory() => ActiveTab = SidebarTab.History;

    /// <summary>The "last 100 ticks" time-travel debugger panel view-model.</summary>
    public TickHistoryViewModel TickHistory { get; }

    /// <summary>Make original UI context capture explicit after listing media.</summary>
    /// <remarks>2026-12-12, FR-CFG-006/ac-03: Make original UI context capture explicit after listing media. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="cancellationToken">Original cancellation token forwarded to the existing requests.</param>
    /// <returns>A task completing after the original host operations and UI updates.</returns>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var response = await _hostClient.ListMediaAsync(cancellationToken).ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            StatusText = response.Status.Message;
            return;
        }

        foreach (var slot in Slots)
            slot.MarkEmpty();

        foreach (var attachment in response.Attachments)
        {
            var slot = Slots.FirstOrDefault(candidate => candidate.Slot == attachment.Slot);
            slot?.ApplyAttachment(attachment);
        }

        await RefreshKeyboardMapsAsync(cancellationToken).ConfigureAwait(true);
        await RefreshSettingsAsync(cancellationToken).ConfigureAwait(true);

        StatusText = "Connected";
    }

    public void ApplyStatus(EmulatorStatusDto status)
    {
        ArgumentNullException.ThrowIfNull(status);

        foreach (var slot in Slots)
            slot.SetIecActivity(status.IecBusActive);

        // The time-travel debugger only allows inspecting a tick while paused.
        TickHistory.IsPaused = status.RunState == EmulatorRunState.Paused;
    }

    public async Task AttachAsync(AttachSlotViewModel slot, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            await RunOnUiAsync(() => slot.MarkError("No file selected.")).ConfigureAwait(false);
            return;
        }

        byte[]? payload = null;
        if (File.Exists(filePath))
            payload = await File.ReadAllBytesAsync(filePath, cancellationToken).ConfigureAwait(false);

        // Host/gRPC uses ConfigureAwait(false) internally; never assume we are on the UI thread.
        var response = payload is { Length: > 0 }
            ? await _hostClient.AttachMediaAsync(
                slot.Slot,
                filePath,
                slot.IsReadOnly,
                payload,
                Path.GetFileName(filePath),
                cancellationToken).ConfigureAwait(false)
            : await _hostClient.AttachMediaAsync(slot.Slot, filePath, slot.IsReadOnly, cancellationToken)
                .ConfigureAwait(false);

        await RunOnUiAsync(async () =>
        {
            if (!response.Status.IsSuccess)
            {
                slot.MarkError(response.Status.Message);
                StatusText = response.Status.Message;
                return;
            }

            if (response.Attachment is not null)
            {
                slot.ApplyAttachment(response.Attachment, filePath);
                if (slot.SupportsTrueDrive && slot.TrueDrive)
                {
                    _applyingTrueDrive = true;
                    try
                    {
                        await ApplyTrueDriveSelectionAsync(slot, cancellationToken).ConfigureAwait(true);
                    }
                    finally
                    {
                        _applyingTrueDrive = false;
                    }

                    StatusText = $"Attached; True Drive enabled for {slot.Title} (session restarted)";
                    return;
                }
            }

            StatusText = "Attached";
        }).ConfigureAwait(false);
    }

    /// <summary>
    /// Run UI-facing work on the Avalonia UI thread when a live app exists; otherwise inline
    /// (unit tests have no dispatcher loop, so InvokeAsync would hang forever).
    /// </summary>
    private static Task RunOnUiAsync(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess() || Application.Current is null)
        {
            action();
            return Task.CompletedTask;
        }

        return Dispatcher.UIThread.InvokeAsync(action).GetTask();
    }

    private static async Task RunOnUiAsync(Func<Task> action)
    {
        if (Dispatcher.UIThread.CheckAccess() || Application.Current is null)
        {
            await action().ConfigureAwait(false);
            return;
        }

        await Dispatcher.UIThread.InvokeAsync(action).ConfigureAwait(false);
    }

    /// <summary>
    /// Show the host file picker for <paramref name="slot"/> and attach the
    /// chosen file. Backs the reusable peripheral card's Attach button
    /// (FR-UIPERIPHERAL-001). No-op with an inline error if no picker is set.
    /// </summary>
    public async Task AttachFromPickerAsync(AttachSlotViewModel slot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (FilePicker is null)
        {
            slot.MarkError("File picker is unavailable.");
            return;
        }

        var filePath = await FilePicker(slot).ConfigureAwait(true);
        if (!string.IsNullOrWhiteSpace(filePath))
            await AttachAsync(slot, filePath, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>Preserve the ordinal event-name filter and existing True Drive callback.</summary>
    /// <remarks>2026-12-12, FR-DRVTRUE-001/ac-01: Preserve the ordinal event-name filter and existing True Drive callback. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="sender">Original property-change event sender.</param>
    /// <param name="e">Original slot-property notification.</param>
    private async void OnSlotPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!string.Equals(e.PropertyName, nameof(AttachSlotViewModel.TrueDrive), StringComparison.Ordinal) || sender is not AttachSlotViewModel changed)
            return;
        if (_applyingTrueDrive)
            return;

        _applyingTrueDrive = true;
        try
        {
            var active = Slots.FirstOrDefault(slot => slot.SupportsTrueDrive && slot.TrueDrive);
            await ApplyTrueDriveSelectionAsync(active, CancellationToken.None).ConfigureAwait(true);
            StatusText = active is not null
                ? $"True Drive enabled for {active.Title} (session restarted)"
                : "True Drive disabled (session restarted)";
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
        }
        finally
        {
            _applyingTrueDrive = false;
        }
    }

    private async Task ApplyTrueDriveSelectionAsync(AttachSlotViewModel? active, CancellationToken cancellationToken)
    {
        // Single true-drive rig: enabling one drive disables the other.
        if (active is not null)
        {
            foreach (var other in Slots)
            {
                if (other.SupportsTrueDrive && !ReferenceEquals(other, active) && other.TrueDrive)
                    other.TrueDrive = false;
            }
        }

        var device = active?.Slot == MediaSlot.Drive9 ? 9 : 8;
        // Carry the already-attached disk so the rebuilt true-drive session boots with it
        // inserted (the rig loads the D64 at build time).
        var diskPath = active is { IsAttached: true } ? active.FilePath : null;
        await _hostClient.SetTrueDriveAsync(active is not null, device, diskPath, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>Make original UI context capture explicit after the detach request.</summary>
    /// <remarks>2026-12-12, FR-CFG-006/ac-01: Make original UI context capture explicit after the detach request. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="slot">Original peripheral card receiving the detach result.</param>
    /// <param name="cancellationToken">Original cancellation token forwarded to the existing requests.</param>
    /// <returns>A task completing after the original host operations and UI updates.</returns>
    /// <exception cref="ArgumentNullException">The original slot argument is null.</exception>
    public async Task EjectAsync(AttachSlotViewModel slot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slot);

        var response = await _hostClient.DetachMediaAsync(slot.Slot, cancellationToken).ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            slot.MarkError(response.Status.Message);
            StatusText = response.Status.Message;
            return;
        }

        slot.MarkEmpty();
        StatusText = "Ejected";
    }

    public async Task RefreshKeyboardMapsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _hostClient.ListKeyboardMapsAsync(cancellationToken).ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            KeyboardMapStatus = response.Status.Message;
            return;
        }

        KeyboardMaps.Clear();
        foreach (var map in response.KeyboardMaps)
            KeyboardMaps.Add(map);

        var selected = response.KeyboardMaps.FirstOrDefault(map => map.IsSelected) ?? response.KeyboardMaps.FirstOrDefault();
        if (selected is not null)
        {
            _selectedKeyboardMap = selected;
            OnPropertyChanged(nameof(SelectedKeyboardMap));
            KeyboardMapStatus = string.IsNullOrWhiteSpace(selected.Error)
                ? $"Using {selected.DisplayName}"
                : selected.Error;
        }
    }

    public async Task SelectKeyboardMapAsync(string keyboardMapId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyboardMapId))
            return;

        var response = await _hostClient.SetKeyboardMapAsync(keyboardMapId, cancellationToken: cancellationToken).ConfigureAwait(true);
        ApplyKeyboardMapResponse(response);
    }

    public async Task SelectCustomKeyboardMapAsync(
        string filePath,
        byte[] payload,
        CancellationToken cancellationToken = default)
    {
        var response = await _hostClient.SetKeyboardMapAsync(
            $"custom:{Path.GetFileNameWithoutExtension(filePath)}",
            payload,
            Path.GetFileName(filePath),
            filePath,
            cancellationToken).ConfigureAwait(true);
        ApplyKeyboardMapResponse(response);
    }

    public async Task ApplyLimiterAsync(CancellationToken cancellationToken = default)
    {
        var response = await _hostClient.SetLimiterRateAsync(LimiterRatePercent, cancellationToken).ConfigureAwait(true);
        StatusText = response.Status.IsSuccess ? "Limiter updated" : response.Status.Message;
    }

    public async Task ApplySettingsAsync(bool restartRequired, CancellationToken cancellationToken = default)
    {
        if (!TryResolveSelectedPalette(out var paletteId, out var paletteDiagnostic))
        {
            StatusText = paletteDiagnostic;
            SettingsStatusText = paletteDiagnostic;
            return;
        }

        var response = await _hostClient.UpdateSettingsAsync(CreateUpdateSettingsRequest(restartRequired, paletteId), cancellationToken).ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            StatusText = response.Status.Message;
            SettingsStatusText = response.Status.Message;
            return;
        }

        if (response.Settings is not null)
        {
            ApplySettingsFromHost(response.Settings);
            if (!string.IsNullOrWhiteSpace(response.Settings.Display?.Palette))
                _activePaletteId = response.Settings.Display.Palette;
        }
        else
        {
            _activePaletteId = paletteId;
        }

        // Xbox/host warp entry is SetLimiterRate(0). A positive rate on that
        // RPC re-enables the limiter, so warp Apply must send 0 after the DTO.
        if (IsWarpMode)
        {
            var warp = await _hostClient.SetLimiterRateAsync(0, cancellationToken).ConfigureAwait(true);
            if (!warp.Status.IsSuccess)
            {
                StatusText = warp.Status.Message;
                SettingsStatusText = warp.Status.Message;
                return;
            }
        }

        _appliedSettings = CaptureSettings();
        HasPendingSettingsChanges = false;
        RequiresRestart = response.Diagnostics.Any(diagnostic => diagnostic.RestartRequired);
        StatusText = RequiresRestart ? "Settings applied; restart required" : "Settings applied";
        SettingsStatusText = CreateSettingsStatus(response.Diagnostics);
    }

    public async Task ValidateSettingsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _hostClient.ValidateSettingsResourcesAsync(CreateValidateSettingsRequest(), cancellationToken)
            .ConfigureAwait(true);
        if (!response.Status.IsSuccess)
        {
            StatusText = response.Status.Message;
            SettingsStatusText = response.Status.Message;
            return;
        }

        ReplaceSettingsValidationResults(response.Resources);

        var invalidCount = response.Resources.Count(resource => !resource.IsValid);
        var restartCount = response.Resources.Count(resource => resource.RestartRequired);
        SettingsStatusText = invalidCount == 0
            ? restartCount == 0
                ? "Settings validation passed."
                : $"Settings validation passed; {restartCount} setting(s) may require restart."
            : $"Settings validation found {invalidCount} issue(s).";
        StatusText = invalidCount == 0 ? "Settings validated" : "Settings validation failed";
    }

    public void RevertSettings()
    {
        RestoreSettings(_appliedSettings);
        HasPendingSettingsChanges = false;
        RequiresRestart = false;
        ReplaceSettingsValidationResults([]);
        SettingsStatusText = "Reverted to the last applied local settings.";
    }

    public async Task ExecuteMonitorCommandAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(MonitorCommand))
            return;

        var command = MonitorCommand;
        var response = await _hostClient.ExecuteMonitorCommandAsync(command, cancellationToken).ConfigureAwait(true);
        var prompt = $"> {command}";
        var output = response.Status.IsSuccess ? response.Output : response.Status.Message;
        MonitorOutput = string.IsNullOrWhiteSpace(MonitorOutput)
            ? $"{prompt}{Environment.NewLine}{output}"
            : $"{MonitorOutput}{Environment.NewLine}{prompt}{Environment.NewLine}{output}";
    }

    private void ApplyKeyboardMapResponse(KeyboardMapResponse response)
    {
        if (!response.Status.IsSuccess)
        {
            KeyboardMapStatus = response.Status.Message;
            return;
        }

        if (response.KeyboardMap is not null)
        {
            // Select the instance actually present in KeyboardMaps (matched by Id) so
            // the bound ComboBox can display it. The host returns a fresh DTO with
            // IsSelected = true, which value-mismatches every list item (IsSelected =
            // false) and would blank the combo. Custom maps not in the list are added.
            _selectedKeyboardMap = ResolveKeyboardMapInstance(response.KeyboardMap);
            OnPropertyChanged(nameof(SelectedKeyboardMap));
            KeyboardMapStatus = string.IsNullOrWhiteSpace(response.KeyboardMap.Error)
                ? $"Using {response.KeyboardMap.DisplayName}"
                : response.KeyboardMap.Error;
        }
    }

    private KeyboardMapDto ResolveKeyboardMapInstance(KeyboardMapDto map)
    {
        var existing = KeyboardMaps.FirstOrDefault(
            candidate => string.Equals(candidate.Id, map.Id, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            return existing;

        KeyboardMaps.Add(map);
        return map;
    }

    private bool SetSettingsProperty<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
    {
        if (!SetProperty(ref field, value, propertyName))
            return false;

        if (_refreshingSettingsFromHost)
            return true;

        HasPendingSettingsChanges = !CaptureSettings().Equals(_appliedSettings);
        RequiresRestart = HasPendingSettingsChanges && IsRestartRelevant(propertyName);
        if (SettingsValidationResults.Count > 0)
            ReplaceSettingsValidationResults([]);
        SettingsStatusText = HasPendingSettingsChanges
            ? "Settings changed locally. Apply sends supported settings through the host protocol."
            : "Settings match the last applied local state.";
        return true;
    }

    /// <summary>Make original ordinal profile selection explicit.</summary>
    /// <remarks>2026-12-12, FR-CFG-001/ac-05: Make original ordinal profile selection explicit. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="cancellationToken">Original cancellation token forwarded to the existing requests.</param>
    /// <returns>A task completing after the original host operations and UI updates.</returns>
    private async Task RefreshSettingsAsync(CancellationToken cancellationToken)
    {
        var profiles = await _hostClient.ListSettingsProfilesAsync(cancellationToken).ConfigureAwait(true);
        if (profiles.Status.IsSuccess && profiles.Profiles.Count > 0)
        {
            _refreshingSettingsFromHost = true;
            try
            {
                MachineProfiles.Clear();
                foreach (var profile in profiles.Profiles)
                {
                    MachineProfiles.Add(new MachineProfileOption(
                        profile.Id,
                        profile.DisplayName,
                        string.IsNullOrWhiteSpace(profile.Description) ? profile.Machine : profile.Description,
                        false));
                }

                var selectedProfile = profiles.Profiles.FirstOrDefault(profile => profile.IsCurrent) ?? profiles.Profiles[0];
                _selectedMachineProfile = MachineProfiles.First(profile => string.Equals(profile.Id, selectedProfile.Id, StringComparison.Ordinal));
                OnPropertyChanged(nameof(SelectedMachineProfile));
                OnPropertyChanged(nameof(IsVic20Selected));
            }
            finally
            {
                _refreshingSettingsFromHost = false;
            }
        }
        else if (!profiles.Status.IsSuccess)
        {
            SettingsStatusText = profiles.Status.Message;
            return;
        }

        var settings = await _hostClient.GetSettingsAsync(cancellationToken).ConfigureAwait(true);
        if (!settings.Status.IsSuccess || settings.Settings is null)
        {
            if (!settings.Status.IsSuccess)
                SettingsStatusText = settings.Status.Message;
            return;
        }

        _refreshingSettingsFromHost = true;
        try
        {
            ApplySettingsFromHost(settings.Settings);
            _appliedSettings = CaptureSettings();
            HasPendingSettingsChanges = false;
            RequiresRestart = false;
            ReplaceSettingsValidationResults([]);
        }
        finally
        {
            _refreshingSettingsFromHost = false;
        }

        SettingsStatusText = "Settings loaded from host.";
    }

    /// <summary>Factor only the contiguous notification tail after all field assignments.</summary>
    /// <remarks>2026-12-12, FR-CFG-001/ac-05: Factor only the contiguous notification tail after all field assignments. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="settings">Host settings applied before the existing ordered notifications.</param>
    private void ApplySettingsFromHost(SessionSettingsDto settings)
    {
        _limiterRatePercent = Math.Clamp(settings.Limiter.RatePercent, LimiterMinimumPercent, LimiterMaximumPercent);
        _limiterEnabled = settings.Limiter.IsEnabled;
        _selectedMachineProfile = MachineProfiles.FirstOrDefault(profile => string.Equals(profile.Id, settings.ProfileId, StringComparison.OrdinalIgnoreCase))
            ?? _selectedMachineProfile;
        _selectedRenderer = FromRendererId(settings.Display.Renderer);
        _selectedDisplayScale = FromScaleId(settings.Display.Scale);
        _selectedPalette = FromPaletteId(settings.Display.Palette);
        _selectedCropMode = FromCropModeId(settings.Display.CropMode, settings.Display.ShowBorder);
        _selectedAspectMode = FromAspectModeId(settings.Display.AspectMode, settings.Display.MaintainAspectRatio);
        _selectedAudioMode = FromAudioModeId(settings.Audio?.Mode ?? new AudioSettingsDto().Mode);
        _selectedInputMode = FromInputModeId(settings.Input.Mode);
        _selectedPrimaryJoystickPort = FromInputPort(settings.Input.PrimaryJoystickPort);
        _swapJoystickPorts = settings.Input.SwapJoystickPorts;
        _selectedResourceMode = FromResourceModeId(settings.Resources?.Mode ?? new ResourceSettingsDto().Mode);
        _selectedPacingStrategy = FromPacingStrategyId(settings.Limiter.PacingStrategy);
        _vic20Memory.SetFromSpec(settings.Vic20MemorySpec);
        _fileSystemIecRootPath = settings.FileSystemIecRootPath ?? "";
        _fileSystemIecUnit = settings.FileSystemIecUnit is >= 8 and <= 11 ? settings.FileSystemIecUnit : 9;
        _expansionCart.CartKind = string.IsNullOrWhiteSpace(settings.Vic20ExpansionCartKind) ? "none" : settings.Vic20ExpansionCartKind;
        _expansionCart.WriteBack = settings.Vic20ExpansionWriteBack;
        _expansionCart.ConfigPreset = string.IsNullOrWhiteSpace(settings.Vic20ExpansionConfigPreset) ? "start" : settings.Vic20ExpansionConfigPreset;

        NotifyAppliedSettingsChanges();
    }

    public void ApplyWarpMode(WarpModeEvent warpMode)
    {
        _limiterRatePercent = Math.Clamp(warpMode.LimiterRatePercent, LimiterMinimumPercent, LimiterMaximumPercent);
        _limiterEnabled = warpMode.LimiterEnabled;

        OnPropertyChanged(nameof(LimiterRatePercent));
        OnPropertyChanged(nameof(LimiterEnabled));
        OnPropertyChanged(nameof(IsWarpMode));
        OnPropertyChanged(nameof(SpeedCycleLabel));
    }

    private UpdateSettingsRequest CreateUpdateSettingsRequest(bool restartSession, string? paletteId = null)
    {
        return new UpdateSettingsRequest(
            _hostClient.SessionId,
            new LimiterSettingsDto(
                IsWarpMode ? 0 : LimiterRatePercent,
                LimiterEnabled,
                ToPacingStrategyId(SelectedPacingStrategy)),
            new DisplaySettingsDto(
                ToRendererId(SelectedRenderer),
                paletteId ?? ResolvePaletteId(),
                !string.Equals(SelectedCropMode, "Borderless", StringComparison.OrdinalIgnoreCase),
                !string.Equals(SelectedAspectMode, "Square pixels", StringComparison.OrdinalIgnoreCase),
                ToScaleId(SelectedDisplayScale),
                ToCropModeId(SelectedCropMode),
                ToAspectModeId(SelectedAspectMode),
                _paletteRgb),
            new InputSettingsDto(
                SelectedKeyboardMap?.Id ?? "c64:gtk3_pos",
                ToInputPort(SelectedPrimaryJoystickPort),
                SwapJoystickPorts,
                ToInputModeId(SelectedInputMode)),
            GetSelectedMachineProfileId(),
            restartSession,
            new AudioSettingsDto(ToAudioModeId(SelectedAudioMode)),
            new ResourceSettingsDto(ToResourceModeId(SelectedResourceMode)),
            IsVic20Selected ? Vic20MemorySpec : null,
            FileSystemIecRootPath,
            FileSystemIecUnit,
            SelectedExpansionCartKind,
            ExpansionCartWriteBack,
            SelectedExpansionCartPreset,
            ApplyAt: "frame");
    }

    private ValidateSettingsResourcesRequest CreateValidateSettingsRequest()
    {
        return new ValidateSettingsResourcesRequest(
            _hostClient.SessionId,
            new LimiterSettingsDto(LimiterRatePercent, LimiterEnabled, ToPacingStrategyId(SelectedPacingStrategy)),
            new DisplaySettingsDto(
                ToRendererId(SelectedRenderer),
                ResolvePaletteId(),
                !string.Equals(SelectedCropMode, "Borderless", StringComparison.OrdinalIgnoreCase),
                !string.Equals(SelectedAspectMode, "Square pixels", StringComparison.OrdinalIgnoreCase),
                ToScaleId(SelectedDisplayScale),
                ToCropModeId(SelectedCropMode),
                ToAspectModeId(SelectedAspectMode),
                _paletteRgb),
            new InputSettingsDto(
                SelectedKeyboardMap?.Id ?? "c64:gtk3_pos",
                ToInputPort(SelectedPrimaryJoystickPort),
                SwapJoystickPorts,
                ToInputModeId(SelectedInputMode)),
            new AudioSettingsDto(ToAudioModeId(SelectedAudioMode)),
            new ResourceSettingsDto(ToResourceModeId(SelectedResourceMode)));
    }

    private void ReplaceSettingsValidationResults(IEnumerable<SettingsResourceValidationDto> resources)
    {
        SettingsValidationResults.Clear();
        foreach (var resource in resources)
            SettingsValidationResults.Add(resource);

        OnPropertyChanged(nameof(HasSettingsValidationResults));
    }

    private static string CreateSettingsStatus(IReadOnlyList<SettingApplyDiagnosticDto> diagnostics)
    {
        if (diagnostics.Count == 0)
            return "Settings applied.";

        return string.Join(" ", diagnostics.Select(diagnostic => diagnostic.Message));
    }

    private string ResolvePaletteId()
    {
        return TryResolveSelectedPalette(out var paletteId, out _)
            ? paletteId
            : _activePaletteId;
    }

    /// <summary>
    /// Named palettes map to their ids. A discovered or existing .vpl file maps
    /// to its file name without the extension. A missing .vpl does not replace
    /// <see cref="_activePaletteId"/>.
    /// </summary>
    private bool TryResolveSelectedPalette(out string paletteId, out string diagnostic)
    {
        diagnostic = "";
        _paletteRgb = "";
        var selected = SelectedPalette ?? "";
        if (selected.EndsWith(".vpl", StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(selected))
            {
                paletteId = _activePaletteId;
                diagnostic = "Palette file was not found. The active palette was not replaced.";
                return false;
            }

            var fullPath = Path.GetFullPath(selected);
            if (!TryReadPaletteFile(fullPath, out var paletteRgb, out diagnostic))
            {
                paletteId = _activePaletteId;
                return false;
            }

            _paletteRgb = paletteRgb;
            if (_discoveredPalettes.TryGetValue(fullPath, out var discovered) && !string.IsNullOrWhiteSpace(discovered))
            {
                paletteId = discovered;
                return true;
            }

            paletteId = Path.GetFileNameWithoutExtension(fullPath);
            return true;
        }

        paletteId = ToPaletteId(selected);
        return true;
    }

    /// <summary>VIC-II palette length. VICE rejects fewer or more entries.</summary>
    private const int VicIiPaletteEntries = 16;

    /// <summary>
    /// VICE <c>palette_load_core</c> accepts a line when it yields three
    /// hexadecimal channel values in 0..255. Extra tokens are a warning, not
    /// a rejection. Blank lines and <c>#</c> comments are skipped. VIC-II
    /// palettes have <see cref="VicIiPaletteEntries"/> colors: fewer or more
    /// entries are errors and do not replace the active palette.
    /// </summary>
    private static bool PaletteFileHasColors(string path, out string diagnostic)
        => TryReadPaletteFile(path, out _, out diagnostic);

    private static bool TryReadPaletteFile(string path, out string paletteRgb, out string diagnostic)
    {
        paletteRgb = "";
        diagnostic = "";
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            diagnostic = "Palette file could not be read. The active palette was not replaced.";
            return false;
        }

        var colors = new string[VicIiPaletteEntries];
        var entries = 0;
        var lineNumber = 0;
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == '#')
                continue;

            if (!PaletteLineHasRgb(trimmed, out var rrggbb))
            {
                diagnostic = "Palette file line " + lineNumber.ToString(CultureInfo.InvariantCulture)
                    + " is invalid. The active palette was not replaced.";
                return false;
            }

            if (entries < colors.Length)
                colors[entries] = rrggbb;
            entries++;
        }

        if (entries != VicIiPaletteEntries)
        {
            diagnostic = "Palette file has " + entries.ToString(CultureInfo.InvariantCulture)
                + " colors and VIC-II expects " + VicIiPaletteEntries.ToString(CultureInfo.InvariantCulture)
                + ". The active palette was not replaced.";
            return false;
        }

        paletteRgb = string.Concat(colors);
        return paletteRgb.Length == VicIiPaletteEntries * 6;
    }

    private static bool PaletteLineHasRgb(string line, out string rrggbb)
    {
        rrggbb = "";
        var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
            return false;

        Span<int> channels = stackalloc int[3];
        for (var i = 0; i < 3; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
                return false;
            if ((uint)value > 255)
                return false;
            channels[i] = value;
        }

        rrggbb = channels[0].ToString("x2", CultureInfo.InvariantCulture)
            + channels[1].ToString("x2", CultureInfo.InvariantCulture)
            + channels[2].ToString("x2", CultureInfo.InvariantCulture);
        return true;
    }

    private static string ToPaletteId(string palette)
    {
        return palette switch
        {
            "Pepto" => "pepto",
            "Monochrome green" => "monochrome-green",
            "Amber" => "amber",
            _ => "vice"
        };
    }

    private static string ToRendererId(string renderer)
    {
        return renderer switch
        {
            "Software" => "software",
            _ => "host"
        };
    }

    private static string FromRendererId(string renderer)
    {
        return renderer switch
        {
            "software" => "Software",
            _ => "Host direct"
        };
    }

    private static string ToScaleId(string scale)
    {
        return scale switch
        {
            "Fit window" => "fit-window",
            _ => scale
        };
    }

    private static string FromScaleId(string scale)
    {
        return scale switch
        {
            "fit-window" => "Fit window",
            "" => "2x",
            _ => scale
        };
    }

    private static string ToCropModeId(string cropMode)
    {
        return cropMode switch
        {
            "Full frame" => "full-frame",
            "Borderless" => "borderless",
            _ => "visible-area"
        };
    }

    private static string FromCropModeId(string cropMode, bool showBorder)
    {
        return cropMode switch
        {
            "full-frame" => "Full frame",
            "borderless" => "Borderless",
            "visible-area" => "Visible area",
            _ => showBorder ? "Visible area" : "Borderless"
        };
    }

    private static string ToAspectModeId(string aspectMode)
    {
        return aspectMode switch
        {
            "Square pixels" => "square-pixels",
            "Force 4:3" => "force-4-3",
            _ => "vice-pixel-aspect"
        };
    }

    private static string FromAspectModeId(string aspectMode, bool maintainAspectRatio)
    {
        return aspectMode switch
        {
            "square-pixels" => "Square pixels",
            "force-4-3" => "Force 4:3",
            "vice-pixel-aspect" => "VICE pixel aspect",
            _ => maintainAspectRatio ? "VICE pixel aspect" : "Square pixels"
        };
    }

    private static string ToAudioModeId(string audioMode)
    {
        return audioMode switch
        {
            "Muted" => "muted",
            "Unavailable" => "unavailable",
            _ => "enabled"
        };
    }

    private static string FromAudioModeId(string audioMode)
    {
        return audioMode switch
        {
            "muted" => "Muted",
            "unavailable" => "Unavailable",
            _ => "Enabled"
        };
    }

    private static string ToInputModeId(string inputMode)
    {
        return inputMode switch
        {
            "Keyboard only" => "keyboard-only",
            "Disabled" => "disabled",
            _ => "keyboard-joystick"
        };
    }

    private static string FromInputModeId(string inputMode)
    {
        return inputMode switch
        {
            "keyboard-only" => "Keyboard only",
            "disabled" => "Disabled",
            _ => "Keyboard + joystick"
        };
    }

    private static string ToResourceModeId(string resourceMode)
    {
        return resourceMode switch
        {
            "Use configured paths" => "configured-paths",
            "Missing resources" => "missing-resources",
            _ => "auto-detect"
        };
    }

    private static string FromResourceModeId(string resourceMode)
    {
        return resourceMode switch
        {
            "configured-paths" => "Use configured paths",
            "missing-resources" => "Missing resources",
            _ => "Auto detect"
        };
    }

    private static string FromPaletteId(string palette)
    {
        return palette switch
        {
            "pepto" => "Pepto",
            "monochrome-green" => "Monochrome green",
            "amber" => "Amber",
            _ => "VICE default"
        };
    }

    private static InputPort ToInputPort(string inputPort)
    {
        return string.Equals(inputPort, "Joystick 1", StringComparison.OrdinalIgnoreCase)
            ? InputPort.Joystick1
            : InputPort.Joystick2;
    }

    private static string FromInputPort(InputPort inputPort)
    {
        return inputPort == InputPort.Joystick1 ? "Joystick 1" : "Joystick 2";
    }

    private static string ToPacingStrategyId(string strategy)
        => string.Equals(strategy, "VICE", StringComparison.OrdinalIgnoreCase) ? "vice" : "semaphore";

    private static string FromPacingStrategyId(string id)
        => string.Equals(id, "semaphore", StringComparison.OrdinalIgnoreCase) ? "Semaphore" : "VICE";

    private static bool IsRestartRelevant(string propertyName)
    {
        return propertyName is nameof(SelectedMachineProfile) or nameof(SelectedResourceMode)
            or nameof(SelectedVic20MemoryPreset) or nameof(Vic20Blk0) or nameof(Vic20Blk1)
            or nameof(Vic20Blk2) or nameof(Vic20Blk3) or nameof(Vic20Blk5);
    }

    private SettingsSnapshot CaptureSettings()
    {
        return new SettingsSnapshot(
            LimiterRatePercent,
            LimiterEnabled,
            GetSelectedMachineProfileId(),
            SelectedRenderer,
            SelectedDisplayScale,
            SelectedCropMode,
            SelectedAspectMode,
            SelectedPalette,
            SelectedAudioMode,
            SelectedInputMode,
            SelectedPrimaryJoystickPort,
            SwapJoystickPorts,
            SelectedResourceMode,
            SelectedPacingStrategy);
    }

    /// <summary>Make original ordinal snapshot profile selection explicit.</summary>
    /// <remarks>2026-12-12, FR-CFG-001/ac-01: Make original ordinal snapshot profile selection explicit. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="snapshot">Original settings snapshot whose values are restored.</param>
    private void RestoreSettings(SettingsSnapshot snapshot)
    {
        _limiterRatePercent = snapshot.LimiterRatePercent;
        _limiterEnabled = snapshot.LimiterEnabled;
        _selectedMachineProfile = MachineProfiles.FirstOrDefault(profile => string.Equals(profile.Id, snapshot.MachineProfileId, StringComparison.Ordinal)) ?? MachineProfiles[0];
        _selectedRenderer = snapshot.Renderer;
        _selectedDisplayScale = snapshot.DisplayScale;
        _selectedCropMode = snapshot.CropMode;
        _selectedAspectMode = snapshot.AspectMode;
        _selectedPalette = snapshot.Palette;
        _selectedAudioMode = snapshot.AudioMode;
        _selectedInputMode = snapshot.InputMode;
        _selectedPrimaryJoystickPort = snapshot.PrimaryJoystickPort;
        _swapJoystickPorts = snapshot.SwapJoystickPorts;
        _selectedResourceMode = snapshot.ResourceMode;
        _selectedPacingStrategy = snapshot.PacingStrategy;

        OnPropertyChanged(nameof(LimiterRatePercent));
        OnPropertyChanged(nameof(LimiterEnabled));
        OnPropertyChanged(nameof(IsWarpMode)); // derived from LimiterEnabled; keep the Warp toggle in sync
        OnPropertyChanged(nameof(SpeedCycleLabel));
        OnPropertyChanged(nameof(SelectedMachineProfile));
        OnPropertyChanged(nameof(IsVic20Selected));
        OnPropertyChanged(nameof(SelectedRenderer));
        OnPropertyChanged(nameof(SelectedDisplayScale));
        OnPropertyChanged(nameof(SelectedCropMode));
        OnPropertyChanged(nameof(SelectedAspectMode));
        OnPropertyChanged(nameof(SelectedPalette));
        OnPropertyChanged(nameof(SelectedAudioMode));
        OnPropertyChanged(nameof(SelectedInputMode));
        OnPropertyChanged(nameof(SelectedPrimaryJoystickPort));
        OnPropertyChanged(nameof(SwapJoystickPorts));
        OnPropertyChanged(nameof(SelectedResourceMode));
        OnPropertyChanged(nameof(SelectedPacingStrategy));
    }

    private string GetSelectedMachineProfileId()
    {
        if (_selectedMachineProfile is not null)
            return _selectedMachineProfile.Id;

        return MachineProfiles.FirstOrDefault()?.Id ?? "c64";
    }

    // ---- Save-on-exit toggles + persistence capture/apply --------------------

    /// <summary>Persist the Settings tab to vice-sharp.ini on exit (user toggle).</summary>
    public bool SaveSettingsOnExit
    {
        get => _saveSettingsOnExit;
        set => SetProperty(ref _saveSettingsOnExit, value);
    }

    /// <summary>Persist transient session state (attached media + keyboard map) on exit (user toggle).</summary>
    public bool SaveTransientValuesOnExit
    {
        get => _saveTransientValuesOnExit;
        set => SetProperty(ref _saveTransientValuesOnExit, value);
    }

    /// <summary>Capture the current Settings-tab values for persistence.</summary>
    public PersistedSettings CapturePersistedSettings() => new(
        LimiterRatePercent,
        LimiterEnabled,
        GetSelectedMachineProfileId(),
        SelectedRenderer,
        SelectedDisplayScale,
        SelectedCropMode,
        SelectedAspectMode,
        SelectedPalette,
        SelectedAudioMode,
        SelectedInputMode,
        SelectedPrimaryJoystickPort,
        SwapJoystickPorts,
        SelectedResourceMode,
        (int)DockSide,
        SelectedPacingStrategy,
        MasterVolumePercent,
        Muted);

    /// <summary>Capture the current transient state (attached media + keyboard map).</summary>
    public PersistedTransient CapturePersistedTransient()
    {
        var attachments = Slots
            .Where(slot => slot.IsAttached && !string.IsNullOrWhiteSpace(slot.FilePath))
            .Select(slot => new PersistedAttachment(slot.Slot.ToString(), slot.FilePath, slot.IsReadOnly, slot.TrueDrive))
            .ToList();

        return new PersistedTransient(attachments, SelectedKeyboardMap?.Id, SelectedKeyboardMap?.SourcePath);
    }

    /// <summary>Apply persisted Settings-tab values and push them to the host.</summary>
    public async Task ApplyPersistedSettingsAsync(PersistedSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        LimiterRatePercent = Math.Clamp(settings.LimiterRatePercent, LimiterMinimumPercent, LimiterMaximumPercent);
        LimiterEnabled = settings.LimiterEnabled;
        SelectedMachineProfile = MachineProfiles.FirstOrDefault(
            profile => string.Equals(profile.Id, settings.MachineProfileId, StringComparison.OrdinalIgnoreCase)) ?? SelectedMachineProfile;
        SelectedRenderer = settings.Renderer;
        SelectedDisplayScale = settings.DisplayScale;
        SelectedCropMode = settings.CropMode;
        SelectedAspectMode = settings.AspectMode;
        SelectedPalette = settings.Palette;
        SelectedAudioMode = settings.AudioMode;
        SelectedInputMode = settings.InputMode;
        SelectedPrimaryJoystickPort = settings.PrimaryJoystickPort;
        SwapJoystickPorts = settings.SwapJoystickPorts;
        SelectedResourceMode = settings.ResourceMode;
        SelectedPacingStrategy = settings.PacingStrategy;
        MasterVolumePercent = settings.MasterVolumePercent;
        Muted = settings.Muted;
        if ((AttachDockSide)settings.DockSide == AttachDockSide.Right)
            DockRight();
        else
            DockLeft();

        await ApplySettingsAsync(RequiresRestart, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>Re-apply persisted transient state: attached media + true-drive, then the keyboard map last.</summary>
    public async Task ApplyPersistedTransientAsync(PersistedTransient transient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transient);

        foreach (var attachment in transient.Attachments)
        {
            if (string.IsNullOrWhiteSpace(attachment.FilePath) || !File.Exists(attachment.FilePath))
                continue;
            if (!Enum.TryParse<MediaSlot>(attachment.Slot, out var slot))
                continue;

            await _hostClient.AttachMediaAsync(slot, attachment.FilePath, attachment.IsReadOnly, cancellationToken).ConfigureAwait(true);
        }

        await RefreshAsync(cancellationToken).ConfigureAwait(true);

        var driveAttachments = transient.Attachments
            .Where(attachment => Enum.TryParse<MediaSlot>(attachment.Slot, out var slot)
                && slot is MediaSlot.Drive8 or MediaSlot.Drive9)
            .ToArray();
        if (driveAttachments.Length > 0)
        {
            var activeAttachment = driveAttachments.FirstOrDefault(attachment => attachment.TrueDrive);
            AttachSlotViewModel? activeSlot = null;

            _applyingTrueDrive = true;
            try
            {
                foreach (var slot in Slots.Where(slot => slot.SupportsTrueDrive))
                {
                    var isActive = activeAttachment is not null
                        && string.Equals(slot.Slot.ToString(), activeAttachment.Slot, StringComparison.Ordinal);
                    slot.TrueDrive = isActive;
                    if (isActive)
                        activeSlot = slot;
                }

                await ApplyTrueDriveSelectionAsync(activeSlot, cancellationToken).ConfigureAwait(true);
            }
            finally
            {
                _applyingTrueDrive = false;
            }
        }

        // Restore the keyboard map LAST. RefreshAsync (and a true-drive session
        // rebuild) re-list the keyboard maps and reset the selection to the host
        // default, so applying it earlier was immediately clobbered (symptom: the
        // keyboard map reverted to the first entry after restart).
        if (!string.IsNullOrWhiteSpace(transient.KeyboardMapId))
        {
            if (!string.IsNullOrWhiteSpace(transient.KeyboardMapSourcePath) && File.Exists(transient.KeyboardMapSourcePath))
            {
                var payload = await File.ReadAllBytesAsync(transient.KeyboardMapSourcePath, cancellationToken).ConfigureAwait(true);
                await SelectCustomKeyboardMapAsync(transient.KeyboardMapSourcePath, payload, cancellationToken).ConfigureAwait(true);
            }
            else
            {
                await SelectKeyboardMapAsync(transient.KeyboardMapId, cancellationToken).ConfigureAwait(true);
            }
        }
    }

    /// <summary>Publish the original ordered notifications after applying the host settings fields.</summary>
    /// <remarks>2026-12-12, FR-CFG-001/ac-05: isolate contiguous synchronous operations; preserve UI context, allocation, notification and exception order.</remarks>
    private void NotifyAppliedSettingsChanges()
    {
        OnPropertyChanged(nameof(LimiterRatePercent));
        OnPropertyChanged(nameof(LimiterEnabled));
        OnPropertyChanged(nameof(IsWarpMode)); // derived from LimiterEnabled; keep the Warp toggle in sync
        OnPropertyChanged(nameof(SpeedCycleLabel));
        OnPropertyChanged(nameof(SelectedMachineProfile));
        OnPropertyChanged(nameof(SelectedRenderer));
        OnPropertyChanged(nameof(SelectedDisplayScale));
        OnPropertyChanged(nameof(SelectedPalette));
        OnPropertyChanged(nameof(SelectedCropMode));
        OnPropertyChanged(nameof(SelectedAspectMode));
        OnPropertyChanged(nameof(SelectedAudioMode));
        OnPropertyChanged(nameof(SelectedInputMode));
        OnPropertyChanged(nameof(SelectedPrimaryJoystickPort));
        OnPropertyChanged(nameof(SwapJoystickPorts));
        OnPropertyChanged(nameof(SelectedResourceMode));
        OnPropertyChanged(nameof(SelectedPacingStrategy));
        OnPropertyChanged(nameof(IsVic20Selected));
        OnPropertyChanged(nameof(SelectedVic20MemoryPreset));
        OnPropertyChanged(nameof(Vic20Blk0));
        OnPropertyChanged(nameof(Vic20Blk1));
        OnPropertyChanged(nameof(Vic20Blk2));
        OnPropertyChanged(nameof(Vic20Blk3));
        OnPropertyChanged(nameof(Vic20Blk5));
        OnPropertyChanged(nameof(FileSystemIecRootPath));
        OnPropertyChanged(nameof(FileSystemIecUnit));
        OnPropertyChanged(nameof(SelectedExpansionCartKind));
        OnPropertyChanged(nameof(ExpansionCartWriteBack));
        OnPropertyChanged(nameof(SelectedExpansionCartPreset));
        OnPropertyChanged(nameof(ExpansionCartPresets));
    }
}
