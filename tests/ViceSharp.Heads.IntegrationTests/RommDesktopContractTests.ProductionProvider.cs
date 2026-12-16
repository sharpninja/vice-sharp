using Avalonia.Controls;
using Avalonia.Media.Imaging;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests;
/// <summary>Provides the original real desktop fixtures to the common contract scenarios.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-02, ac-03, ac-04; FR-ROMM-COVER-001/ac-01. Test-project separation preserves production observations, captured UI context and explicit lifetime boundaries.</remarks>
public sealed partial class RommDesktopContractTests
{
    /// <summary>Preserves the existing Provider production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    internal static readonly IHeadsContractProvider Provider = new ProductionProvider();
    /// <summary>Adapts only real production bindings, with no environment-selected fallback.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private sealed class ProductionProvider : IHeadsContractProvider
    {
        /// <summary>Preserves the existing Name production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string Name => "production";

        /// <summary>Preserves the existing CreateLayoutFixture production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ILayoutFixture CreateLayoutFixture() => new ViewFixture();
        /// <summary>Preserves the existing CreateCoverFixture production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ICoverFixture CreateCoverFixture() => new ProductionCoverFixture();
        /// <summary>Preserves the existing CreateDetailFixture production binding and observations.</summary>
        /// <param name = "first">The unchanged first contract input.</param>
        /// <param name = "second">The unchanged second contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public IDetailFixture CreateDetailFixture(Task<RomDetail> first, Task<RomDetail> second) => new ProductionDetailFixture(first, second);
        /// <summary>Preserves the existing ObserveDesktopAsync production binding and observations.</summary>
        /// <param name = "scenario">The unchanged scenario contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<Dictionary<string, string>> ObserveDesktopAsync(string scenario) => RommDesktopContractTests.ObserveDesktopAsync(scenario);
        /// <summary>Preserves the existing CreateLaunchBoundaryFixture production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ILaunchBoundaryFixture CreateLaunchBoundaryFixture() => RomMLibraryLaunchBoundaryTests.CreateFixture();
        /// <summary>Preserves the existing CreateXboxPayloadFixture production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public IXboxPayloadFixture CreateXboxPayloadFixture() => XboxGameLauncherTests.CreateFixture();
    }

    /// <summary>Retains the original real cover object and explicit window attach/detach lifetime.</summary>
    /// <remarks>2026-12-13: FR-ROMM-COVER-001/ac-01. Slot construction is lazy so image-only assertion controls create no UI slot/window.</remarks>
    private sealed class ProductionCoverFixture : ICoverFixture
    {
        /// <summary>Preserves the existing _slot production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private RealSlot? _slot;
        /// <summary>Preserves the existing _window production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private Window? _window;
        /// <summary>Preserves the existing CurrentImage production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public object? CurrentImage => _slot!.Image.Source;

        /// <summary>Preserves the existing InitializeSlot production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void InitializeSlot() => _slot = new RealSlot();
        /// <summary>Preserves the existing CreateImage production binding and observations.</summary>
        /// <param name = "size">The unchanged size contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public IDisposable CreateImage(int size) => MakeBitmap(size);
        /// <summary>Forwards the original deferred image callback while retaining its captured UI context.</summary>
        /// <param name = "loader">The same contract callback and cancellation-token observation.</param>
        /// <returns>The actual reflected production load operation.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
        public Task SetAsync(Func<CancellationToken, Task<object?>> loader) => _slot!.Set(async ct => (Bitmap? )await loader(ct).ConfigureAwait(true));
        /// <summary>Preserves the existing Clear production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Clear() => _slot!.Clear();
        /// <summary>Preserves the existing AttachVisual production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void AttachVisual()
        {
            _window = new Window
            {
                Content = _slot!.Image
            };
            _window.Show();
        }

        /// <summary>Preserves the existing DetachVisual production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void DetachVisual() => _window!.Content = null;
        /// <summary>Preserves the existing CloseVisual production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void CloseVisual() => _window!.Close();
        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose() => _slot?.Dispose();
    }

    /// <summary>Retains the original actual detail view model and private collaborator injection.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-02, ac-03, ac-04. Completion and stale-selection assertions remain in the shared runner.</remarks>
    private sealed class ProductionDetailFixture : IDetailFixture
    {
        /// <summary>Preserves the existing _directory production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "ViceSharp-detail-contract-" + Guid.NewGuid());
        /// <summary>Preserves the existing _viewModel production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly RomMLibraryViewModel _viewModel;
        /// <summary>Constructs the actual detail subject using the original two task identities.</summary>
        /// <param name = "first">The first pending response.</param>
        /// <param name = "second">The second pending response.</param>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
        public ProductionDetailFixture(Task<RomDetail> first, Task<RomDetail> second)
        {
            try
            {
                var gateway = new DetailGateway(first, second);
                _viewModel = new RomMLibraryViewModel(new NoNetworkTarget(), _directory);
                typeof(RomMLibraryViewModel).GetField("_gateway", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(_viewModel, gateway);
                typeof(RomMLibraryViewModel).GetField("_collectionsGateway", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(_viewModel, System.Reflection.DispatchProxy.Create<IRomMCollectionsGateway, UnusedCollectionsProxy>());
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>Preserves the existing SelectedId production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int? SelectedId => _viewModel.SelectedDetail?.Detail.Id;

        /// <summary>Preserves the existing ShowAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task ShowAsync(int romId) => _viewModel.ShowDetailAsync(romId);
        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }
    }
}
