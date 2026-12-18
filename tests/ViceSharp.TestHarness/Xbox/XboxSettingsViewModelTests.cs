namespace ViceSharp.TestHarness.Xbox;

using System.Linq;
using System.Threading.Tasks;
using ViceSharp.Abstractions;
using ViceSharp.Core.FlashCarts;
using ViceSharp.Core.Vic20;
using ViceSharp.Protocol;
using ViceSharp.TestHarness.Xbox.Fakes;
using ViceSharp.Xbox.ViewModels;
using Xunit;

/// <summary>
/// PLAN-XBOXUWP S26 (IMPL-XBOXUWP-026), area XSET / XMVVM. TEST-XSET-001 off-console
/// coverage for <see cref="XboxSettingsViewModel"/>: the 10-foot settings ViewModel
/// that reproduces the desktop settings behaviors against the portable
/// <see cref="IXboxSettingsGateway"/> seam. Every test drives a
/// <see cref="FakeXboxSettingsGateway"/> with canned Get/Update/Validate/ListProfiles
/// DTOs, so the suite runs with no engine, host, console, or XAML dependency
/// (TR-MVVM-001) and uses plain <see cref="FactAttribute"/> (no console gate).
/// </summary>
/// <remarks>2026-12-13: FR-FLASHCART-001/uwp-entry-and-attach. Use relative synthetic fixture paths without machine roots; preserve assertions, case identities, path aliases and mock controls. No new criterion or acceptance claim.</remarks>
[Trait("Category", "Xbox")]
public sealed class XboxSettingsViewModelTests
{
    private const string SessionId = "xbox-session-1";

    /// <summary>
    /// A fully-populated host-canonical settings payload with distinctive stored ids
    /// (palette "pepto", pacing "vice", primary joystick Joystick2, etc.) so the tests
    /// can assert the catalog id-&gt;label binding and label-&gt;id application.
    /// </summary>
    private static SessionSettingsDto CanonicalSettings() => new(
        "c64",
        new LimiterSettingsDto(100, true, "vice"),
        new DisplaySettingsDto("host", "pepto", true, true, "2x", "visible-area", "vice-pixel-aspect"),
        new InputSettingsDto("c64:gtk3_pos", InputPort.Joystick2, false, "keyboard-joystick"),
        new AudioSettingsDto("enabled"),
        new ResourceSettingsDto("auto-detect"));

    private static SessionSettingsDto Vic20Settings(string memorySpec = "none") => new(
        "vic20",
        new LimiterSettingsDto(100, true, "vice"),
        new DisplaySettingsDto("host", "vice", true, true, "2x", "visible-area", "vice-pixel-aspect"),
        new InputSettingsDto("c64:gtk3_pos", InputPort.Joystick2, false, "keyboard-joystick"),
        new AudioSettingsDto("enabled"),
        new ResourceSettingsDto("auto-detect"),
        Vic20MemorySpec: memorySpec);

    /// <summary>
    /// Regression: cart kind "none" with empty AvailablePresets left SelectedExpansionCartPreset
    /// "start" outside ItemsSource; UWP ComboBox TwoWay null-cleared and re-set forever
    /// (stack overflow on Settings Apply / AdoptSettings). NonePresets must keep "start" in list.
    /// </summary>
    /// <summary>
    /// Built FE3 image from core builder attaches through the same cart media path as UI.
    /// </summary>
    [Fact]
    public async Task ExpansionCartImage_AttachBuiltFe3Image_UsesCartridgeSlot()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = Vic20Settings("all") with { ProfileId = "vic20", Vic20ExpansionCartKind = "fe3" },
            CannedProfiles = [new SettingsProfileDto("vic20", "VIC-20 PAL", "xvic", true, true, "vic20 pal")],
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        var img = new FlashImageBuilder(FlashCartProfiles.Fe3).Build();
        await vm.AttachExpansionCartImageAsync(@"built/fe3.bin", img, "fe3.bin", ct);

