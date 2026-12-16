namespace ViceSharp.TestHarness.Xbox;

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ViceSharp.Protocol;
using ViceSharp.TestHarness.Xbox.Fakes;
using ViceSharp.Xbox.ViewModels;
using Xunit;

/// <summary>
/// PLAN-XBOXUWP (area XSET / XMVVM). TEST-XSET-001 off-console coverage for the
/// "pick a computer and model" selector on <see cref="XboxSettingsViewModel"/>: the
/// 10-foot Settings page exposes a Computer picker (only the implemented C64 family is
/// enabled; VIC-20 / C128 / PET / Plus4 are disabled placeholders) and a Model picker
/// (the C64 machine profiles, with the "Minimal host" pseudo-profile filtered out).
/// Selecting a model routes through the EXISTING restart-gated
/// <see cref="XboxSettingsViewModel.SelectedProfileId"/> so a model change flags a
/// session restart and is applied as the profile id. Every test drives a
/// <see cref="FakeXboxSettingsGateway"/> so the suite runs with no engine, host,
/// console, or XAML dependency (TR-MVVM-001) and uses plain <see cref="FactAttribute"/>.
/// </summary>
/// <remarks>2026-12-12, TR-MVVM-001 ac-1. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
[Trait("Category", "Xbox")]
public sealed class XboxComputerModelPickerTests
{
    private const string SessionId = "xbox-session-picker";

    /// <summary>Host-canonical settings whose stored <c>ProfileId</c> is the given model id.</summary>
    private static SessionSettingsDto SettingsWithProfile(string profileId) => new(
        profileId,
        new LimiterSettingsDto(100, true, "vice"),
        new DisplaySettingsDto("host", "vice", true, true, "2x", "visible-area", "vice-pixel-aspect"),
        new InputSettingsDto("c64:gtk3_pos", InputPort.Joystick2, false, "keyboard-joystick"),
        new AudioSettingsDto("enabled"),
        new ResourceSettingsDto("auto-detect"));

    /// <summary>
    /// Minimal host (filtered out) + C64 + VIC-20 profiles as returned by SettingsServiceHost.
    /// </summary>
    private static SettingsProfileDto[] SeededProfiles() => new[]
    {
        new SettingsProfileDto("minimal", "Minimal host", "minimal", false, true),
        new SettingsProfileDto("c64", "Commodore 64 PAL", "x64sc", true, true),
        new SettingsProfileDto("c64c", "Commodore 64C PAL", "x64sc", false, true),
        new SettingsProfileDto("ntsc", "Commodore 64 NTSC", "x64sc", false, true),
        new SettingsProfileDto("vic20", "Commodore VIC-20 PAL", "xvic", false, true),
        new SettingsProfileDto("vic20ntsc", "Commodore VIC-20 NTSC", "xvic", false, true),
    };

    private static XboxSettingsViewModel BuildSeededVm(FakeXboxSettingsGateway fake) =>
        new(fake, SessionId);

