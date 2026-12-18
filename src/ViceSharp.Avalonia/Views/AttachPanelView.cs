using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.Views;

public sealed class AttachPanelView : UserControl
{
    private static readonly Thickness PanelPadding = new(10);
    private static readonly Thickness SlotPadding = new(8);
    private static readonly IBrush SlotBorderBrush = new SolidColorBrush(Color.FromRgb(74, 78, 86));

    private readonly RomMLibraryViewModel? _library;

    public AttachPanelView(AttachPanelViewModel viewModel, RomMLibraryViewModel? library = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        _library = library;
        DataContext = viewModel;
        Content = BuildContent();
    }

    public AttachPanelViewModel ViewModel { get; }

    /// <summary>
    /// PropertyChanged may fire off the UI thread after host gRPC (ConfigureAwait(false)).
    /// Touching Avalonia controls from that thread crashes with VerifyAccess.
    /// </summary>
    private static void RunOnUi(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
            action();
        else
            Dispatcher.UIThread.Post(action);
    }

    /// <summary>Media file picker; forwarded to the view-model so the reusable
    /// <see cref="PeripheralCardView"/> can request an attach (FR-UIPERIPHERAL-001).</summary>
    public Func<AttachSlotViewModel, Task<string?>>? PickFileAsync
    {
        get => ViewModel.FilePicker;
        set => ViewModel.FilePicker = value;
    }

    public Func<Task<string?>>? PickKeyboardMapFileAsync { get; set; }

    public Action? PopOutMonitorRequested { get; set; }

