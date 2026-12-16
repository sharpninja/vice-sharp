using FluentAssertions;
using ViceSharp.Library.ViewModels;
using Xunit;

namespace ViceSharp.Library.Tests.Csdb;

/// <summary>An in-memory <see cref="ICsdbGateway"/> that records ingest calls.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeCsdbGateway : ICsdbGateway
{
    public List<CsdbHit> Hits { get; } = new();

    public List<IReadOnlyList<CsdbSelection>> IngestCalls { get; } = new();

    public Task<IReadOnlyList<CsdbHit>> SearchAsync(
        string query,
        IReadOnlyList<CsdbKind>? kinds,
        int limit,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CsdbHit>>(Hits.ToList());

    public Task<CsdbIngestResult> IngestAndScanAsync(
        IReadOnlyList<CsdbSelection> selections,
        bool force,
        CancellationToken cancellationToken = default)
    {
        IngestCalls.Add(selections);
        return Task.FromResult(new CsdbIngestResult(selections.Count, 0, 0, Scanned: true));
    }
}
