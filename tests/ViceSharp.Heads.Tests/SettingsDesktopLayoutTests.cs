using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ViceSharp.Avalonia;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Avalonia.Views;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(ViceSharp.Heads.Tests.DesktopContractApp))]

namespace ViceSharp.Heads.Tests;

/// <summary>FR-UISETTINGS-001 and FR-SIDEBARUI-001 settings layout checks.</summary>
public sealed class SettingsDesktopLayoutTests
{
    /// <summary>Checks that a scrollable settings body leaves the action row reachable at desktop sidebar widths.</summary>
    [AvaloniaTheory]
    [InlineData(320)]
    [InlineData(620)]
    public void SettingsActionsStayVisibleAndAdvancedMachineOptionsCanExpand(int width)
    {
        var model = new AttachPanelViewModel(new DisconnectedHostProtocolClient());
        var view = new SettingsView { DataContext = model };
        var window = new Window { Width = width, Height = 420, Content = view };
        window.Show();
        try
        {
            var layout = Assert.IsType<DockPanel>(view.Content);
            var footer = Assert.IsType<WrapPanel>(layout.Children[0]);
            var scroll = Assert.IsType<ScrollViewer>(layout.Children[1]);
            var restart = Assert.Single(footer.Children.OfType<Button>(),
                button => string.Equals(AutomationProperties.GetAutomationId(button), "Settings.ApplyRestart", StringComparison.Ordinal));
            Assert.True(footer.Bounds.Bottom <= layout.Bounds.Height);
            Assert.True(restart.Bounds.Right <= footer.Bounds.Width);
            Assert.True(scroll.Extent.Height > scroll.Viewport.Height);

            var memory = Assert.Single(view.GetVisualDescendants().OfType<Expander>(),
                group => Equals(group.Header, "VIC-20 memory"));
            Assert.False(memory.IsVisible);
            model.SelectedMachineProfile = Assert.Single(model.MachineProfiles, profile => string.Equals(profile.Id, "vic20", StringComparison.Ordinal));
            Dispatcher.UIThread.RunJobs();
            Assert.True(memory.IsVisible);
            Assert.True(memory.IsExpanded);
            memory.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            memory.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(memory.GetVisualDescendants().OfType<ToggleSwitch>(),
                control => string.Equals(AutomationProperties.GetAutomationId(control), "Settings.Vic20Blk0", StringComparison.Ordinal));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Checks that the Settings tab fills the content area and another tab restores the emulator display.</summary>
    [AvaloniaFact]
    public void SelectingSettingsFillsContentAreaUntilLeavingTheTab()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.SettingsLayout", Guid.NewGuid().ToString("N"));
        var window = new MainWindow(new SessionPersistence(scratch), new DisconnectedHostProtocolClient());
        var model = Assert.IsType<AttachPanelViewModel>(window.DataContext);
        var video = Assert.IsType<ContentControl>(window.FindControl<ContentControl>("PART_VideoHost"));
        var sidebar = Assert.IsType<ContentControl>(window.FindControl<ContentControl>("PART_SidebarHost"));
        model.IsPaneOpen = true;
        Assert.True(video.IsVisible);

        model.ShowSettings();
        Assert.True(sidebar.IsVisible);
        Assert.False(video.IsVisible);

        model.ShowPeripherals();
        Assert.True(sidebar.IsVisible);
        Assert.True(video.IsVisible);
    }
}
