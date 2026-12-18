using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.RemoteControl.Server;
using Avalonia.RemoteControl.Server.Commands;
using Avalonia.RemoteControl.Server.Snapshots;
using Avalonia.RemoteControl.Server.Threading;
using Avalonia.Threading;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Avalonia.Views;
using Xunit;
using AvaloniaApp = ViceSharp.Avalonia.App;

namespace ViceSharp.TestHarness.Ui;

/// <summary>
/// FR: FR-UISETTINGS-001, FR: FR-VIC20-002, TEST-UISET-002.
/// RemoteControl inventory: every Settings control has a stable AutomationId
/// and is mutable when ALLOW_ACTIONS is on.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-UISETTINGS-001, FR-VIC20-002, TEST-UISET-002. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify Settings automation IDs, deny-by-default remote mutations, allowed inventory control changes and sidebar Settings-tab selection. Current effective canonical context: FR-UISETTINGS-001/ac-01, TEST-UISET-002/ac-inventory, TEST-UISET-002/ac-state-and-runtime. Scope: Headless/control-source inventory is component coverage, not the two fresh final-binary live passes or host/runtime/uIEC effect proof. Preserve the parent annotated mutation method and its full current XML exactly. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
/// <remarks>2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory. Retain only the two isolated options/action-gate Facts here; six real view/source cases and their original path values are preserved in Host.IntegrationTests. No assertion or acceptance change.</remarks>
public sealed class Vic20SettingsRemoteControlInventoryTests
{
    /// <summary>
    /// FR: FR-UISETTINGS-001, TEST-UISET-002.
    /// Use case: RemoteControl SetProperty is deny-by-default until ALLOW_ACTIONS.
    /// Acceptance: ApplyRemoteControlActionGates(false) leaves the allow-list empty.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify Settings automation IDs, deny-by-default remote mutations, allowed inventory control changes and sidebar Settings-tab selection. Current effective canonical context: FR-UISETTINGS-001/ac-01, TEST-UISET-002/ac-inventory, TEST-UISET-002/ac-state-and-runtime. Scope: Headless/control-source inventory is component coverage, not the two fresh final-binary live passes or host/runtime/uIEC effect proof. Preserve the parent annotated mutation method and its full current XML exactly. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void ApplyRemoteControlActionGates_WhenActionsOff_LeavesAllowListEmpty()
    {
        var options = new AvaloniaRemoteControlOptions();
        AvaloniaApp.ApplyRemoteControlActionGates(options, allowActions: false);
        options.AllowRemoteActions.Should().BeFalse();
        options.AllowedMutableProperties.Should().BeEmpty();
    }

    /// <summary>
    /// FR: FR-UISETTINGS-001, TEST-UISET-002.
    /// Use case: Live Settings mutations need IsChecked/SelectedItem/SelectedIndex/Value/Text.
    /// Acceptance: ApplyRemoteControlActionGates(true) allow-lists those property names.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify Settings automation IDs, deny-by-default remote mutations, allowed inventory control changes and sidebar Settings-tab selection. Current effective canonical context: FR-UISETTINGS-001/ac-01, TEST-UISET-002/ac-inventory, TEST-UISET-002/ac-state-and-runtime. Scope: Headless/control-source inventory is component coverage, not the two fresh final-binary live passes or host/runtime/uIEC effect proof. Preserve the parent annotated mutation method and its full current XML exactly. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void ApplyRemoteControlActionGates_WhenActionsOn_AllowsCheckedSelectedValueText()
    {
        var options = new AvaloniaRemoteControlOptions();
        AvaloniaApp.ApplyRemoteControlActionGates(options, allowActions: true);
        options.AllowRemoteActions.Should().BeTrue();
        options.AllowedMutableProperties.Should().Contain(nameof(CheckBox.IsChecked));
        options.AllowedMutableProperties.Should().Contain(nameof(ComboBox.SelectedIndex));
        options.AllowedMutableProperties.Should().Contain(nameof(ComboBox.SelectedItem));
        options.AllowedMutableProperties.Should().Contain(nameof(RangeBase.Value));
        options.AllowedMutableProperties.Should().Contain(nameof(TextBox.Text));
    }
}
