using FluentAssertions;
using ViceSharp.Library.ViewModels;
using ViceSharp.RomM;
using Xunit;
using CsdbPkg = RomM.Client.Csdb;

namespace ViceSharp.Library.Tests.Csdb;

/// <summary>A CSDb search client that returns nothing (search is not exercised by this test).</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeCsdbClient : CsdbPkg.ICsdbClient
{
    public Task<IReadOnlyList<CsdbPkg.CsdbSearchHit>> SearchAsync(CsdbPkg.CsdbSearchRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CsdbPkg.CsdbSearchHit>>(Array.Empty<CsdbPkg.CsdbSearchHit>());

    public Task<CsdbPkg.CsdbReleaseDetail> GetReleaseAsync(int csdbId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<CsdbPkg.CsdbSidDetail> GetSidAsync(int csdbId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<(byte[] Data, string? FileName)> DownloadBytesAsync(string url, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