        Assert.Equal(MediaSlot.Cartridge, fake.AttachedSlot);
        Assert.Equal(FinalExpansion3Cartridge.FlashSize, fake.AttachedPayload?.Length);
        Assert.True(vm.HasExpansionCartImage);
    }

    /// <summary>
    /// UWP must manage FE3/Ultimem/Mega-Cart image content (attach/eject), not kind alone.
    /// </summary>
    [Fact]
    public async Task ExpansionCartImage_AttachAndEject_UpdatesStatusAndMediaSlot()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = Vic20Settings("all") with
            {
                ProfileId = "vic20",
                Vic20ExpansionCartKind = "fe3",
                Vic20ExpansionWriteBack = true,
                Vic20ExpansionConfigPreset = "start",
            },
            CannedProfiles =
            [
                new SettingsProfileDto("vic20", "VIC-20 PAL", "xvic", true, true, "vic20 pal"),
            ],
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        Assert.False(vm.HasExpansionCartImage);
        Assert.Contains("No flash", vm.ExpansionCartImageStatus, StringComparison.OrdinalIgnoreCase);

        var payload = new byte[0x80000]; // FE3-sized
        await vm.AttachExpansionCartImageAsync(@"carts/fe3.bin", payload, "fe3.bin", ct);

        Assert.True(vm.HasExpansionCartImage);
        Assert.Contains("fe3.bin", vm.ExpansionCartImageStatus, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(MediaSlot.Cartridge, fake.AttachedSlot);
        Assert.False(fake.AttachedReadOnly); // write-back on → not read-only
        Assert.Equal(0x80000, fake.AttachedPayload?.Length);

        await vm.EjectExpansionCartImageAsync(ct);
        Assert.False(vm.HasExpansionCartImage);
        Assert.Equal(MediaSlot.Cartridge, fake.DetachedSlot);
        Assert.Contains("No flash", vm.ExpansionCartImageStatus, StringComparison.OrdinalIgnoreCase);
    }

    /// <remarks>2026-12-12: TR-MVVM-001 (existing criteria: ac-1, ac-2, ac-3, ac-4, ac-5, ac-6, ac-7, ac-8). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task ExpansionCartNone_PresetStaysInItemsSource_SurvivesTwoWayEcho()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = Vic20Settings("none"),
            CannedProfiles =
            [
                new SettingsProfileDto("vic20", "VIC-20 PAL", "xvic", true, true, "vic20 pal"),
                new SettingsProfileDto("vic20ntsc", "VIC-20 NTSC", "xvic", false, true, "vic20 ntsc"),
            ],
            UpdateResponseOverride = Vic20Settings("none") with { ProfileId = "vic20" },
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        Assert.Equal("none", vm.SelectedExpansionCartKind);
        Assert.Contains("start", vm.ExpansionCartPresets, StringComparer.Ordinal);
        Assert.Equal("start", vm.SelectedExpansionCartPreset);

        var depth = 0;
        var maxDepth = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not (
                nameof(XboxSettingsViewModel.SelectedExpansionCartKind)
                or nameof(XboxSettingsViewModel.SelectedExpansionCartPreset)
                or nameof(XboxSettingsViewModel.ExpansionCartPresets)))
            {
                return;
            }

            depth++;
            maxDepth = Math.Max(maxDepth, depth);
            try
            {
                vm.SelectedExpansionCartPreset = null!;
                vm.SelectedExpansionCartPreset = "";
                vm.SelectedExpansionCartPreset = vm.SelectedExpansionCartPreset;
                vm.SelectedExpansionCartKind = vm.SelectedExpansionCartKind;
            }
            finally
            {
                depth--;
            }
        };

        // Apply path: host returns same settings (PAL restart adopt).
        vm.SelectedProfileId = "vic20";
        await vm.ApplySettingsAsync(restartSession: true, ct);

        Assert.True(maxDepth < 12, $"Expansion cart TwoWay depth {maxDepth}");
        Assert.Equal("start", vm.SelectedExpansionCartPreset);
        Assert.Contains("start", vm.ExpansionCartPresets, StringComparer.Ordinal);
    }

    /// <summary>
    /// Regression: UWP TwoWay ComboBox/ToggleSwitch write-back re-enters setters when
    /// PropertyChanged fires for the same values. Unbounded re-notify caused
    /// STATUS_STACK_OVERFLOW (0xc00000fd) in Windows.UI.Xaml.dll when selecting RAM preset
    /// "All" (WER 2026-08-06, ViceSharp.Xbox 1.2.7).
    /// Acceptance: simulated TwoWay echo of every memory property stays within a shallow
    /// re-entrancy budget; preset "All" maps to xvic "all" and RequiresRestart.
    /// </summary>
    /// <remarks>2026-12-12: TR-MVVM-001 (existing criteria: ac-1, ac-2, ac-3, ac-4, ac-5, ac-6, ac-7, ac-8). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task SelectedVic20MemoryPreset_All_SurvivesTwoWayBindingReentrancy()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = CreateReentrantMemoryGateway();
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);
        Assert.True(vm.IsVic20Selected);
        Assert.Equal("Unexpanded", vm.SelectedVic20MemoryPreset);

        var depth = 0;
        var maxDepth = 0;
        var nullClears = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not (
                nameof(XboxSettingsViewModel.SelectedVic20MemoryPreset)
                or nameof(XboxSettingsViewModel.Vic20Blk0)
                or nameof(XboxSettingsViewModel.Vic20Blk1)
                or nameof(XboxSettingsViewModel.Vic20Blk2)
                or nameof(XboxSettingsViewModel.Vic20Blk3)
                or nameof(XboxSettingsViewModel.Vic20Blk5)))
            {
                return;
            }

            depth++;
            maxDepth = Math.Max(maxDepth, depth);
            try
            {
                // Mirror WinUI ComboBox: intermediate null/empty clear, then write-back.
                if (string.Equals(e.PropertyName, nameof(XboxSettingsViewModel.SelectedVic20MemoryPreset), StringComparison.Ordinal))
                {
                    nullClears++;
                    vm.SelectedVic20MemoryPreset = null!;
                    vm.SelectedVic20MemoryPreset = "";
                }

                vm.SelectedVic20MemoryPreset = vm.SelectedVic20MemoryPreset;
                vm.Vic20Blk0 = vm.Vic20Blk0;
                vm.Vic20Blk1 = vm.Vic20Blk1;
                vm.Vic20Blk2 = vm.Vic20Blk2;
                vm.Vic20Blk3 = vm.Vic20Blk3;
                vm.Vic20Blk5 = vm.Vic20Blk5;
            }
            finally
            {
                depth--;
            }
        };

        vm.SelectedVic20MemoryPreset = "All";
        AssertOriginalMemoryReentrancy(vm, maxDepth, nullClears);

        // Second selection (Apply/Adopt re-push of same map) must not re-enter deeply.
        maxDepth = 0;
        vm.SelectedVic20MemoryPreset = "All";
        Assert.True(maxDepth < 4, $"Re-select All depth {maxDepth} should be near-zero with guards.");
    }

    /// <summary>
    /// FR-XSET-001, TR-XMVVM-001. TEST-XSET-001.
    /// Use case: opening the 10-foot Settings page loads the host-canonical settings and
    /// the available profiles, binding every stored id to its display label.
    /// Acceptance: after <see cref="XboxSettingsViewModel.RefreshAsync"/>, GetSettings and
    /// ListSettingsProfiles were each called, the stored palette id "pepto" is bound as the
    /// selected label "Pepto" (and renderer/joystick/resource/pacing likewise), the profile
    /// list is populated with the current profile selected, and IsDirty is false.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_LoadsSettingsAndProfiles_BindsLabels_NotDirty()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway { CannedSettings = CanonicalSettings() };
        var vm = new XboxSettingsViewModel(fake, SessionId);

        await vm.RefreshAsync(ct);

        Assert.Equal(1, fake.GetSettingsCount);

        // Stored ids bound to their display labels via the catalog From* maps.
        Assert.Equal("Pepto", vm.SelectedPalette);
        Assert.Equal("Host direct", vm.SelectedRenderer);
        Assert.Equal("2x", vm.SelectedDisplayScale);
        Assert.Equal("Visible area", vm.SelectedCropMode);
        Assert.Equal("VICE pixel aspect", vm.SelectedAspectMode);
        Assert.Equal("Enabled", vm.SelectedAudioMode);
        Assert.Equal("Keyboard + joystick", vm.SelectedInputMode);
        Assert.Equal("Joystick 2", vm.SelectedPrimaryJoystickPort);
        Assert.False(vm.SwapJoystickPorts);
        Assert.Equal("Auto detect", vm.SelectedResourceMode);
        Assert.Equal("VICE", vm.SelectedPacingStrategy);
        Assert.Equal(100, vm.LimiterRatePercent);

        // Pickers expose the shared catalog option lists.
        Assert.Same(SettingsOptionCatalog.PaletteModes, vm.Palettes);
        Assert.Same(SettingsOptionCatalog.ResourceModes, vm.ResourceModes);

        // Profiles populated + current selected.
        Assert.NotEmpty(vm.Profiles);
        Assert.Equal("c64", vm.SelectedProfileId);

        Assert.False(vm.IsDirty);
        Assert.False(vm.RequiresRestart);
    }

    /// <summary>
    /// FR-XSET-001, FR-XSET-005, TR-XMVVM-001. TEST-XSET-001.
    /// Use case: the operator changes a setting and applies; the ViewModel sends canonical
    /// stored ids (never display labels) through the host and adopts whatever the host
    /// canonicalized back.
    /// Acceptance: after dirtying the renderer and calling ApplySettingsAsync, the recorded
    /// UpdateSettingsRequest carries the canonical id "software" for the changed field and
    /// "pepto" (not "Pepto") for the unchanged palette; the ViewModel adopts the host-returned
    /// renderer ("Host direct") even though "Software" was sent; IsDirty clears; and the
    /// Xbox-only mute preference never leaks into the audio-mode DTO.
    /// </summary>
    [Fact]
    public async Task ApplySettingsAsync_SendsCanonicalIds_AdoptsHostCanonical_ClearsDirty()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = CanonicalSettings(),
            // Host canonicalizes the renderer back to "host" (rejecting the "software" edit)
            // and echoes the rest, proving the ViewModel re-binds from the response.
            UpdateResponseOverride = CanonicalSettings(),
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        vm.SelectedRenderer = "Software";
        vm.Muted = true;                 // Xbox-only pref: must not enter the audio-mode DTO.
        Assert.True(vm.IsDirty);

        await vm.ApplySettingsAsync(restartSession: false, ct);

        Assert.NotNull(fake.LastUpdateRequest);
        Assert.Equal(SessionId, fake.LastUpdateRequest!.SessionId);
        Assert.Equal("software", fake.LastUpdateRequest.Display!.Renderer); // label -> canonical id
        Assert.Equal("pepto", fake.LastUpdateRequest.Display!.Palette);     // "pepto", not "Pepto"
        Assert.False(fake.LastUpdateRequest.RestartSession);
        Assert.Equal("enabled", fake.LastUpdateRequest.Audio!.Mode);        // mute did not leak in

        // Host-canonical adoption: the response renderer ("host") wins over the sent "Software".
        Assert.Equal("Host direct", vm.SelectedRenderer);
        Assert.False(vm.IsDirty);
    }

    /// <summary>
    /// FR-XSET-002, TR-XMVVM-001. TEST-XSET-001.
    /// Use case: rebuild-required changes (machine profile or resource mode) are flagged for
    /// restart, while live display changes are not.
    /// Acceptance: changing the resource mode or the profile sets RequiresRestart true; a plain
    /// renderer (display) change leaves RequiresRestart false; and Apply(restartSession:true)
    /// forwards RestartSession=true.
    /// </summary>
    [Fact]
    public async Task RequiresRestart_GatedByProfileAndResourceMode_NotByDisplay()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = CanonicalSettings(),
            CannedProfiles = new[]
            {
                new SettingsProfileDto("c64", "C64 PAL", "x64sc", true, true, "pal"),
                new SettingsProfileDto("c64ntsc", "C64 NTSC", "x64sc", false, true, "ntsc"),
            },
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        Assert.False(vm.RequiresRestart);

        // A live display change does not require restart.
        vm.SelectedRenderer = "Software";
        Assert.True(vm.IsDirty);
        Assert.False(vm.RequiresRestart);

        // A resource-mode change requires restart.
        vm.SelectedResourceMode = "Use configured paths";
        Assert.True(vm.RequiresRestart);

        // Revert to baseline, then a profile change also requires restart.
        vm.RevertSettings();
        Assert.False(vm.RequiresRestart);
        vm.SelectedProfileId = "c64ntsc";
        Assert.True(vm.RequiresRestart);

        // Apply forwards the restart flag verbatim.
        await vm.ApplySettingsAsync(restartSession: true, ct);
        Assert.True(fake.LastUpdateRequest!.RestartSession);
    }

    /// <summary>
    /// FR-XSET-003, TR-XMVVM-001. TEST-XSET-001.
    /// Use case: the operator validates the referenced resources without committing the change.
    /// Acceptance: ValidateSettingsAsync sends a ValidateSettingsResourcesRequest (with canonical
    /// ids), populates the per-resource ValidationResults, sends NO UpdateSettings, and does NOT
    /// clear the dirty flag; a subsequent edit clears the stale validation results.
    /// </summary>
    [Fact]
    public async Task ValidateSettingsAsync_PopulatesResults_SendsNoUpdate_KeepsDirty()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = CanonicalSettings(),
            CannedValidationResults = new[]
            {
                new SettingsResourceValidationDto("kernal", SettingsResourceKind.File, true, false, "ok"),
                new SettingsResourceValidationDto("basic", SettingsResourceKind.File, false, false, "missing"),
            },
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        vm.SelectedRenderer = "Software";
        Assert.True(vm.IsDirty);

        await vm.ValidateSettingsAsync(ct);

        Assert.NotNull(fake.LastValidateRequest);
        Assert.Equal("software", fake.LastValidateRequest!.Display!.Renderer); // canonical id validated
        Assert.Null(fake.LastUpdateRequest);                                   // no apply happened
        Assert.Equal(2, vm.ValidationResults.Count);
        Assert.True(vm.HasValidationResults);
        Assert.True(vm.IsDirty);                                               // validate does not clear dirty

        // Editing after validation clears the stale results.
        vm.SelectedPalette = "Amber";
        Assert.Empty(vm.ValidationResults);
        Assert.False(vm.HasValidationResults);
    }

    /// <summary>
    /// FR-XSET-004, FR-XSET-005, TR-XMVVM-001. TEST-XSET-001.
    /// Use case: the operator makes several changes then reverts to the last-applied local state.
    /// Acceptance: after dirtying host-settings fields plus the Xbox-only prefs (master volume,
    /// mute, TV-safe inset, stick deadzone), RevertSettings restores every field to the last
    /// refreshed/applied baseline, clears IsDirty and RequiresRestart, and clears validation
    /// results.
    /// </summary>
    [Fact]
    public async Task RevertSettings_RestoresBaseline_ClearsDirtyAndValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = CanonicalSettings(),
            CannedValidationResults = new[]
            {
                new SettingsResourceValidationDto("kernal", SettingsResourceKind.File, false, false, "missing"),
            },
        };
        var vm = new XboxSettingsViewModel(fake, SessionId);
        await vm.RefreshAsync(ct);

        var baselineRenderer = vm.SelectedRenderer;
        var baselineResource = vm.SelectedResourceMode;
        var baselineVolume = vm.MasterVolumePercent;
        var baselineInset = vm.TvSafeAreaInsetPercent;
        var baselineLeftDeadzone = vm.LeftStickDeadzonePercent;

        vm.SelectedRenderer = "Software";
        vm.SelectedResourceMode = "Use configured paths";
        vm.MasterVolumePercent = 42;
        vm.Muted = true;
        vm.TvSafeAreaInsetPercent = 7;
        vm.LeftStickDeadzonePercent = 12;
        await vm.ValidateSettingsAsync(ct);

        Assert.True(vm.IsDirty);
        Assert.True(vm.RequiresRestart);
        Assert.NotEmpty(vm.ValidationResults);

        vm.RevertSettings();

        Assert.Equal(baselineRenderer, vm.SelectedRenderer);
        Assert.Equal(baselineResource, vm.SelectedResourceMode);
        Assert.Equal(baselineVolume, vm.MasterVolumePercent);
        Assert.False(vm.Muted);
        Assert.Equal(baselineInset, vm.TvSafeAreaInsetPercent);
        Assert.Equal(baselineLeftDeadzone, vm.LeftStickDeadzonePercent);
        Assert.False(vm.IsDirty);
        Assert.False(vm.RequiresRestart);
        Assert.Empty(vm.ValidationResults);
    }

    /// <summary>Creates the unchanged VIC-20 settings and profile fixture before the original event handler is attached.</summary>
    /// <remarks>2026-12-12: FR-XSET-001/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static FakeXboxSettingsGateway CreateReentrantMemoryGateway()
    {
        return new FakeXboxSettingsGateway
        {
            CannedSettings = Vic20Settings("none"),
            CannedProfiles =
            [
                new SettingsProfileDto("vic20", "VIC-20 PAL", "xvic", true, true, "vic20 pal"),
                new SettingsProfileDto("vic20ntsc", "VIC-20 NTSC", "xvic", false, true, "vic20 ntsc"),
            ],
        };
    }

    /// <summary>Checks the original first-selection reentrancy budget and settings flags without moving its closure.</summary>
    /// <remarks>2026-12-12: FR-XSET-001/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="vm">Original vm value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="maxDepth">Original maxDepth value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="nullClears">Original nullClears value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalMemoryReentrancy(XboxSettingsViewModel vm, int maxDepth, int nullClears)
    {

        Assert.True(maxDepth < 12, $"TwoWay re-entrancy depth {maxDepth} suggests notify loop.");
        Assert.True(nullClears > 0, "Expected ComboBox-style null clear simulation.");
        Assert.Equal("All", vm.SelectedVic20MemoryPreset);
        Assert.True(vm.Vic20Blk0 && vm.Vic20Blk1 && vm.Vic20Blk2 && vm.Vic20Blk3 && vm.Vic20Blk5);
        Assert.True(vm.IsDirty);
        Assert.True(vm.RequiresRestart);
    }
}
