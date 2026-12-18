using System.Reflection;
using System.ComponentModel;
using ViceSharp.Heads.Tests.Contracts;
using FluentAssertions;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.Heads.Tests;
/// <summary>
/// FR-ROMM-LAUNCH-001 / AC-LAUNCH-06: desktop attach-button operations report failures through
/// observable status and remain usable. Synthetic collaborators never contact RomM or load game files.
/// </summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
[Trait("Category", "Heads")]
[Trait("Category", "Integration")]
public sealed class RomMLibraryLaunchBoundaryTests
{
    /// <summary>Failed attachment or autostart updates UI status and does not prevent the next launch.</summary>
    /// <param name = "autostart">The unchanged autostart contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-LAUNCH-06")]
    public async Task AttachFailure_UpdatesObservableStatus_AndAllowsNextGame(bool autostart)
    {
        await HeadsContractScenarios.AttachFailureAsync(RommDesktopContractTests.Provider, autostart, TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// FR-ROMM-RECENTS-001: a failed postlaunch Recents refresh warns in status while preserving
    /// the successful launch, rather than escaping the attach button's async event handler.
    /// </summary>
    /// <param name = "autostart">The unchanged autostart contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-LAUNCH-06")]
    public async Task RecentsRefreshFailure_PreservesLaunchSuccess_AndAllowsNextGame(bool autostart)
    {
        await HeadsContractScenarios.RecentsRefreshFailureAsync(RommDesktopContractTests.Provider, autostart, TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    /// <summary>Preserves the existing LaunchFixture production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class LaunchFixture : ILaunchBoundaryFixture
    {
        /// <summary>Preserves the existing _directory production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("vs-romm-launch-boundary-");
        /// <summary>Preserves the existing LaunchFixture production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public LaunchFixture()
        {
            string cache = Path.Combine(_directory.FullName, "cache");
            ViewModel = new RomMLibraryViewModel(Target, cache);
            Browse = new LibraryBrowseViewModel(new FakeGateway(), new AvaloniaGameLauncher(Target), new FakeMachine(), cache);
            Browse.SelectedTile = new RomTile(1, "First", "first.t64", "c64", 64, null, true);
            // The production constructor still owns platform persistence. Replace only private
            // collaborators for this network-free desktop-boundary regression.
            typeof(RomMLibraryViewModel).GetProperty(nameof(RomMLibraryViewModel.Browse))!.SetValue(ViewModel, Browse);
            typeof(RomMLibraryViewModel).GetField("_recentsStore", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(ViewModel, Recents);
            Subject = new ProductionLaunchSubject(ViewModel);
        }

        /// <summary>Preserves the existing Target production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public FakeTarget Target { get; } = new();
        /// <summary>Preserves the existing Recents production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public FakeRecents Recents { get; } = new();
        /// <summary>Preserves the existing ViewModel production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public RomMLibraryViewModel ViewModel { get; }
        /// <summary>Preserves the existing Browse production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public LibraryBrowseViewModel Browse { get; }
        /// <summary>Preserves the existing Second production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public RomTile Second { get; } = new(2, "Second", "second.t64", "c64", 64, null, true);

        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose()
        {
            Browse.Dispose();
            _directory.Delete(recursive: true);
        }

        /// <summary>Forwards the original real view model, collaborators and selected media.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6 preserves direct PropertyChanged forwarding and retry state.</remarks>
        public ILaunchBoundarySubject Subject { get; }
        /// <summary>Preserves the existing TargetFailure production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Exception? TargetFailure { get => Target.Failure; set => Target.Failure = value; }
        /// <summary>Preserves the existing RecentsFailure production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Exception? RecentsFailure { get => Recents.Failure; set => Recents.Failure = value; }
        /// <summary>Preserves the existing RecentsLoadCalls production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int RecentsLoadCalls => Recents.LoadCalls;
        /// <summary>Preserves the existing LastPath production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string? LastPath => Target.LastPath;
        /// <summary>Preserves the existing SelectedTile production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public RomTile? SelectedTile { get => Browse.SelectedTile; set => Browse.SelectedTile = value; }
    }

    /// <summary>Preserves the existing FakeTarget production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class FakeTarget : IGameLaunchTarget
    {
        /// <summary>Preserves the existing Failure production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Exception? Failure { get; set; }
        /// <summary>Preserves the existing LastPath production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string? LastPath { get; private set; }

        /// <summary>Preserves the existing DropAndStartFileAsync production binding and observations.</summary>
        /// <param name = "filePath">The unchanged filePath contract input.</param>
        /// <param name = "ct">The unchanged ct contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RpcStatus> DropAndStartFileAsync(string filePath, CancellationToken ct = default) => AttachFileAsync(MediaSlot.Tape, filePath, ct);
        /// <summary>Preserves the existing AttachFileAsync production binding and observations.</summary>
        /// <param name = "slot">The unchanged slot contract input.</param>
        /// <param name = "filePath">The unchanged filePath contract input.</param>
        /// <param name = "ct">The unchanged ct contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RpcStatus> AttachFileAsync(MediaSlot slot, string filePath, CancellationToken ct = default)
        {
            LastPath = filePath;
            return Failure is { } error ? Task.FromException<RpcStatus>(error) : Task.FromResult(new RpcStatus(RpcStatusCode.Ok, "Synthetic launch complete."));
        }
    }

    /// <summary>Preserves the existing FakeRecents production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class FakeRecents : IRecentsStore
    {
        /// <summary>Preserves the existing Failure production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Exception? Failure { get; set; }
        /// <summary>Preserves the existing LoadCalls production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int LoadCalls { get; private set; }

        /// <summary>Preserves the existing LoadAsync production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<IReadOnlyList<RecentGame>> LoadAsync(CancellationToken cancellationToken = default)
        {
            LoadCalls++;
            return Failure is { } error ? Task.FromException<IReadOnlyList<RecentGame>>(error) : Task.FromResult<IReadOnlyList<RecentGame>>(Array.Empty<RecentGame>());
        }

        /// <summary>Preserves the existing RecordAsync production binding and observations.</summary>
        /// <param name = "game">The unchanged game contract input.</param>
        /// <param name = "capacity">The unchanged capacity contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task RecordAsync(RecentGame game, int capacity = RecentGame.DefaultCapacity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Preserves the existing ClearAsync production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    /// <summary>Preserves the existing FakeMachine production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class FakeMachine : ICurrentMachineProvider
    {
        /// <summary>Preserves the existing GetActivePlatformSlug production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string GetActivePlatformSlug() => "c64";
        /// <summary>Preserves the existing PlatformChanged production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public event EventHandler PlatformChanged
        {
            add
            {
            }

            remove
            {
            }
        }
    }

    /// <summary>Preserves the existing FakeGateway production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class FakeGateway : IRomMLibraryGateway
    {
        /// <summary>Preserves the existing ResolvePlatformIdAsync production binding and observations.</summary>
        /// <param name = "slug">The unchanged slug contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<int> ResolvePlatformIdAsync(string slug, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        /// <summary>Preserves the existing BrowseAsync production binding and observations.</summary>
        /// <param name = "query">The unchanged query contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LibraryPage> BrowseAsync(LibraryQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        /// <summary>Preserves the existing GetRomAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RomDetail> GetRomAsync(int romId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        /// <summary>Preserves the existing DownloadAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "fileName">The unchanged fileName contract input.</param>
        /// <param name = "expectedSizeBytes">The unchanged expectedSizeBytes contract input.</param>
        /// <param name = "cacheDir">The unchanged cacheDir contract input.</param>
        /// <param name = "progress">The unchanged progress contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<AcquiredGame> DownloadAsync(int romId, string fileName, long expectedSizeBytes, string cacheDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default) => Task.FromResult(new AcquiredGame(Path.Combine(cacheDir, fileName), fileName, MediaKind.Tape));
    }

    /// <summary>Creates the original actual constructor/filesystem binding for the shared scenarios.</summary>
    /// <returns>The real launch fixture with its original disposal order.</returns>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6; FR-ROMM-RECENTS-001/refresh-failure. Keep real composition outside isolated unit tests.</remarks>
    internal static ILaunchBoundaryFixture CreateFixture() => new LaunchFixture();
    /// <summary>Forwards actual status, notifications and attachment without synthesizing observations.</summary>
    /// <param name = "viewModel">The fixture's original production view model.</param>
    /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private sealed class ProductionLaunchSubject(RomMLibraryViewModel viewModel) : ILaunchBoundarySubject
    {
        /// <summary>Preserves the existing Status production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string Status => viewModel.Status;

        /// <summary>Preserves the existing PropertyChanged production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public event PropertyChangedEventHandler? PropertyChanged { add => viewModel.PropertyChanged += value; remove => viewModel.PropertyChanged -= value; }

        /// <summary>Preserves the existing AttachAsync production binding and observations.</summary>
        /// <param name = "autostart">The unchanged autostart contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001/ac-6, ac-7; FR-ROMM-RECENTS-001/refresh-failure. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LaunchOutcome> AttachAsync(bool autostart, CancellationToken cancellationToken) => viewModel.AttachAsync(autostart, cancellationToken);
    }
}
