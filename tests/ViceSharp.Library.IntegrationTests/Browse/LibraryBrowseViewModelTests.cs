using System.Buffers.Binary;
using System.Text;
using FluentAssertions;
using ViceSharp.Library.Tests.Adapter;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using ViceSharp.RomM;
using Xunit;

namespace ViceSharp.Library.Tests.Browse;

/// <summary>
/// FR-ROMM-BROWSE/LAUNCH-001. Use case: the browser pages the library, collapses same-name variants,
/// jumps by letter, debounces search, re-scopes when the machine changes, and downloads + launches
/// the selection with a two-phase status.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Global best practice4.3/4.6. Preserve existing requirement documentation, case names, inputs, assertions, ordering and lifetimes while separating real filesystem/repository integration from isolated unit cases. No acceptance state changes.</remarks>
[Trait("Category", "Integration")]
[Trait("LibraryLane", "Local")]
[Trait("Category", "Library")]
public sealed class LibraryBrowseViewModelTests
{

    private static RomTile Tile(int id, string file, bool launchable = true, long size = 1000, string? name = null) =>
        new(id, name ?? $"Game {id}", file, "c64", size, null, launchable);

    private sealed class MemoryRecentsStore : IRecentsStore
    {
        private readonly List<RecentGame> _items = new();

        public Task<IReadOnlyList<RecentGame>> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RecentGame>>(_items.ToList());

        public Task RecordAsync(
            RecentGame game,
            int capacity = RecentGame.DefaultCapacity,
            CancellationToken cancellationToken = default)
        {
            _items.RemoveAll(g => g.Id == game.Id);
            _items.Insert(0, game);
            if (_items.Count > capacity)
            {
                _items.RemoveRange(capacity, _items.Count - capacity);
            }

            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            _items.Clear();
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// FR-ROMM-LAUNCH-001, AC-LAUNCH-01/04/07: a T64 attach failure after download or cache reuse
    /// becomes an outcome and visible status; retry reuses the intact file and records only success.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [Trait("AC", "AC-LAUNCH-01")]
    [Trait("AC", "AC-LAUNCH-04")]
    [Trait("AC", "AC-LAUNCH-07")]
    public async Task AttachT64_LaunchFailure_ReportsOutcomeAndRetries(bool cached, bool throws)
    {
        var ct = TestContext.Current.CancellationToken;
        byte[] payload = CreateSyntheticT64();
        var handler = new FakeRomMHandler(_ => FakeRomMHandler.Bytes(payload));
        await using var client = RomMFixtures.Client(handler);
        DirectoryInfo cache = Directory.CreateTempSubdirectory("vs-romm-t64-launch-");
        string cachedPath = Path.Combine(cache.FullName, "101", "synthetic.t64");
        const string failure = "True drive is unavailable.";
        int launches = 0;
        var launcher = new CallbackGameLauncher((game, slot, autostart, _) =>
        {
            AssertT64LaunchInput(game, slot, autostart, cachedPath, payload);
            if (++launches == 1)
            {
                return throws
                    ? Task.FromException<LaunchOutcome>(new InvalidOperationException(failure))
                    : Task.FromResult(new LaunchOutcome(false, failure));
            }

            return Task.FromResult(new LaunchOutcome(true, "Ready"));
        });
        var recents = new MemoryRecentsStore();
        using var vm = new LibraryBrowseViewModel(
            new RomMLibraryGateway(client), launcher, new FakeMachineProvider(), cache.FullName, recents: recents)
        {
            SelectedTile = Tile(101, "synthetic.t64", size: payload.Length),
        };

        try
        {
            if (cached)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cachedPath)!);
                await File.WriteAllBytesAsync(cachedPath, payload, ct);
            }

            LaunchOutcome failed = await vm.AttachAsync(autostart: true, ct);

            failed.Success.Should().BeFalse();
            failed.Message.Should().Contain(failure);
            vm.StatusMessage.Should().Be(failed.Message);
            vm.CanAttach.Should().BeTrue("a failed launch must remain retryable");
            (await recents.LoadAsync(ct)).Should().BeEmpty();
            File.ReadAllBytes(cachedPath).Should().Equal(payload);
            handler.CountPathPrefix("/api/roms/101/content/").Should().Be(cached ? 0 : 1);

