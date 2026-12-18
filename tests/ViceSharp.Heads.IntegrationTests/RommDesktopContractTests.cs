using System.Reflection;
using ViceSharp.Heads.Tests.Contracts;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using FluentAssertions;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Avalonia.Views;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(ViceSharp.Heads.Tests.DesktopContractApp))]
namespace ViceSharp.Heads.Tests;
/// <summary>
/// FR-ROMM-AVUI-001 AC-AUI-01 (control presence), FR-ROMM-COVER-001 AC-COVER-03/04,
/// TEST-ROMM-AVUI-001. Mock gate runs the same assertions before
/// real controls exist. Negative controls deliberately corrupt the observed contract.
/// These tests do not claim a live RomM/emulator E2E or the entirety of PLAN-ROMM-001.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-02, ac-03, ac-04; FR-ROMM-COVER-001/ac-01. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
[Trait("Category", "Integration")]
public sealed partial class RommDesktopContractTests
{
    /// <summary>Preserves the existing Layout_PreservesNavigationAndConnectionActions production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public void Layout_PreservesNavigationAndConnectionActions()
    {
        HeadsContractScenarios.Layout(Provider);
    }

    /// <summary>Preserves the existing LayoutAssertions_RejectEveryMissingControlAndAction production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [Fact]
    public void LayoutAssertions_RejectEveryMissingControlAndAction()
    {
        HeadsContractScenarios.LayoutAssertions();
    }

    /// <remarks>2026-12-12: FR-ROMM-AVUI-001 (existing criteria: ac-01, ac-02, ac-03, ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <summary>Preserves the existing Cover_LastSelectionWins_EvenIfOldLoadIgnoresCancellation production binding and observations.</summary>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public async Task Cover_LastSelectionWins_EvenIfOldLoadIgnoresCancellation()
    {
        await HeadsContractScenarios.CoverLastSelectionAsync(Provider).ConfigureAwait(true);
    }

    /// <remarks>2026-12-12: FR-ROMM-AVUI-001 (existing criteria: ac-01, ac-02, ac-03, ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <summary>Preserves the existing Cover_ClearCancelsPending_AndStaleResultCannotReappear production binding and observations.</summary>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public async Task Cover_ClearCancelsPending_AndStaleResultCannotReappear()
    {
        await HeadsContractScenarios.CoverClearAsync(Provider).ConfigureAwait(true);
    }

    /// <remarks>2026-12-12: FR-ROMM-AVUI-001 (existing criteria: ac-01, ac-02, ac-03, ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <summary>Preserves the existing Cover_DetachingVisualCancelsPendingLoad production binding and observations.</summary>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public async Task Cover_DetachingVisualCancelsPendingLoad()
    {
        await HeadsContractScenarios.CoverDetachAsync(Provider).ConfigureAwait(true);
    }

    /// <summary>Preserves the existing Cover_FailureShowsFallback_AndNextRequestWorks production binding and observations.</summary>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public async Task Cover_FailureShowsFallback_AndNextRequestWorks()
    {
        await HeadsContractScenarios.CoverFailureAsync(Provider).ConfigureAwait(true);
    }

    /// <summary>Preserves the existing CoverAssertions_RejectStaleImageMissingCancellationAndUnexpectedImage production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaFact]
    public void CoverAssertions_RejectStaleImageMissingCancellationAndUnexpectedImage()
    {
        HeadsContractScenarios.CoverAssertions(Provider);
    }

    /// <remarks>2026-12-12: FR-ROMM-AVUI-001 (existing criteria: ac-01, ac-02, ac-03, ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <summary>Preserves the existing Detail_LastSelectionWins_WhenRequestsCompleteOutOfOrder production binding and observations.</summary>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [Fact]
    public async Task Detail_LastSelectionWins_WhenRequestsCompleteOutOfOrder()
    {
        await HeadsContractScenarios.DetailLastSelectionAsync(Provider).ConfigureAwait(true);
    }

    /// <summary>Preserves the existing UnusedCollectionsProxy production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    public class UnusedCollectionsProxy : DispatchProxy
    {
        /// <summary>Preserves the existing Invoke production binding and observations.</summary>
        /// <param name = "targetMethod">The unchanged targetMethod contract input.</param>
        /// <param name = "args">The unchanged args contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        protected override object? Invoke(MethodInfo? targetMethod, object? []? args) => throw new InvalidOperationException("No collection operation expected.");
    }

