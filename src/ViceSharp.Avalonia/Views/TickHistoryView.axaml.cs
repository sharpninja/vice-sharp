using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using ViceSharp.Avalonia.ViewModels;

namespace ViceSharp.Avalonia.Views;

/// <summary>
/// FR-TICKHIST-001: the "last 100 ticks" history panel as a reusable AXAML UserControl
/// bound to <see cref="TickHistoryViewModel"/>. Refresh reloads the tick list; selecting a
/// tick while paused opens the debug screen (registers + reconstructed memory dump).
/// </summary>
public partial class TickHistoryView : UserControl
{
    public TickHistoryView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private TickHistoryViewModel? ViewModel => DataContext as TickHistoryViewModel;

    /// <summary>2026-11-27: observe refresh failures at the history panel.</summary>
    private void OnRefresh(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            _ = vm.RunOwnedHistoryAsync("tick-history-refresh", () => vm.RefreshAsync());
    }

    private void OnBack(object? sender, RoutedEventArgs e)
        => ViewModel?.CloseDebug();

    /// <summary>2026-11-27: observe inspection failures at the history panel.</summary>
    private void OnTickSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (ViewModel is { } vm && e.AddedItems.Count > 0 && e.AddedItems[0] is TickRowViewModel tick)
            _ = vm.RunOwnedHistoryAsync("tick-history-inspect", () => vm.InspectAsync(tick));
    }

    private void OnSearch(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm)
            return;

        vm.SearchMemory();
        if (vm.MatchLineIndex >= 0 && this.FindControl<ListBox>("MemoryDumpList") is { } list)
            list.ScrollIntoView(vm.MatchLineIndex);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnSearch(sender, e);
            e.Handled = true;
        }
    }

    /// <summary>2026-11-27: observe the First navigation action at the history panel.</summary>
    private void OnNavFirst(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            _ = vm.RunOwnedHistoryAsync("tick-history-inspect", () => vm.NavigateFirstAsync());
    }

    /// <summary>2026-11-27: observe the Previous navigation action at the history panel.</summary>
    private void OnNavPrevious(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            _ = vm.RunOwnedHistoryAsync("tick-history-inspect", () => vm.NavigatePreviousAsync());
    }

    /// <summary>2026-11-27: observe the Next navigation action at the history panel.</summary>
    private void OnNavNext(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            _ = vm.RunOwnedHistoryAsync("tick-history-inspect", () => vm.NavigateNextAsync());
    }

    /// <summary>2026-11-27: observe the Last navigation action at the history panel.</summary>
    private void OnNavLast(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
            _ = vm.RunOwnedHistoryAsync("tick-history-inspect", () => vm.NavigateLastAsync());
    }
}
