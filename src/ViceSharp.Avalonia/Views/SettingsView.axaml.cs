using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using ViceSharp.Avalonia.ViewModels;
// FlashCartBuilderView in same namespace

namespace ViceSharp.Avalonia.Views;

/// <summary>
/// FR-UISETTINGS-001: the settings panel as a reusable AXAML UserControl bound
/// to <see cref="AttachPanelViewModel"/>. Action buttons route to the view-model
/// (the host-backed apply/validate/revert pipeline).
/// </summary>
/// <remarks>2026-12-12, FR-UISETTINGS-001/ac-01: make the existing modal-builder continuation's UI context capture explicit.</remarks>
public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private AttachPanelViewModel? ViewModel => DataContext as AttachPanelViewModel;

    private void OnValidate(object? sender, RoutedEventArgs e)
        => RunSettingsOperation("settings-validate", static model => model.ValidateSettingsAsync());

    private void OnApply(object? sender, RoutedEventArgs e)
        => RunSettingsOperation("settings-apply", static model => model.ApplySettingsAsync(restartRequired: false));

    private void OnRevert(object? sender, RoutedEventArgs e)
        => ViewModel?.RevertSettings();

    private void OnApplyRestart(object? sender, RoutedEventArgs e)
        => RunSettingsOperation("settings-apply-restart", static model => model.ApplySettingsAsync(restartRequired: true));

    // Warp is a live control like Alt+W: the ToggleButton two-way binding has
    // already flipped IsWarpMode when Click fires; push it to the host now.
    private void OnWarpToggled(object? sender, RoutedEventArgs e)
        => RunSettingsOperation("settings-warp", static model => model.ApplySettingsAsync(restartRequired: false));

    private void OnCycleSpeed(object? sender, RoutedEventArgs e)
        => RunSettingsOperation("settings-cycle-speed", static model => model.CycleSpeedAsync());

    /// <summary>2026-11-28: TR-APP-EXCEPTION-001/observe-on-owner sends each asynchronous Settings command through its owner.</summary>
    private void RunSettingsOperation(string boundary, Func<AttachPanelViewModel, Task> operation)
    {
        if (ViewModel is { } model)
            _ = model.RunOwnedSettingsAsync(boundary, () => operation(model));
    }

    private async void OnOpenFlashCartBuilder(object? sender, RoutedEventArgs e)
    {
        var builder = new FlashCartBuilderView();
        var window = new Window
        {
            Title = "Flash cart image builder",
            Width = 560,
            Height = 520,
            Content = builder,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        builder.CloseRequested += (_, _) => window.Close();
        var owner = TopLevel.GetTopLevel(this) as Window;
        if (owner is not null)
            // 2026-12-12, FR-UISETTINGS-001/ac-01: explicitly retain UI context capture.
            await window.ShowDialog(owner).ConfigureAwait(true);
        else
            window.Show();
    }
}
