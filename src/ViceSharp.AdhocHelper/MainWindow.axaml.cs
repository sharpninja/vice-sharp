using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using ViceSharp.Abstractions;

namespace ViceSharp.AdhocHelper;

/// <summary>
/// Single-window Avalonia UI for the ad-hoc machine YAML helper.
/// Wires a YAML editor, a Validate button, a status label, and the
/// File menu to the headless <see cref="AdhocHelperViewModel"/>.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public partial class MainWindow : Window
{
    private static readonly string ProductTitle = $"ViceSharp Ad-hoc Machine Helper {DesktopProductVersion.Read(typeof(MainWindow).Assembly)}";

    private readonly AdhocHelperViewModel _viewModel = new();
    private readonly AppExceptionBoundary _exceptionReporter;
    private readonly CancellationTokenSource _fileTasks = new();
    private readonly CancellationToken _fileTaskToken;
    private readonly TextBox _editor;
    private readonly TextBlock _statusLabel;

    /// <summary>Creates the standard helper window and attaches the process reporter.</summary>
    public MainWindow() : this(AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-11-26: binds the owner reporter for TEST-APP-EXCEPTION-001/success-and-cancel.</summary>
    internal MainWindow(AppExceptionBoundary exceptionReporter)
    {
        _exceptionReporter = exceptionReporter;
        _fileTaskToken = _fileTasks.Token;
        InitializeComponent();
        Title = ProductTitle;
        Width = 900;
        Height = 600;
        MinWidth = 600;
        MinHeight = 400;

        _editor = new TextBox
        {
            AcceptsReturn = true,
            AcceptsTab = true,
            FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New, monospace"),
            FontSize = 13,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Top,
            HorizontalContentAlignment = HorizontalAlignment.Left,
        };

        _statusLabel = CreateStatusLabel();

        var validateButton = new Button
        {
            Content = "Validate",
            Padding = new Thickness(12, 4),
            Margin = new Thickness(8, 6, 6, 6),
        };
        validateButton.Click += OnValidateClick;

        var bottomBar = new DockPanel
        {
            LastChildFill = true,
            Background = new SolidColorBrush(Color.FromRgb(245, 246, 248)),
        };
        DockPanel.SetDock(validateButton, Dock.Left);
        bottomBar.Children.Add(validateButton);
        bottomBar.Children.Add(_statusLabel);

        var menu = BuildMenu();

        var root = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(menu, Dock.Top);
        DockPanel.SetDock(bottomBar, Dock.Bottom);
        root.Children.Add(menu);
        root.Children.Add(bottomBar);
        root.Children.Add(_editor);

        Content = root;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        _editor.TextChanged += (_, _) => _viewModel.YamlText = _editor.Text ?? string.Empty;
    }

    /// <summary>Constructs the existing validation status label.</summary>
    private static TextBlock CreateStatusLabel() => new()
    {
        Margin = new Thickness(8, 6),
        FontSize = 13,
        Text = "Paste or open a machine YAML and click Validate.",
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>Reflects the same view-model notifications on the UI thread.</summary>
    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (string.Equals(args.PropertyName, nameof(AdhocHelperViewModel.YamlText), StringComparison.Ordinal))
        {
            if (!ReferenceEquals(_editor.Text, _viewModel.YamlText))
                _editor.Text = _viewModel.YamlText;
        }
        else if (string.Equals(args.PropertyName, nameof(AdhocHelperViewModel.ValidationMessage), StringComparison.Ordinal))
        {
            _statusLabel.Text = _viewModel.ValidationMessage ?? string.Empty;
        }
        else if (string.Equals(args.PropertyName, nameof(AdhocHelperViewModel.CurrentFilePath), StringComparison.Ordinal))
        {
            Title = string.IsNullOrWhiteSpace(_viewModel.CurrentFilePath)
                ? ProductTitle
                : $"{ProductTitle} - {_viewModel.CurrentFilePath}";
        }
    }

    /// <summary>2026-11-26: TR-APP-EXCEPTION-001 observe-on-owner for helper file tasks.</summary>
    private Menu BuildMenu()
    {
        var openItem = new MenuItem { Header = "_Open..." };
        openItem.Click += async (_, _) => await RunOwnedFileTaskAsync("helper-open", OpenAsync).ConfigureAwait(true);

        var saveItem = new MenuItem { Header = "_Save" };
        saveItem.Click += async (_, _) => await RunOwnedFileTaskAsync("helper-save", SaveAsync).ConfigureAwait(true);

        var saveAsItem = new MenuItem { Header = "Save _As..." };
        saveAsItem.Click += async (_, _) => await RunOwnedFileTaskAsync("helper-save-as", SaveAsAsync).ConfigureAwait(true);

        var exitItem = new MenuItem { Header = "E_xit" };
        exitItem.Click += (_, _) => Close();

        var fileMenu = new MenuItem
        {
            Header = "_File",
            ItemsSource = new object[] { openItem, saveItem, saveAsItem, new Separator(), exitItem },
        };

        return new Menu
        {
            ItemsSource = new object[] { fileMenu },
        };
    }

    /// <summary>2026-11-26: pair every file command with its window-owned cancellation token.</summary>
    internal Task RunOwnedFileTaskAsync(string boundary, Func<CancellationToken, Task> operation) =>
        _exceptionReporter.ObserveCallbackAsync(boundary, operation, _fileTaskToken);

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-003/early-and-terminal. Finish file-task
    /// cancellation within the close budget while the helper lifetime is still available.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        try
        {
            var cancellation = _fileTasks.CancelAsync();
            if (Task.WhenAny(cancellation, Task.Delay(TimeSpan.FromSeconds(5))).GetAwaiter().GetResult() == cancellation)
            {
                FinishFileShutdown(cancellation, late: false);
                return;
            }

            _exceptionReporter.ReportStopped("helper-shutdown",
                new TimeoutException("File-task cancellation exceeded the helper's exit budget."));
            _ = cancellation.ContinueWith(task => FinishFileShutdown(task, late: true),
                CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
        finally
        {
            base.OnClosed(e);
        }
    }

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/secondary-faults preserves the original cancellation callbacks.</summary>
    private void FinishFileShutdown(Task cancellation, bool late)
    {
        try
        {
            cancellation.GetAwaiter().GetResult();
        }
        catch (Exception fault)
        {
            IReadOnlyList<Exception> faults =
                fault is AggregateException { InnerExceptions.Count: > 0 } aggregate ? aggregate.InnerExceptions : [fault];
            if (!late)
                _exceptionReporter.ReportStopped("helper-shutdown", faults[0]);

            foreach (var secondary in faults.Skip(late ? 0 : 1))
                _exceptionReporter.ReportSecondary("helper-shutdown", late ? "late-cleanup-failed" : "cleanup-failed", secondary);
        }
        finally
        {
            _fileTasks.Dispose();
        }
    }

    private void OnValidateClick(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _viewModel.YamlText = _editor.Text ?? string.Empty;
        _viewModel.Validate();
    }

    /// <summary>2026-11-26: never apply a picker result after its window cancels the file command.</summary>
    private async Task OpenAsync(CancellationToken cancellationToken)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Open ad-hoc machine YAML",
            FileTypeFilter =
            [
                new FilePickerFileType("Machine YAML")
                {
                    Patterns = ["*.yaml", "*.yml", "*.machine.yaml"],
                },
                new FilePickerFileType("All files")
                {
                    Patterns = ["*.*"],
                },
            ],
        }).ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();
        if (files.Count == 0) return;
        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path)) return;

        _viewModel.OpenFromPath(path);
        _editor.Text = _viewModel.YamlText;
    }

    /// <summary>2026-11-26: preserve the same owner when Save redirects to Save As.</summary>
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_viewModel.CurrentFilePath))
        {
            await SaveAsAsync(cancellationToken).ConfigureAwait(true);
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        _viewModel.YamlText = _editor.Text ?? string.Empty;
        _viewModel.SaveToPath(_viewModel.CurrentFilePath!);
        _statusLabel.Text = $"Saved {_viewModel.CurrentFilePath}";
    }

    /// <summary>2026-11-26: never write a selected path after the window cancels the file command.</summary>
    private async Task SaveAsAsync(CancellationToken cancellationToken)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save ad-hoc machine YAML",
            DefaultExtension = "yaml",
            SuggestedFileName = "machine.yaml",
            FileTypeChoices =
            [
                new FilePickerFileType("Machine YAML")
                {
                    Patterns = ["*.yaml", "*.yml"],
                },
            ],
        }).ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();
        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path)) return;

        _viewModel.YamlText = _editor.Text ?? string.Empty;
        _viewModel.SaveToPath(path);
        _statusLabel.Text = $"Saved {path}";
    }
}
