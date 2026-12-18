using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Avalonia.Views;

/// <summary>
/// PLAN-ROMM-001 (FR-CSDB-001, AC-AUI parity). The desktop CSDb discovery tab: search scene releases
/// (demo/crack/SID), multi-select, and ingest+scan into RomM. Programmatic UI, driven by the shared
/// <see cref="RomMLibraryViewModel"/> (its <see cref="RomMLibraryViewModel.Csdb"/> populates on Connect
/// via the bridge). Runtime ingest against a live bridge is the [V] E2E step.
/// </summary>
public sealed class CsdbView : UserControl
{
    private readonly RomMLibraryViewModel _host;
    private readonly ListBox _results;
    private readonly TextBox _query;
    private readonly CheckBox _demo;
    private readonly CheckBox _crack;
    private readonly CheckBox _sid;
    private readonly TextBlock _status;

    /// <summary>Creates the view.</summary>
    /// <param name="host">The shared RomM library host view-model.</param>
    /// <remarks>2026-12-12: FR-CSDB-001/ac-01. Create the discovery view and retain default UI context capture on both event callbacks.</remarks>
    public CsdbView(RomMLibraryViewModel host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        DataContext = host;

        _query = new TextBox { PlaceholderText = "Search scene releases...", MinWidth = 200 };
        _demo = new CheckBox { Content = "Demo", IsChecked = true };
        _crack = new CheckBox { Content = "Crack", IsChecked = true };
        _sid = new CheckBox { Content = "SID", IsChecked = true };

        var searchButton = new Button { Content = "Search" };
        searchButton.Click += async (_, _) => await SearchAsync().ConfigureAwait(true);

        var searchRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { _query, _demo, _crack, _sid, searchButton },
        };

        _results = new ListBox
        {
            SelectionMode = SelectionMode.Multiple,
            ItemTemplate = new FuncDataTemplate<CsdbHit>((hit, _) => new TextBlock
            {
                Text = hit is null ? string.Empty : $"{hit.Title}  ·  {hit.Kind}  ·  {hit.Source}",
            }),
        };

        var ingest = new Button { Content = "Ingest + scan" };
        ingest.Click += async (_, _) => await IngestAsync().ConfigureAwait(true);

        _status = new TextBlock
        {
            Text = "Connect on the Library tab to discover CSDb.",
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(176, 184, 196)),
            TextWrapping = TextWrapping.Wrap,
        };

        var top = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                searchRow,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { ingest } },
                _status,
            },
        };
        DockPanel.SetDock(top, Dock.Top);

        var root = new DockPanel { Margin = new Thickness(10) };
        root.Children.Add(top);
        root.Children.Add(_results);
        Content = root;

        _host.PropertyChanged += OnHostChanged;
        Bind();
    }

    /// <summary>Retain null-safe ordinal host notification matching and the existing Bind call.</summary>
    /// <param name="sender">The original UI event source.</param>
    /// <param name="e">The original event arguments.</param>
    /// <remarks>2026-12-12: FR-CSDB-001/ac-01. Retain null-safe ordinal host notification matching and the existing Bind call.</remarks>
    private void OnHostChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(RomMLibraryViewModel.Csdb), StringComparison.Ordinal))
        {
            Bind();
        }
    }

    private void Bind()
    {
        _results.ItemsSource = _host.Csdb?.Results;
        _status.Text = _host.Csdb is null
            ? "Connect on the Library tab to discover CSDb."
            : "Search CSDb, select releases, then Ingest + scan.";
    }

    /// <summary>Forward the existing query and kind selection and resume on the original UI context.</summary>
    /// <returns>A task representing the existing search operation.</returns>
    /// <remarks>2026-12-12: FR-CSDB-001/ac-01. Forward the existing query and kind selection and resume on the original UI context.</remarks>
    private async Task SearchAsync()
    {
        if (_host.Csdb is null)
        {
            return;
        }

        _host.Csdb.Query = _query.Text ?? string.Empty;
        _host.Csdb.Kinds.Clear();
        if (_demo.IsChecked == true)
        {
            _host.Csdb.Kinds.Add(CsdbKind.Demo);
        }

        if (_crack.IsChecked == true)
        {
            _host.Csdb.Kinds.Add(CsdbKind.Crack);
        }

        if (_sid.IsChecked == true)
        {
            _host.Csdb.Kinds.Add(CsdbKind.Sid);
        }

        await _host.Csdb.SearchAsync().ConfigureAwait(true);
    }

    /// <summary>Forward selected releases and update the existing status after resuming on the UI context.</summary>
    /// <returns>A task representing the existing ingest operation and status update.</returns>
    /// <remarks>2026-12-12: FR-CSDB-001/ac-02. Forward selected releases and update the existing status after resuming on the UI context.</remarks>
    private async Task IngestAsync()
    {
        if (_host.Csdb is null)
        {
            return;
        }

        var selections = _results.SelectedItems?
            .OfType<CsdbHit>()
            .Select(h => new CsdbSelection(h.CsdbId, h.Kind))
            .ToList() ?? new List<CsdbSelection>();

        if (selections.Count == 0)
        {
            _status.Text = "Select one or more releases first.";
            return;
        }

        await _host.Csdb.IngestAsync(selections, force: false).ConfigureAwait(true);
        _status.Text = _host.Csdb.LastResult is { } result
            ? $"Ingested {result.Ingested}, skipped {result.Skipped}, failed {result.Failed}; scanned={result.Scanned}."
            : "Ingest requested.";
    }
}
