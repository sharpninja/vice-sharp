using ViceSharp.Abstractions;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

/// <remarks>2026-12-12, TR-CYCLE-PACE-001 pull-does-not-advance. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public interface ILocalVideoFrameSource
{
    ValueTask<GetVideoFrameResponse> GetFrameAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Zero-allocation, lock-free frame read for in-process UI rendering: copies the
    /// emulation thread's latest published frame directly into <paramref name="destination"/>
    /// (e.g. a WriteableBitmap's locked buffer). Returns false when the session is
    /// unknown, has no video chip, has not yet published a frame, or the destination
    /// is too small. The UI never touches the emulation lock via this path, so the
    /// render pull cannot stall the emulation thread (FR-1132, BUG-THROTTLE-001).
    /// </summary>
    bool TryCopyFrameInto(string sessionId, Span<byte> destination, out int width, out int height, out long cycle);

    /// <summary>
    /// Reports the session video-chip canvas size so an in-process UI can size its
    /// pull buffer before (or after) a copy fails because the destination was too
    /// small. Geometry is available as soon as the session has a video chip.
    /// </summary>
    /// <param name="sessionId">The session whose video geometry is requested.</param>
    /// <param name="width">Canvas width in pixels on success; otherwise 0.</param>
    /// <param name="height">Canvas height in pixels on success; otherwise 0.</param>
    /// <param name="bufferLength">BGRA byte length on success; otherwise 0.</param>
    /// <returns>
    /// <c>true</c> when the session exists and has a video chip with a positive canvas;
    /// otherwise <c>false</c>.
    /// </returns>
    bool TryGetFrameGeometry(string sessionId, out int width, out int height, out int bufferLength);
}
