namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IVideoService
{
    ValueTask<GetVideoStatusResponse> GetVideoStatusAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<GetVideoFrameResponse> GetFrameAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);
}
