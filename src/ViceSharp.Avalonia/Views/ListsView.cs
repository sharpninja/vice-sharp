using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ViceSharp.Abstractions;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Avalonia.Views;

/// <summary>
/// Desktop Lists tab: auto-connect via shared host, Recents + server collections, List/Grid members,
/// Attach / Attach+play (cache-aware).
/// </summary>
public sealed class ListsView : UserControl
{
    private readonly RomMLibraryViewModel _host;
    private readonly ListBox _collectionsList;
    private readonly ListBox _membersList;
    private readonly ItemsControl _membersGrid;
    private readonly ScrollViewer _membersGridScroll;
    private readonly TextBox _newName;
    private readonly TextBlock _status;
    private readonly TextBlock _selected;
    private readonly Button _attach;
    private readonly Button _attachPlay;
    private readonly Button _listMode;
    private readonly Button _gridMode;
    private bool _grid;
    private Task _selectionTask = Task.CompletedTask;

    /// <summary>Constructs the existing desktop view and wires its controls in their established order.</summary>
    /// <param name="host">The shared RomM host view model.</param>
    /// <exception cref="ArgumentNullException">The host view model is null.</exception>
    /// <remarks>2026-12-12, FR-ROMM-AVUI-001 ac-04 (AC-AUI-04): Explicitly preserve UI await capture and ordinal string equality; retain readonly initialization and shared closure cells. TR-APP-EXCEPTION-001/observe-on-owner covers initialization and detached rail tasks.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "FR-ROMM-AVUI-001 ac-04 (AC-AUI-04): Preserve cold UI composition, constructor-only readonly initialization, ordered event registration and shared closure cells.")]
    public ListsView(RomMLibraryViewModel host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        DataContext = host;

        _collectionsList = new ListBox
        {
            Width = 220,
            ItemTemplate = new FuncDataTemplate<LibraryCollection>((collection, _) => new TextBlock
            {
                Text = collection is null
                    ? string.Empty
                    : $"{collection.Name}  ({collection.Count}){(collection.ReadOnly ? "  ·  ro" : string.Empty)}",
            }),
        };
        _collectionsList.SelectionChanged += (_, _) => _selectionTask = LoadSelectedCollectionAsync();

        _membersList = new ListBox
        {
            Name = "RomMListMembers",
            ItemTemplate = new FuncDataTemplate<RomTile>((tile, _) => new StackPanel
            {
                Spacing = 2,
                Children =
                {
                    new TextBlock { Text = tile?.Name ?? string.Empty, FontWeight = FontWeight.SemiBold },
                    new TextBlock
                    {
                        Text = tile?.FileName ?? string.Empty,
                        FontSize = 11,
                        Foreground = new SolidColorBrush(Color.FromRgb(150, 156, 168)),
                    },
                },
            }),
        };
        _membersList.SelectionChanged += (_, _) =>
        {
            _host.SelectedListTile = _membersList.SelectedItem as RomTile;
            UpdateSelectionChrome();
        };
        _membersList.DoubleTapped += async (_, e) =>
        {
            if (e.Source is not Visual source
                || source.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault() is not { } item
                || _membersList.IndexFromContainer(item) < 0 || item.Content is not RomTile tile)
                return;

            await ActivateRecentAsync(tile, e).ConfigureAwait(true);
        };

        _membersGrid = new ItemsControl
        {
            ItemsPanel = new FuncTemplate<Panel?>(() => new WrapPanel()),
            ItemTemplate = new FuncDataTemplate<RomTile>((tile, _) =>
            {
                var border = new Border
                {
                    Width = 140,
                    Height = 150,
                    Margin = new Thickness(6),
                    Background = new SolidColorBrush(Color.FromRgb(26, 30, 36)),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8),
                    Child = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock
                            {
                                Text = tile?.Name ?? string.Empty,
                                FontWeight = FontWeight.SemiBold,
                                TextWrapping = TextWrapping.Wrap,
                                MaxHeight = 80,
                            },
                            new TextBlock
                            {
                                Text = tile?.FileName ?? string.Empty,
                                FontSize = 10,
                                Foreground = new SolidColorBrush(Color.FromRgb(150, 156, 168)),
                                TextTrimming = TextTrimming.CharacterEllipsis,
                            },
                        },
                    },
                };
                border.PointerPressed += (_, _) =>
                {
                    _host.SelectedListTile = tile;
                    UpdateSelectionChrome();
                };
                border.DoubleTapped += async (_, e) =>
                {
                    if (tile is not null)
                        await ActivateRecentAsync(tile, e).ConfigureAwait(true);
                };
                return border;
            }),
        };
        _membersGridScroll = new ScrollViewer
        {
            Content = _membersGrid,
            IsVisible = false,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };

        _listMode = new Button { Content = "List" };
        _listMode.Click += (_, _) => SetGrid(false);
        _gridMode = new Button { Content = "Grid" };
        _gridMode.Click += (_, _) => SetGrid(true);

        _attach = new Button { Content = "Attach", IsEnabled = false };
        _attach.Click += async (_, _) => await AttachSelectionAsync(autostart: false).ConfigureAwait(true);
        _attachPlay = new Button { Content = "Attach + play", IsEnabled = false };
        _attachPlay.Click += async (_, _) => await AttachSelectionAsync(autostart: true).ConfigureAwait(true);

        _newName = new TextBox { PlaceholderText = "New list name", MinWidth = 140 };
        var create = new Button { Content = "Create" };
        create.Click += async (_, _) =>
        {
            if (_host.Collections is not null && !string.IsNullOrWhiteSpace(_newName.Text))
            {
                await _host.Collections.CreateAsync(_newName.Text!.Trim()).ConfigureAwait(true);
                _newName.Text = string.Empty;
                await RefreshRailAsync().ConfigureAwait(true);
            }
        };
        var refresh = new Button { Content = "Refresh" };
        refresh.Click += async (_, _) =>
        {
            if (_host.Collections is not null)
            {
                await _host.Collections.RefreshAsync().ConfigureAwait(true);
            }

            await RefreshRailAsync().ConfigureAwait(true);
        };
        var delete = new Button { Content = "Delete" };
        delete.Click += async (_, _) =>
        {
            if (_collectionsList.SelectedItem is LibraryCollection { ReadOnly: false, Id: not -1 } selected
                && _host.Collections?.SelectedCollection?.Id == selected.Id)
            {
                await _host.Collections.DeleteAsync(selected.Id).ConfigureAwait(true);
                await RefreshRailAsync().ConfigureAwait(true);
            }
        };

        _selected = new TextBlock { Text = "No game selected", FontSize = 12 };
        _status = new TextBlock
        {
            Name = "RomMLaunchStatus",
            Text = _host.Status,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(176, 184, 196)),
            TextWrapping = TextWrapping.Wrap,
        };

        var viewRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { _listMode, _gridMode, _attach, _attachPlay },
        };
        var manageRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { _newName, create, refresh, delete },
        };

        var membersHost = new Grid();
        membersHost.Children.Add(_membersList);
        membersHost.Children.Add(_membersGridScroll);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("230,*") };
        var left = new Border { Margin = new Thickness(0, 0, 8, 0), Child = _collectionsList };
        var right = new Border { Child = membersHost };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        body.Children.Add(left);
        body.Children.Add(right);

        var top = new StackPanel { Spacing = 8, Children = { viewRow, manageRow, _selected, _status } };
        DockPanel.SetDock(top, Dock.Top);

        var root = new DockPanel { Margin = new Thickness(10) };
        root.Children.Add(top);
        root.Children.Add(body);
        Content = root;

        _host.PropertyChanged += OnHostChanged;
        SetGrid(false);
        _ = RunOwnedRailTaskAsync("lists-initialize", InitAsync, message => _status.Text = message,
            AppExceptionBoundary.Process);
    }

    /// <summary>2026-12-18: Route FR-ROMM-LAUNCH-001/recents-double-click-feedback through the Lists attach-and-play action.</summary>
    private async Task ActivateRecentAsync(RomTile tile, RoutedEventArgs e)
    {
        if (_collectionsList.SelectedItem is not LibraryCollection { Id: -1 } || !tile.Launchable)
            return;

        e.Handled = true;
        _host.SelectedListTile = tile;
        await AttachSelectionAsync(autostart: true).ConfigureAwait(true);
    }

    /// <summary>2026-12-18: Keep the launch outcome visible while refreshing the rail after successful attachment.</summary>
    private async Task AttachSelectionAsync(bool autostart)
    {
        var outcome = await _host.AttachListSelectionAsync(autostart).ConfigureAwait(true);
        if (outcome.Success)
        {
            await RunOwnedRailTaskAsync("lists-launch-refresh", async () =>
            {
                await RefreshRailAsync().ConfigureAwait(true);
                if (!_host.IsLaunching)
                    _status.Text = outcome.Message;
            }, message => _status.Text = $"{outcome.Message} {message}", AppExceptionBoundary.Process).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// 2026-11-26: TR-APP-EXCEPTION-001/observe-on-owner and
    /// FR-APP-EXCEPTION-002/recover-safe. Observe a detached rail task. Preserve
    /// the existing view and report the failed operation without retrying it.
    /// </summary>
    internal static Task RunOwnedRailTaskAsync(string boundary, Func<Task> operation,
        Action<string> showStatus, AppExceptionBoundary reporter) =>
        reporter.ObserveStoppedAsync(boundary, operation, fault => showStatus($"List operation failed: {fault.Message}"));

    private async Task InitAsync()
    {
        await _host.TryAutoConnectAsync().ConfigureAwait(true);
        await RefreshRailAsync().ConfigureAwait(true);
    }

    private bool _refreshingRail;

    /// <summary>
    /// FR-ROMM-AVUI-001 AC-AUI-04: navigates through the visible rail, the single authority
    /// for collection selection. A missing or removed collection cannot become a delete target.
    /// </summary>
    public async Task SelectCollectionAsync(int collectionId)
    {
        await RefreshRailAsync().ConfigureAwait(true);
        var target = _collectionsList.Items.OfType<LibraryCollection>().FirstOrDefault(c => c.Id == collectionId);
        if (ReferenceEquals(_collectionsList.SelectedItem, target))
            _selectionTask = LoadSelectedCollectionAsync();
        else
            _collectionsList.SelectedItem = target;
        await _selectionTask.ConfigureAwait(true);
    }

    private async Task LoadSelectedCollectionAsync()
    {
        var selected = _collectionsList.SelectedItem as LibraryCollection;
        if (_host.Collections is { } collections)
            collections.SelectedCollection = selected is { Id: not -1 } ? selected : null;
        try
        {
            await _host.LoadListMembersAsync(selected).ConfigureAwait(true);
            BindMembers();
        }
        catch (Exception ex) { _status.Text = $"List operation failed: {ex.Message}"; }
    }

    private async Task RefreshRailAsync()
    {
        // GetListsRailAsync assigns RecentGames (new list instance every load). Listening for
        // RecentGames and calling RefreshRailAsync re-entered until stack overflow on startup.
        if (_refreshingRail)
        {
            return;
        }

        _refreshingRail = true;
        try
        {
            int? selectedId = (_collectionsList.SelectedItem as LibraryCollection)?.Id;
            _collectionsList.ItemsSource = await _host.GetListsRailAsync().ConfigureAwait(true);
            if (selectedId is not null)
                _collectionsList.SelectedItem = _collectionsList.Items.OfType<LibraryCollection>().FirstOrDefault(c => c.Id == selectedId);
            BindMembers();
            UpdateSelectionChrome();
            _status.Text = _host.Status;
        }
        finally
        {
            _refreshingRail = false;
        }
    }

    private void BindMembers()
    {
        _membersList.ItemsSource = _host.ListMemberTiles;
        _membersGrid.ItemsSource = _host.ListMemberTiles;
    }

    private void SetGrid(bool grid)
    {
        _grid = grid;
        _membersList.IsVisible = !grid;
        _membersGridScroll.IsVisible = grid;
        _listMode.Opacity = grid ? 0.55 : 1;
        _gridMode.Opacity = grid ? 1 : 0.55;
    }

    private void UpdateSelectionChrome()
    {
        RomTile? tile = _host.SelectedListTile;
        _selected.Text = tile is null
            ? "No game selected"
            : tile.Launchable
                ? $"Selected  {tile.Name} · {tile.FileName}"
                : $"Selected  {tile.Name} (not launchable)";
        bool can = !_host.IsLaunching && tile?.Launchable == true;
        _attach.IsEnabled = can;
        _attachPlay.IsEnabled = can;
    }

    /// <summary>2026-11-26: marshal host changes and observe detached rail refreshes at their owner.</summary>
    private void OnHostChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Do not react to RecentGames: GetListsRailAsync sets it, and that would re-enter
        // RefreshRailAsync forever (APPCRASH 0xc00000fd on startup when ListsView constructs).
        // Marshal to UI: Status/tiles can change after attach downloads on a worker thread.
        void apply()
        {
            if (e.PropertyName is nameof(RomMLibraryViewModel.Collections)
                or nameof(RomMLibraryViewModel.IsConnected))
            {
                _ = RunOwnedRailTaskAsync("lists-refresh", RefreshRailAsync, message => _status.Text = message,
                    AppExceptionBoundary.Process);
            }
            else if (string.Equals(e.PropertyName, nameof(RomMLibraryViewModel.ListMemberTiles), global::System.StringComparison.Ordinal))
            {
                BindMembers();
            }
            else if (string.Equals(e.PropertyName, nameof(RomMLibraryViewModel.Status), global::System.StringComparison.Ordinal))
            {
                _status.Text = _host.Status;
            }
            else if (e.PropertyName is nameof(RomMLibraryViewModel.SelectedListTile) or nameof(RomMLibraryViewModel.IsLaunching))
            {
                UpdateSelectionChrome();
            }
        }

        if (Dispatcher.UIThread.CheckAccess())
            apply();
        else
            Dispatcher.UIThread.Post(apply);
    }
}
