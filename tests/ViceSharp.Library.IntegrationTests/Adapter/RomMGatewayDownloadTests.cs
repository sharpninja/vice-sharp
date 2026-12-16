using System.Net.Http;
using FluentAssertions;
using ViceSharp.Library.ViewModels;
using ViceSharp.RomM;
using Xunit;

namespace ViceSharp.Library.Tests.Adapter;

/// <summary>
/// FR-ROMM-LAUNCH-001 (AC-LAUNCH-01). Use case: the adapter streams a ROM to the cache under
/// <c>{romId}/{fileName}</c>, reports progress, and reuses an identical cached file without a second
/// download.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Global best practice4.3/4.6. Preserve existing requirement documentation, case names, inputs, assertions, ordering and lifetimes while separating real filesystem/repository integration from isolated unit cases. No acceptance state changes.</remarks>
[Trait("Category", "Integration")]
[Trait("LibraryLane", "Local")]
[Trait("Category", "Library")]
public sealed class RomMGatewayDownloadTests
{
    private sealed class SyncProgress : IProgress<double>
    {
        public List<double> Values { get; } = new();

        public void Report(double value) => Values.Add(value);
    }

    /// <summary>AC-LAUNCH-01: streams to the cache, reports progress, and reuses on a size match.</summary>
    [Fact]
    [Trait("AC", "AC-LAUNCH-01")]
    public async Task Streams_Reuses_Progress()
    {
        byte[] payload = Enumerable.Range(0, 1000).Select(i => (byte)(i % 256)).ToArray();

        HttpResponseMessage Router(HttpRequestMessage req) =>
            req.RequestUri!.AbsolutePath.StartsWith("/api/roms/101/content/", StringComparison.Ordinal)
                ? FakeRomMHandler.Bytes(payload)
                : RomMFixtures.DefaultRouter(req);

        var handler = new FakeRomMHandler(Router);
        await using var client = RomMFixtures.Client(handler);
        var gateway = new RomMLibraryGateway(client);

        var ct = TestContext.Current.CancellationToken;
        string cacheDir = Path.Combine(Path.GetTempPath(), "vs-romm-tests", Guid.NewGuid().ToString("N", global::System.Globalization.CultureInfo.CurrentCulture));
        try
        {
            var progress = new SyncProgress();
            AcquiredGame game = await gateway.DownloadAsync(101, "boulderdash.d64", payload.Length, cacheDir, progress, ct);

            game.LocalPath.Should().Be(Path.Combine(cacheDir, "101", "boulderdash.d64"));
            game.Kind.Should().Be(MediaKind.Disk);
            File.ReadAllBytes(game.LocalPath).Should().Equal(payload);

            progress.Values.Should().NotBeEmpty();
            progress.Values[^1].Should().Be(1.0);
            progress.Values.Should().OnlyContain(v => v >= 0.0 && v <= 1.0);

            handler.CountPathPrefix("/api/roms/101/content/").Should().Be(1);

            // Reuse: a second call with the same expected size finds the cached file and does not re-download.
            AcquiredGame reused = await gateway.DownloadAsync(101, "boulderdash.d64", payload.Length, cacheDir, new SyncProgress(), ct);
            handler.CountPathPrefix("/api/roms/101/content/").Should().Be(1);
            reused.LocalPath.Should().Be(game.LocalPath);
        }
        finally
        {
            if (Directory.Exists(cacheDir))
            {
                Directory.Delete(cacheDir, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("../escape.d64")]
    [InlineData("subdir/escape.d64")]
    [InlineData(@"C:\escape.d64")]
    public async Task RejectsFileNamesOutsideRomCache(string fileName)
    {
        var handler = new FakeRomMHandler(_ => FakeRomMHandler.Bytes(new byte[] { 1 }));
        await using var client = RomMFixtures.Client(handler);
        var gateway = new RomMLibraryGateway(client);
        DirectoryInfo dir = Directory.CreateTempSubdirectory("vs-romm-path");

        try
        {
            Func<Task> act = async () =>
                await (gateway.DownloadAsync(101, fileName, 1, dir.FullName, cancellationToken: TestContext.Current.CancellationToken)).ConfigureAwait(true);

            await act.Should().ThrowAsync<ArgumentException>();
            Directory.GetFiles(dir.FullName, "*", SearchOption.AllDirectories).Should().BeEmpty();
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task TruncatedDownload_DoesNotPublishPartialCacheEntry()
    {
        var handler = new FakeRomMHandler(_ => FakeRomMHandler.Bytes(new byte[] { 1, 2, 3 }));
        await using var client = RomMFixtures.Client(handler);
        var gateway = new RomMLibraryGateway(client);
        DirectoryInfo dir = Directory.CreateTempSubdirectory("vs-romm-truncated");

        try
        {
            Func<Task> act = async () =>
                await (gateway.DownloadAsync(101, "short.d64", 10, dir.FullName, cancellationToken: TestContext.Current.CancellationToken)).ConfigureAwait(true);

            await act.Should().ThrowAsync<InvalidDataException>();
            File.Exists(Path.Combine(dir.FullName, "101", "short.d64")).Should().BeFalse();
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
