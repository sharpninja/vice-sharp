namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface ICaptureService
{
    ValueTask<GetCaptureCapabilitiesResponse> GetCaptureCapabilitiesAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<StartCaptureResponse> StartCaptureAsync(
        StartCaptureRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<StopCaptureResponse> StopCaptureAsync(
        StopCaptureRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<CaptureFrameResponse> CaptureFrameAsync(
        CaptureFrameRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<ListCapturesResponse> ListCapturesAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default);
}
