using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using ViceSharp.Library.ViewModels;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.Heads.Tests;

public sealed partial class RommDesktopContractTests
{
    /// <summary>2026-12-18: Checks that FR-ROMM-LAUNCH-001/recents-double-click-feedback rejects missing progress, a hidden error, duplicate work, and blocked retry.</summary>
    [Fact]
    public void RecentsFeedbackAssertions_RejectMissingFeedbackAndDuplicateWork()
    {
        AssertRecentFeedback("Loading Game 0001...", "Download failed: offline fixture", 1, 2);
        Assert.ThrowsAny<XunitException>(() => AssertRecentFeedback("Recents", "Download failed: offline fixture", 1, 2));
        Assert.ThrowsAny<XunitException>(() => AssertRecentFeedback("Loading Game 0001...", "Recents", 1, 2));
        Assert.ThrowsAny<XunitException>(() => AssertRecentFeedback("Loading Game 0001...", "Download failed: offline fixture", 2, 2));
        Assert.ThrowsAny<XunitException>(() => AssertRecentFeedback("Loading Game 0001...", "Download failed: offline fixture", 1, 1));
    }

    /// <summary>2026-12-18: Exercises FR-ROMM-LAUNCH-001/recents-double-click-feedback through both desktop views.</summary>
    /// <param name="listsTab">Whether to use the Lists tab instead of the Library grid.</param>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecentsDoubleClick_ShowsLoadFailureAndAllowsRetry(bool listsTab)
    {
        using var fixture = new DesktopFixture();
        await fixture.InitializeAsync(seedRecents: true).ConfigureAwait(true);
        fixture.Tabs.SelectedIndex = listsTab ? 1 : 0;
        fixture.Show();
        if (listsTab)
        {
            var rail = fixture.Lists.GetVisualDescendants().OfType<ListBox>().Single(box => box.Name is null);
            for (int i = 0; i < 100 && !rail.Items.OfType<LibraryCollection>().Any(collection => collection.Id == -1); i++)
                await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
            await fixture.Lists.SelectCollectionAsync(-1).ConfigureAwait(true);
        }
        else
            await fixture.Vm.ToggleRecentsAsync().ConfigureAwait(true);
        Layout(fixture.Window);

        Control view = listsTab ? fixture.Lists : fixture.View;
        var list = view.GetVisualDescendants().OfType<ListBox>().Single(box =>
            string.Equals(box.Name, listsTab ? "RomMListMembers" : "RomMGameGrid", StringComparison.Ordinal));
        var item = Assert.IsType<ListBoxItem>(list.ContainerFromIndex(0));
        var point = item.TranslatePoint(new Point(18, 12), fixture.Window)!.Value;
        var download = new TaskCompletionSource<AcquiredGame>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Gateway.RecentDownload = download;
        DoubleClick(fixture.Window, point);
        var status = view.GetVisualDescendants().OfType<TextBlock>().Single(block =>
            string.Equals(block.Name, listsTab ? "RomMLaunchStatus" : "RomMStatus", StringComparison.Ordinal));
        string loading = status.Text ?? string.Empty;
        DoubleClick(fixture.Window, point);
        int callsWhilePending = fixture.Gateway.RecentDownloadCount;
        download.SetException(new IOException("offline fixture"));
        var retry = view.GetVisualDescendants().OfType<Button>().Single(button =>
            string.Equals(button.Content as string, "Attach + play", StringComparison.Ordinal));
        for (int i = 0; i < 100 && !retry.IsEnabled; i++)
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        string failure = status.Text ?? string.Empty;

        fixture.Gateway.RecentDownload = new TaskCompletionSource<AcquiredGame>(TaskCreationOptions.RunContinuationsAsynchronously);
        retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        AssertRecentFeedback(loading, failure, callsWhilePending, fixture.Gateway.RecentDownloadCount);
        fixture.Gateway.RecentDownload.SetException(new IOException("retry fixture"));
    }

    private static void AssertRecentFeedback(string loading, string failure, int callsWhilePending, int callsAfterRetry)
    {
        Assert.Contains("Loading Game 0001", loading, StringComparison.Ordinal);
        Assert.Contains("failed:", failure, StringComparison.Ordinal);
        Assert.Contains("offline fixture", failure, StringComparison.Ordinal);
        Assert.Equal(1, callsWhilePending);
        Assert.Equal(2, callsAfterRetry);
    }

    private static void DoubleClick(Window window, Point point)
    {
        for (int i = 0; i < 2; i++)
        {
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
        }
    }
}