    /// <summary>Compose the existing sidebar while retaining all captured controls and callbacks in this method.</summary>
    /// <returns>The original sidebar root with its unchanged tabs and event subscriptions.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Compose the existing sidebar while retaining all captured controls and callbacks in this method.</remarks>
    private Control BuildContent()
    {
        var root = CreateRootPanel();

        var header = new StackPanel
        {
            Margin = PanelPadding,
            Spacing = 8
        };

        header.Children.Add(new TextBlock
        {
            Text = "Attach",
            FontSize = 18,
            FontWeight = FontWeight.SemiBold
        });

        // Dock side is now controlled by the shell's single side-toggle button
        // (FR-UIFLYOUT-001); the panel no longer owns Left/Right buttons.
        var status = new TextBlock
        {
            Text = ViewModel.StatusText,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(176, 184, 196)),
            TextWrapping = TextWrapping.Wrap
        };
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (!string.Equals(args.PropertyName, nameof(AttachPanelViewModel.StatusText), StringComparison.Ordinal))
                return;
            RunOnUi(() => status.Text = ViewModel.StatusText);
        };
        header.Children.Add(status);

        // FR-SIDEBARUI-001: the sidebar stretches to fill the width the aspect-sized emulator
        // display leaves unused (MainWindow.ApplyContentLayout), so there is no in-panel
        // splitter or collapse handle; the status-bar toggle collapses the whole pane.
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        // FR-SIDEBARUI-001: real TabControl for the sidebar sections. SelectedIndex tracks the
        // SidebarTab enum order (Peripherals=0, Settings=1, Monitor=2, History=3).
        var tabs = new TabControl { Padding = new Thickness(0) };
        PopulateTabs(tabs);

        tabs.SelectedIndex = (int)ViewModel.ActiveTab;
        tabs.SelectionChanged += (_, _) =>
        {
            if (tabs.SelectedIndex >= 0)
                ViewModel.ActiveTab = (SidebarTab)tabs.SelectedIndex;
        };
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (string.Equals(args.PropertyName, nameof(AttachPanelViewModel.ActiveTab), StringComparison.Ordinal))
                RunOnUi(() => tabs.SelectedIndex = (int)ViewModel.ActiveTab);
        };

        root.Children.Add(tabs);
        return root;
    }

    /// <summary>Add the existing sidebar tabs in their original construction and insertion order.</summary>
    /// <param name="tabs">The original tab control local retained by BuildContent closures.</param>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3; FR-UIPERIPHERAL-001/ac-01. Move no callback or captured local into this helper.</remarks>
    private void PopulateTabs(TabControl tabs)
    {
        AutomationProperties.SetAutomationId(tabs, "Sidebar.Tabs");
        var peripheralsTab = new TabItem { Header = "Peripherals", Content = CreatePeripheralsPanel() };
        AutomationProperties.SetAutomationId(peripheralsTab, "Sidebar.Peripherals");
        var settingsTab = new TabItem { Header = "Settings", Content = new SettingsView { DataContext = ViewModel } };
        AutomationProperties.SetAutomationId(settingsTab, "Sidebar.Settings");
        var monitorTab = new TabItem { Header = "Monitor", Content = CreateMonitorPanel(includePopOut: true) };
        AutomationProperties.SetAutomationId(monitorTab, "Sidebar.Monitor");
        var historyTab = new TabItem { Header = "History", Content = new TickHistoryView { DataContext = ViewModel.TickHistory } };
        AutomationProperties.SetAutomationId(historyTab, "Sidebar.History");
        tabs.Items.Add(peripheralsTab);
        tabs.Items.Add(settingsTab);
        tabs.Items.Add(monitorTab);
        tabs.Items.Add(historyTab);

        // PLAN-ROMM-001: the RomM tabs (SidebarTab.Library/Lists/CsdbDiscovery == indices 4/5/6),
        // present only when the head supplied a library host view-model.
        if (_library is not null)
        {
            tabs.Items.Add(new TabItem { Header = "Library", Content = new LibraryView(_library) });
            tabs.Items.Add(new TabItem { Header = "Lists", Content = new ListsView(_library) });
            tabs.Items.Add(new TabItem { Header = "CSDb", Content = new CsdbView(_library) });
        }
    }

    /// <summary>Create the original stretching sidebar root.</summary>
    /// <returns>The same newly allocated control with its original initial property values.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Factor only control construction; keep all event closures in their original declaring method.</remarks>
    private static DockPanel CreateRootPanel()
    {
        return new DockPanel
        {
            // The sidebar stretches to fill the width the aspect-sized emulator display leaves
            // (MainWindow.ApplyContentLayout). Keep only a minimum so it stays usable when
            // narrow; NO MaxWidth, or the panel would stop short of the display and leave a gap.
            MinWidth = 210,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = new SolidColorBrush(Color.FromRgb(31, 34, 39))
        };
    }

    private Control CreatePeripheralsPanel()
    {
        var stack = new StackPanel
        {
            Margin = new Thickness(10, 0, 10, 10),
            Spacing = 8
        };

        stack.Children.Add(CreateKeyboardMapPanel());

        // FR-UIPERIPHERAL-001: every peripheral is rendered by the single
        // reusable PeripheralCardView, bound per slot via the ItemsControl.
        var cards = new ItemsControl
        {
            ItemsSource = ViewModel.Slots,
            ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Spacing = 8 }),
            ItemTemplate = new FuncDataTemplate<AttachSlotViewModel>(
                (_, _) => new PeripheralCardView { Panel = ViewModel },
                supportsRecycling: true)
        };
        stack.Children.Add(cards);

        return new ScrollViewer { Content = stack };
    }

    /// <summary>Compose the keyboard-map controls and preserve their shared selector/status closure.</summary>
    /// <returns>The original keyboard-map border and content.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Compose the keyboard-map controls and preserve their shared selector/status closure.</remarks>
    private Control CreateKeyboardMapPanel()
    {
        var panel = CreateKeyboardMapBorder();

        var stack = new StackPanel { Spacing = 7 };
        panel.Child = stack;
        stack.Children.Add(new TextBlock
        {
            Text = "Keyboard Map",
            FontSize = 14,
            FontWeight = FontWeight.SemiBold
        });

        var selector = new ComboBox
        {
            ItemsSource = ViewModel.KeyboardMaps,
            SelectedItem = ViewModel.SelectedKeyboardMap,
            MinHeight = 28,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemTemplate = new FuncDataTemplate<KeyboardMapDto>((map, _) => new TextBlock
            {
                Text = map?.DisplayName ?? string.Empty
            })
        };
        selector.SelectionChanged += (_, _) =>
        {
            if (selector.SelectedItem is KeyboardMapDto map)
                ViewModel.SelectedKeyboardMap = map;
        };
        stack.Children.Add(selector);

        var status = new TextBlock
        {
            Text = ViewModel.KeyboardMapStatus,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(176, 184, 196)),
            TextWrapping = TextWrapping.Wrap
        };
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (string.Equals(args.PropertyName, nameof(AttachPanelViewModel.KeyboardMapStatus), StringComparison.Ordinal))
                RunOnUi(() => status.Text = ViewModel.KeyboardMapStatus);
            else if (string.Equals(args.PropertyName, nameof(AttachPanelViewModel.SelectedKeyboardMap), StringComparison.Ordinal))
                RunOnUi(() => selector.SelectedItem = ViewModel.SelectedKeyboardMap);
        };
        stack.Children.Add(status);

        var custom = new Button
        {
            Content = "Custom VKM",
            Padding = new Thickness(7, 4),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            FontSize = 12
        };
        custom.Click += async (_, _) => await SelectCustomKeyboardMapAsync().ConfigureAwait(true);
        stack.Children.Add(custom);

        return panel;
    }

    /// <summary>Create the existing keyboard-map border without moving its selector or status closures.</summary>
    /// <returns>The same newly allocated control with its original initial property values.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Factor only control construction; keep all event closures in their original declaring method.</remarks>
    private static Border CreateKeyboardMapBorder()
    {
        return new Border
        {
            BorderBrush = SlotBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = SlotPadding,
            Background = new SolidColorBrush(Color.FromRgb(39, 43, 49))
        };
    }


    /// <summary>Compose the original output, command and action controls while retaining shared callback state.</summary>
    /// <param name="includePopOut">Whether to add the original pop-out button.</param>
    /// <returns>The original monitor panel with its existing command and optional pop-out handlers.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Compose the original output, command and action controls while retaining shared callback state.</remarks>
    public Control CreateMonitorPanel(bool includePopOut)
    {
        var stack = new StackPanel
        {
            Margin = new Thickness(10, 0, 10, 10),
            Spacing = 8
        };

        var output = CreateMonitorOutput();
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (!string.Equals(args.PropertyName, nameof(AttachPanelViewModel.MonitorOutput), StringComparison.Ordinal))
                return;
            RunOnUi(() =>
            {
                output.Text = ViewModel.MonitorOutput;
                output.CaretIndex = output.Text?.Length ?? 0;
            });
        };
        stack.Children.Add(output);

        var command = CreateMonitorCommand();
        command.KeyDown += async (_, args) =>
        {
            if (args.Key == Key.Enter)
            {
                ViewModel.MonitorCommand = command.Text ?? string.Empty;
                await ViewModel.ExecuteMonitorCommandAsync().ConfigureAwait(true);
                args.Handled = true;
            }
        };
        stack.Children.Add(command);

        // FR-SIDEBARUI-001: action buttons wrap when the panel is narrow.
        var buttons = new WrapPanel { Orientation = Orientation.Horizontal };
        var run = CreateMonitorRunButton();
        run.Click += async (_, _) =>
        {
            ViewModel.MonitorCommand = command.Text ?? string.Empty;
            await ViewModel.ExecuteMonitorCommandAsync().ConfigureAwait(true);
        };
        buttons.Children.Add(run);

        if (includePopOut)
        {
            var pop = new Button
            {
                Content = "Pop out",
                Padding = new Thickness(9, 5),
                Margin = new Thickness(0, 0, 6, 6)
            };
            pop.Click += (_, _) => PopOutMonitorRequested?.Invoke();
            buttons.Children.Add(pop);
        }

        stack.Children.Add(buttons);
        return stack;
    }

    /// <summary>Create the existing monitor Run button before its click handler is attached.</summary>
    /// <returns>The same newly allocated control with its original initial property values.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Factor only control construction; keep all event closures in their original declaring method.</remarks>
    private static Button CreateMonitorRunButton()
    {
        return new Button
        {
            Content = "Run",
            Padding = new Thickness(9, 5),
            Margin = new Thickness(0, 0, 6, 6)
        };
    }

    /// <summary>Create the original command editor before its keyboard handler is attached.</summary>
    /// <returns>The same newly allocated control with its original initial property values.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Factor only control construction; keep all event closures in their original declaring method.</remarks>
    private TextBox CreateMonitorCommand()
    {
        return new TextBox
        {
            Text = ViewModel.MonitorCommand,
            PlaceholderText = "Command",
            MinHeight = 30,
            FontFamily = FontFamily.Parse("Consolas")
        };
    }

    /// <summary>Create the original read-only monitor output before its notification handler is attached.</summary>
    /// <returns>The same newly allocated control with its original initial property values.</returns>
    /// <remarks>2026-12-12: FR-SIDEBARUI-001/ac-3. Factor only control construction; keep all event closures in their original declaring method.</remarks>
    private TextBox CreateMonitorOutput()
    {
        return new TextBox
        {
            Text = ViewModel.MonitorOutput,
            AcceptsReturn = true,
            IsReadOnly = true,
            MinHeight = 240,
            FontFamily = FontFamily.Parse("Consolas"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
    }

    private async Task SelectCustomKeyboardMapAsync()
    {
        if (PickKeyboardMapFileAsync is null)
            return;

        var filePath = await PickKeyboardMapFileAsync().ConfigureAwait(true);
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        var payload = await File.ReadAllBytesAsync(filePath).ConfigureAwait(true);
        await ViewModel.SelectCustomKeyboardMapAsync(filePath, payload).ConfigureAwait(true);
    }
}
