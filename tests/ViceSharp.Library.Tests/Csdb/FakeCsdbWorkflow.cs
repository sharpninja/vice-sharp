using FluentAssertions;
using ViceSharp.Library.ViewModels;
using ViceSharp.RomM;
using Xunit;
using CsdbPkg = RomM.Client.Csdb;

namespace ViceSharp.Library.Tests.Csdb;

/// <summary>A CSDb-to-RomM workflow that records the ingest call and returns an all-ok result.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeCsdbWorkflow : CsdbPkg.ICsdbRomMWorkflow
{
    public IReadOnlyList<CsdbPkg.CsdbSelection>? LastSelections { get; private set; }

    public bool LastScanAfter { get; private set; }

    public CsdbPkg.CsdbIngestOptions? LastOptions { get; private set; }

    public Task<CsdbPkg.CsdbIngestAndScanResult> IngestSelectedAsync(
        IReadOnlyList<CsdbPkg.CsdbSelection> selections,
        bool scanAfterIngest = true,
        CsdbPkg.CsdbIngestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        LastSelections = selections;
        LastScanAfter = scanAfterIngest;
        LastOptions = options;

        var items = selections
            .Select(s => new CsdbPkg.CsdbIngestItemResult(s.CsdbId, s.Kind, "title", "ok", Array.Empty<string>()))
            .ToList();
        var ingest = new CsdbPkg.CsdbIngestResult("job1", selections.Count, items);
        return Task.FromResult(new CsdbPkg.CsdbIngestAndScanResult(ingest, scanAfterIngest, scanAfterIngest));
    }
}
