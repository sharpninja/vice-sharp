using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;

namespace ViceSharp.Library.Tests.Browse;

/// <summary>An in-memory <see cref="IRomMLibraryGateway"/> that pages a backing list and records calls.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeLibraryGateway : IRomMLibraryGateway
{
    private readonly List<RomTile> _backing;
    private readonly IReadOnlyDictionary<string, int> _charIndex;
    private readonly IReadOnlyDictionary<string, int> _platformIds;

    public FakeLibraryGateway(
        IEnumerable<RomTile>? backing = null,
        IReadOnlyDictionary<string, int>? charIndex = null,
        IReadOnlyDictionary<string, int>? platformIds = null)
    {
        _backing = backing?.ToList() ?? new List<RomTile>();
        _charIndex = charIndex ?? new Dictionary<string, int>(global::System.StringComparer.Ordinal);
        _platformIds = platformIds ?? new Dictionary<string, int>(global::System.StringComparer.Ordinal) { ["c64"] = 15, ["c128"] = 20 };
    }

    public List<string> ResolveCalls { get; } = new();

    public List<LibraryQuery> BrowseCalls { get; } = new();

    public Task<int> ResolvePlatformIdAsync(string slug, CancellationToken cancellationToken = default)
    {
        ResolveCalls.Add(slug);
        return Task.FromResult(_platformIds.TryGetValue(slug, out int id) ? id : 15);
    }

    public Task<LibraryPage> BrowseAsync(LibraryQuery query, CancellationToken cancellationToken = default)
    {
        BrowseCalls.Add(query);
        var items = _backing.Skip(query.Offset).Take(query.Limit).ToList();
        return Task.FromResult(new LibraryPage(items, _backing.Count, query.Offset, _charIndex));
    }

    public Task<RomDetail> GetRomAsync(int romId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new RomDetail(romId, "n", null, "c64", null, Array.Empty<RomFile>(), Array.Empty<int>()));

    public Task<AcquiredGame> DownloadAsync(
        int romId,
        string fileName,
        long expectedSizeBytes,
        string cacheDir,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        progress?.Report(0.5);
        progress?.Report(1.0);
        MediaKind kind = MediaExtensionMap.Resolve(fileName)?.Kind ?? MediaKind.Program;
        return Task.FromResult(new AcquiredGame(Path.Combine(cacheDir, romId.ToString(global::System.Globalization.CultureInfo.CurrentCulture), fileName), fileName, kind));
    }
}
