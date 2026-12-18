using FluentAssertions;
using ViceSharp.Library.ViewModels;
using ViceSharp.RomM;
using Xunit;
using CsdbPkg = RomM.Client.Csdb;

namespace ViceSharp.Library.Tests.Csdb;

/// <summary>
/// FR-CSDB-001 (AC-CSDB-03). Use case: the co-located gateway ingests the selection through the
/// CSDb-to-RomM workflow (which writes the files then triggers a scan).
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
[Trait("Category", "Library")]
public sealed class LocalCsdbGatewayTests
{
    /// <summary>AC-CSDB-03: ingest maps the selection and requests the write-then-scan workflow.</summary>
    [Fact]
    [Trait("AC", "AC-CSDB-03")]
    public async Task Ingest_WritesThenScans()
    {
        var ct = TestContext.Current.CancellationToken;
        var workflow = new FakeCsdbWorkflow();
        var gateway = new LocalCsdbGateway(new FakeCsdbClient(), workflow);

        CsdbIngestResult result = await gateway.IngestAndScanAsync(
            new[] { new CsdbSelection(101, CsdbKind.Demo), new CsdbSelection(202, CsdbKind.Sid) },
            force: true,
            ct);

        workflow.LastScanAfter.Should().BeTrue();
        workflow.LastOptions!.Force.Should().BeTrue();
        workflow.LastSelections!.Select(s => s.CsdbId).Should().Equal(101, 202);
        workflow.LastSelections!.Select(s => s.Kind).Should().Equal(CsdbPkg.CsdbKind.Demo, CsdbPkg.CsdbKind.Sid);
        result.Ingested.Should().Be(2);
        result.Scanned.Should().BeTrue();
    }
}