    /// <summary>
    /// TEST-XSET-001. Use case: Model picker lists the active computer family's profiles
    /// (C64 when profile is c64) and never the "Minimal host" pseudo-profile.
    /// Acceptance: after refresh on c64, Models is the three x64sc entries; no minimal.
    /// </summary>
    [Fact]
    public async Task Models_ExcludesMinimalHost_ListsC64Profiles()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);

        await vm.RefreshAsync(ct);

        Assert.Equal(3, vm.Models.Count);
        Assert.All(vm.Models, m => Assert.Equal("x64sc", m.Machine));
        Assert.DoesNotContain(vm.Models, m => global::System.String.Equals(m.Machine, "minimal", global::System.StringComparison.Ordinal));
        Assert.Equal(new[] { "c64", "c64c", "ntsc" }, vm.Models.Select(m => m.Id).ToArray());
    }

    /// <summary>
    /// Iteration 2: selecting VIC-20 computer surfaces VIC-20 PAL/NTSC models.
    /// </summary>
    [Fact]
    public async Task Models_WhenVic20Selected_ListsVic20Variants()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        var vicFamily = Assert.Single(vm.Computers, c => global::System.String.Equals(c.FamilyId, "xvic", global::System.StringComparison.Ordinal));
        vm.SelectedComputer = vicFamily;

        Assert.Equal("vic20", vm.SelectedProfileId);
        Assert.Equal(2, vm.Models.Count);
        Assert.All(vm.Models, m => Assert.Equal("xvic", m.Machine));
        Assert.Equal(new[] { "vic20", "vic20ntsc" }, vm.Models.Select(m => m.Id).ToArray());
    }

    /// <summary>
    /// SSOT: ConcurrentDictionary built once from host Profiles; observable Models is
    /// the dict entry for the selected computer. PAL/NTSC keeps the same IList instance
    /// and does not raise Models PropertyChanged; computer switch publishes the other key.
    /// </summary>
    [Fact]
    public async Task Models_ObservableList_IsDictEntryForSelectedComputer()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("vic20"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        var modelsChanged = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (global::System.String.Equals(e.PropertyName, nameof(XboxSettingsViewModel.Models), global::System.StringComparison.Ordinal))
                modelsChanged++;
        };

        var vicList = vm.Models;
        Assert.Equal(2, vicList.Count);
        Assert.IsAssignableFrom<System.Collections.Generic.IList<SettingsProfileDto>>(vicList);

        modelsChanged = 0;
        vm.SelectedProfileId = "vic20ntsc";
        Assert.Same(vicList, vm.Models);
        Assert.Equal(0, modelsChanged);

        vm.SelectedProfileId = "vic20";
        Assert.Same(vicList, vm.Models);
        Assert.Equal(0, modelsChanged);

        vm.SelectedComputer = vm.Computers.Single(c => global::System.String.Equals(c.FamilyId, "x64sc", global::System.StringComparison.Ordinal));
        Assert.NotSame(vicList, vm.Models);
        Assert.Equal(1, modelsChanged);
        Assert.All(vm.Models, m => Assert.Equal("x64sc", m.Machine));
    }

    /// <summary>
    /// TEST-XSET-001. Use case: the Computer picker offers the implemented C64 plus disabled
    /// placeholders for the not-yet-ported machines.
    /// Acceptance: Computers contains "Commodore 64" (x64sc) and "VIC-20" (xvic)
    /// with IsAvailable true; C128 / PET / Plus4 remain disabled placeholders.
    /// </summary>
    [Fact]
    public void Computers_ListsC64EnabledPlusDisabledPlaceholders()
    {
        var vm = new XboxSettingsViewModel(new FakeXboxSettingsGateway(), SessionId);

        var c64 = Assert.Single(vm.Computers, c => global::System.String.Equals(c.FamilyId, "x64sc", global::System.StringComparison.Ordinal));
        Assert.Equal("Commodore 64", c64.DisplayName);
        Assert.True(c64.IsAvailable);

        var vic = Assert.Single(vm.Computers, c => global::System.String.Equals(c.FamilyId, "xvic", global::System.StringComparison.Ordinal));
        Assert.Equal("VIC-20", vic.DisplayName);
        Assert.True(vic.IsAvailable);

        Assert.All(
            vm.Computers.Where(c => c.FamilyId is not ("x64sc" or "xvic")),
            c => Assert.False(c.IsAvailable));

        Assert.Contains(vm.Computers, c => global::System.String.Equals(c.FamilyId, "x128", global::System.StringComparison.Ordinal));
        Assert.Contains(vm.Computers, c => global::System.String.Equals(c.FamilyId, "xpet", global::System.StringComparison.Ordinal));
        Assert.Contains(vm.Computers, c => global::System.String.Equals(c.FamilyId, "xplus4", global::System.StringComparison.Ordinal));
    }

    /// <summary>
    /// TEST-XSET-001. Use case: the Model combo reflects the currently selected profile id.
    /// Acceptance: after refresh (current "c64") SelectedModel.Id is "c64"; setting
    /// SelectedProfileId to "c64c" re-resolves SelectedModel to the "c64c" entry.
    /// </summary>
    [Fact]
    public async Task SelectedModel_ReflectsSelectedProfileId()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        Assert.NotNull(vm.SelectedModel);
        Assert.Equal("c64", vm.SelectedModel!.Id);

        vm.SelectedProfileId = "c64c";
        Assert.Equal("c64c", vm.SelectedModel!.Id);
    }

    /// <summary>
    /// TEST-XSET-001. Use case: choosing a different model in the picker maps to the profile
    /// id and flags the required session restart.
    /// Acceptance: setting SelectedModel to the "c64c" DTO sets SelectedProfileId to "c64c"
    /// and turns IsDirty and RequiresRestart true (restart gating is the existing
    /// profile-change behavior).
    /// </summary>
    [Fact]
    public async Task SetSelectedModel_MapsToProfileId_AndFlagsRestart()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        var c64c = vm.Models.Single(m => global::System.String.Equals(m.Id, "c64c", global::System.StringComparison.Ordinal));
        vm.SelectedModel = c64c;

        Assert.Equal("c64c", vm.SelectedProfileId);
        Assert.True(vm.IsDirty);
        Assert.True(vm.RequiresRestart);
    }

    /// <summary>
    /// TEST-XSET-001. Use case: applying after a model change sends the new profile id and
    /// requests the session rebuild.
    /// Acceptance: after selecting "c64c" and applying with restartSession==RequiresRestart,
    /// the recorded UpdateSettingsRequest carries ProfileId "c64c" and RestartSession true.
    /// </summary>
    [Fact]
    public async Task Apply_AfterModelChange_SendsProfileId_AndRestartTrue()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        vm.SelectedModel = vm.Models.Single(m => global::System.String.Equals(m.Id, "c64c", global::System.StringComparison.Ordinal));
        Assert.True(vm.RequiresRestart);

        await vm.ApplySettingsAsync(restartSession: vm.RequiresRestart, ct);

        Assert.NotNull(fake.LastUpdateRequest);
        Assert.Equal("c64c", fake.LastUpdateRequest!.ProfileId);
        Assert.True(fake.LastUpdateRequest.RestartSession);
    }

    /// <summary>
    /// Regression: VIC-20 PAL -&gt; NTSC Apply restarts the host then AdoptSettings rebinds
    /// SelectedProfileId/SelectedModel. WinUI ComboBox TwoWay write-back plus Models list
    /// rebuild caused STATUS_STACK_OVERFLOW (operator 2026-08-07).
    /// Acceptance: simulated ComboBox echo stays shallow; apply adopts vic20ntsc.
    /// </summary>
    [Fact]
    public async Task Vic20PalToNtsc_Apply_SurvivesTwoWayModelPickerReentrancy()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("vic20"),
            CannedProfiles = SeededProfiles(),
            UpdateResponseOverride = SettingsWithProfile("vic20ntsc"),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);
        Assert.Equal("vic20", vm.SelectedProfileId);

        var depth = 0;
        var maxDepth = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not (
                nameof(XboxSettingsViewModel.SelectedProfileId)
                or nameof(XboxSettingsViewModel.SelectedModel)
                or nameof(XboxSettingsViewModel.SelectedComputer)
                or nameof(XboxSettingsViewModel.Models)
                or nameof(XboxSettingsViewModel.IsVic20Selected)))
            {
                return;
            }

            depth++;
            maxDepth = Math.Max(maxDepth, depth);
            try
            {
                // Mirror WinUI: intermediate null clear + write-back of current selection.
                vm.SelectedModel = null;
                vm.SelectedComputer = null;
                vm.SelectedModel = vm.SelectedModel;
                vm.SelectedComputer = vm.SelectedComputer;
                vm.SelectedProfileId = vm.SelectedProfileId;
            }
            finally
            {
                depth--;
            }
        };

        vm.SelectedModel = vm.Models.Single(m => global::System.String.Equals(m.Id, "vic20ntsc", global::System.StringComparison.Ordinal));
        Assert.Equal("vic20ntsc", vm.SelectedProfileId);
        Assert.True(vm.RequiresRestart);
        Assert.True(maxDepth < 12, $"Select NTSC re-entrancy depth {maxDepth}");

        maxDepth = 0;
        await vm.ApplySettingsAsync(restartSession: true, ct);
        Assert.True(maxDepth < 12, $"Apply adopt re-entrancy depth {maxDepth}");
        Assert.Equal("vic20ntsc", vm.SelectedProfileId);
        Assert.Equal("vic20ntsc", vm.SelectedModel?.Id);
        Assert.False(vm.IsDirty);
    }

    /// <summary>
    /// TEST-XSET-001. Use case: the model setter must not strand the session on a bad choice.
    /// Acceptance: setting SelectedModel to null leaves SelectedProfileId unchanged and does
    /// not dirty the ViewModel; setting it to a DTO whose Id is not among Models is ignored
    /// (no profile change, no dirty flip).
    /// </summary>
    [Fact]
    public async Task SetSelectedModel_NullOrUnknown_IsGuarded()
    {
        var ct = TestContext.Current.CancellationToken;
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        await vm.RefreshAsync(ct);

        Assert.Equal("c64", vm.SelectedProfileId);
        Assert.False(vm.IsDirty);

        vm.SelectedModel = null;
        Assert.Equal("c64", vm.SelectedProfileId);
        Assert.False(vm.IsDirty);

        var unknown = new SettingsProfileDto("does-not-exist", "Ghost", "x64sc", false, true);
        vm.SelectedModel = unknown;
        Assert.Equal("c64", vm.SelectedProfileId);
        Assert.False(vm.IsDirty);
    }

    /// <summary>
    /// FEAT-XROMPICK-001. Use case: Settings model picker surfaces ROM readiness so the
    /// player knows a model will boot-block before they restart.
    /// Acceptance: empty C64 dir reports not provisioned; complete synthetic set reports
    /// ready; Ultimax profile id maps to kernal-optional; unconfigured evaluator shows
    /// the open-ROM-page guidance.
    /// </summary>
    [Fact]
    public void SelectedModelRomStatus_ReflectsProvisionEvaluator()
    {
        var fake = new FakeXboxSettingsGateway
        {
            CannedSettings = SettingsWithProfile("c64"),
            CannedProfiles = SeededProfiles(),
        };
        var vm = BuildSeededVm(fake);
        Assert.Contains("not configured", vm.SelectedModelRomStatus, StringComparison.OrdinalIgnoreCase);

        var empty = Path.Combine(Path.GetTempPath(), "vicesharp-rom-status-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(empty);
        try
        {
            var evaluator = new RomProvisionEvaluator(RomProvisionTestData.Catalog);
            vm.ConfigureRomReadiness(evaluator, empty);
            Assert.Contains("not provisioned", vm.SelectedModelRomStatus, StringComparison.OrdinalIgnoreCase);

            RomProvisionTestData.WriteValidSet(empty);
            vm.ConfigureRomReadiness(evaluator, empty);
            Assert.Contains("ready", vm.SelectedModelRomStatus, StringComparison.OrdinalIgnoreCase);

            Assert.Equal(RomProfile.Ultimax, XboxSettingsViewModel.ResolveRomProfile("c64-ultimax"));
            Assert.Equal(RomProfile.Standard, XboxSettingsViewModel.ResolveRomProfile("c64"));
        }
        finally
        {
            try { Directory.Delete(empty, recursive: true); } catch { /* best effort */ }
        }
    }
}