    /// <summary>Preserves the existing DetailGateway production binding and observations.</summary>
    /// <param name = "first">The unchanged first contract input.</param>
    /// <param name = "second">The unchanged second contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class DetailGateway(Task<RomDetail> first, Task<RomDetail> second) : IRomMLibraryGateway
    {
        /// <summary>Preserves the existing GetRomAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RomDetail> GetRomAsync(int romId, CancellationToken cancellationToken = default) => romId == 1 ? first : second;
        /// <summary>Preserves the existing ResolvePlatformIdAsync production binding and observations.</summary>
        /// <param name = "slug">The unchanged slug contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<int> ResolvePlatformIdAsync(string slug, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        /// <summary>Preserves the existing BrowseAsync production binding and observations.</summary>
        /// <param name = "query">The unchanged query contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LibraryPage> BrowseAsync(LibraryQuery query, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        /// <summary>Preserves the existing DownloadAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "fileName">The unchanged fileName contract input.</param>
        /// <param name = "expectedSizeBytes">The unchanged expectedSizeBytes contract input.</param>
        /// <param name = "cacheDir">The unchanged cacheDir contract input.</param>
        /// <param name = "progress">The unchanged progress contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<AcquiredGame> DownloadAsync(int romId, string fileName, long expectedSizeBytes, string cacheDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    /// <summary>Preserves the existing MakeBitmap production binding and observations.</summary>
    /// <param name = "size">The unchanged size contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static Bitmap MakeBitmap(int size) => new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
    /// <summary>Preserves the existing Descendants production binding and observations.</summary>
    /// <param name = "root">The unchanged root contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static IEnumerable<Control> Descendants(Control root)
    {
        yield return root;
        IEnumerable<Control> children = root switch
        {
            Panel panel => panel.Children,
            Decorator decorator when decorator.Child is { } child => [child],
            ContentControl content when content.Content is Control child => [child],
            _ => [],
        };
        foreach (Control child in children)
            foreach (Control descendant in Descendants(child))
                yield return descendant;
    }

    /// <summary>Preserves the existing ISlot production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private interface ISlot : IDisposable
    {
        /// <summary>Preserves the existing Image production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        Image Image { get; }

        /// <summary>Preserves the existing Set production binding and observations.</summary>
        /// <param name = "loader">The unchanged loader contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        Task Set(Func<CancellationToken, Task<Bitmap?>> loader);
        /// <summary>Preserves the existing Clear production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        void Clear();
    }

    /// <summary>Preserves the existing RealSlot production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class RealSlot : ISlot
    {
        /// <summary>Preserves the existing _slot production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly object _slot = Activator.CreateInstance(typeof(LibraryView).Assembly.GetType("ViceSharp.Avalonia.Views.LibraryCoverImage", throwOnError: true)!)!;
        /// <summary>Preserves the existing Image production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Image Image => (Image)_slot;

        /// <summary>Preserves the existing Set production binding and observations.</summary>
        /// <param name = "loader">The unchanged loader contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task Set(Func<CancellationToken, Task<Bitmap?>> loader) => (Task)_slot.GetType().GetMethod("LoadAsync")!.Invoke(_slot, [loader])!;
        /// <summary>Preserves the existing Clear production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Clear() => _slot.GetType().GetMethod("Clear")!.Invoke(_slot, null);
        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose() => Clear();
    }

    /// <summary>Preserves the existing ViewFixture production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class ViewFixture : ILayoutFixture
    {
        /// <summary>Preserves the existing _directory production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "ViceSharp-RomM-contract-" + Guid.NewGuid());
        /// <summary>Preserves the existing View production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Control View { get; }

        /// <summary>Preserves the existing ViewFixture production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ViewFixture()
        {
            {
                var vm = new RomMLibraryViewModel(new NoNetworkTarget(), _directory);
                // Keep the view detached: no network discovery is authorized by this unit test.
                View = new LibraryView(vm);
            }
        }

        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, recursive: true);
        }

        /// <summary>Reads names and actions from the original detached production view.</summary>
        /// <returns>The actual control/action observations for the shared assertion.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01 retains the original descendant enumeration and ordering.</remarks>
        public HeadsLayoutObservation Observe()
        {
            var controls = Descendants(View).ToArray();
            return new(controls.Select(c => c.Name ?? string.Empty).ToArray(), controls.OfType<Button>().Select(b => b.Content?.ToString() ?? string.Empty).ToArray());
        }
    }

    /// <summary>Preserves the existing NoNetworkTarget production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class NoNetworkTarget : IGameLaunchTarget
    {
        /// <summary>Preserves the existing DropAndStartFileAsync production binding and observations.</summary>
        /// <param name = "filePath">The unchanged filePath contract input.</param>
        /// <param name = "ct">The unchanged ct contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RpcStatus> DropAndStartFileAsync(string filePath, CancellationToken ct = default) => throw new InvalidOperationException();
        /// <summary>Preserves the existing AttachFileAsync production binding and observations.</summary>
        /// <param name = "slot">The unchanged slot contract input.</param>
        /// <param name = "filePath">The unchanged filePath contract input.</param>
        /// <param name = "ct">The unchanged ct contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RpcStatus> AttachFileAsync(MediaSlot slot, string filePath, CancellationToken ct = default) => throw new InvalidOperationException();
    }
}