            LaunchOutcome retried = await vm.AttachAsync(autostart: true, ct);

            retried.Success.Should().BeTrue();
            vm.StatusMessage.Should().Be("Ready");
            launches.Should().Be(2);
            handler.CountPathPrefix("/api/roms/101/content/").Should().Be(cached ? 0 : 1);
            (await recents.LoadAsync(ct)).Should().ContainSingle().Which.Id.Should().Be(101);
        }
        finally
        {
            cache.Delete(recursive: true);
        }
    }

    /// <summary>
    /// FR-ROMM-LAUNCH-001, AC-LAUNCH-01/07: an incomplete T64 download reports failure without
    /// invoking the launcher; a later complete download can still attach successfully.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-LAUNCH-01")]
    [Trait("AC", "AC-LAUNCH-07")]
    public async Task AttachT64_DownloadFailure_ReportsOutcomeAndRetries()
    {
        var ct = TestContext.Current.CancellationToken;
        byte[] payload = CreateSyntheticT64();
        bool truncated = true;
        var handler = new FakeRomMHandler(_ => FakeRomMHandler.Bytes(truncated ? payload[..^1] : payload));
        await using var client = RomMFixtures.Client(handler);
        var launcher = new FakeGameLauncher();
        DirectoryInfo cache = Directory.CreateTempSubdirectory("vs-romm-t64-download-");
        using var vm = new LibraryBrowseViewModel(
            new RomMLibraryGateway(client), launcher, new FakeMachineProvider(), cache.FullName)
        {
            SelectedTile = Tile(101, "synthetic.t64", size: payload.Length),
        };

        try
        {
            LaunchOutcome failed = await vm.AttachAsync(autostart: true, ct);

            failed.Success.Should().BeFalse();
            vm.StatusMessage.Should().Be(failed.Message);
            failed.Message.Should().Contain("Download failed");
            launcher.Calls.Should().BeEmpty();
            File.Exists(Path.Combine(cache.FullName, "101", "synthetic.t64")).Should().BeFalse();

            truncated = false;
            LaunchOutcome retried = await vm.AttachAsync(autostart: true, ct);

            retried.Success.Should().BeTrue();
            vm.StatusMessage.Should().Be("Ready");
            launcher.Calls.Should().ContainSingle();
            File.ReadAllBytes(launcher.Calls[0].Game.LocalPath).Should().Equal(payload);
            handler.CountPathPrefix("/api/roms/101/content/").Should().Be(2);
        }
        finally
        {
            cache.Delete(recursive: true);
        }
    }

    private static byte[] CreateSyntheticT64()
    {
        // One PRG directory entry containing only the two-byte BASIC end marker; no game data.
        byte[] image = new byte[98];
        Encoding.ASCII.GetBytes("C64 tape image file").CopyTo(image, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(32), 0x0101);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(34), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(36), 1);
        image[64] = 1;
        image[65] = 0x82;
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(66), 0x0801);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(68), 0x0803);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(72), 96);
        Encoding.ASCII.GetBytes("SYNTHETIC").CopyTo(image, 80);
        return image;
    }

    private sealed class CallbackGameLauncher(
        Func<AcquiredGame, MediaSlot, bool, CancellationToken, Task<LaunchOutcome>> launch) : IGameLauncher
    {
        public Task<LaunchOutcome> LaunchAsync(
            AcquiredGame game,
            MediaSlot slot,
            bool autostart,
            CancellationToken cancellationToken = default) => launch(game, slot, autostart, cancellationToken);
    }

    /// <summary>2026-12-12, FR-ROMM-LAUNCH-001 AC-LAUNCH-01/04/07: Preserve every T64 launch argument and payload assertion.</summary>
    private static void AssertT64LaunchInput(AcquiredGame game, MediaSlot slot, bool autostart,
        string cachedPath, byte[] payload)
    {
        game.LocalPath.Should().Be(cachedPath);
        game.Kind.Should().Be(MediaKind.Tape);
        slot.Should().Be(MediaSlot.Drive8);
        autostart.Should().BeTrue();
        File.ReadAllBytes(game.LocalPath).Should().Equal(payload);
    }
}
