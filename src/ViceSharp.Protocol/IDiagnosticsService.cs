namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IDiagnosticsService
{
    ValueTask<GetHostInfoResponse> GetHostInfoAsync(CancellationToken cancellationToken = default);

    ValueTask<ListSessionsResponse> ListSessionsAsync(CancellationToken cancellationToken = default);

    ValueTask<GetCurrentSessionResponse> GetCurrentSessionAsync(CancellationToken cancellationToken = default);

    ValueTask<PerformanceSnapshotResponse> GetPerformanceSnapshotAsync(
        PerformanceSnapshotRequest request,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<PerformanceSnapshotResponse> WatchPerformanceAsync(
        WatchPerformanceRequest request,
        CancellationToken cancellationToken = default);
}
