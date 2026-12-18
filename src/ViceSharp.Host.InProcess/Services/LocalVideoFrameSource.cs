using ViceSharp.Abstractions;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

/// <summary>
/// Pull-only video frame source: returns the latest committed framebuffer for a
/// session WITHOUT advancing the machine. Per the decoupling design
/// (docs/Decoupling.md), emulation is driven on the host's dedicated worker
/// thread (<see cref="EmulationPumpService"/>), so the UI render loop never
/// drives or blocks emulation.
///
/// The worker advances the CPU clock in sub-frame cycle slices, so to avoid
/// tearing the pull returns the last COMPLETE frame the worker committed at the
/// video chip's FrameCompleted boundary (<see cref="EmulatorRuntimeSession.CommitFrame"/>).
/// Until the first frame completes (a freshly created or stopped session) it falls
/// back to a live snapshot of the chip framebuffer under the session lock.
/// </summary>
/// <remarks>2026-12-12, TR-CYCLE-PACE-001 pull-does-not-advance. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed class LocalVideoFrameSource : ILocalVideoFrameSource
{
    private readonly EmulatorRuntimeRegistry _registry;
    private readonly Func<int, byte[]> _allocateFrame;

    public LocalVideoFrameSource(EmulatorRuntimeRegistry registry)
        : this(registry, static length => new byte[length])
    {
    }

    internal LocalVideoFrameSource(EmulatorRuntimeRegistry registry, Func<int, byte[]> allocateFrame)
    {
        ArgumentNullException.ThrowIfNull(registry);
        _registry = registry;
        _allocateFrame = allocateFrame;
    }

    /// <summary>2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume rejects a frame from a retired owner.</summary>
    public ValueTask<GetVideoFrameResponse> GetFrameAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(sessionId, out var session))
            return ValueTask.FromResult(new GetVideoFrameResponse(HostProtocolMapper.MissingSessionStatus(sessionId), null));

        // Lock-free: copy the emulation thread's last published frame. Never touches
        // the live chip or the emulation lock, so this cannot stall the worker.
        var committedLength = session.CommittedFrameByteLength;
        if (!session.IsFaultDetached && committedLength > 0)
        {
            var frame = _allocateFrame(committedLength);
            if (session.TryCopyLatestFrameInto(frame, out var width, out var height, out var cycle))
                return ValueTask.FromResult(new GetVideoFrameResponse(RpcStatus.Ok(), new VideoFrameDto(width, height, cycle, frame)));
        }

        // A fresh session may have no committed frame. Check retirement under the
        // session lock before looking up the chip or touching its live framebuffer.
        lock (session.SyncRoot)
        {
            if (!_registry.IsCurrent(session))
                return ValueTask.FromResult(new GetVideoFrameResponse(HostProtocolMapper.MissingSessionStatus(sessionId), null));

            if (session.Machine.Devices.GetByRole(DeviceRole.VideoChip) is not IVideoChip videoChip)
                return ValueTask.FromResult(new GetVideoFrameResponse(RpcStatus.Unavailable("The session has no video chip."), null));

            var frame = videoChip.FrameBuffer.ToArray();
            return ValueTask.FromResult(new GetVideoFrameResponse(
                RpcStatus.Ok(),
                new VideoFrameDto(videoChip.FrameWidth, videoChip.FrameHeight, session.Machine.GetState().Cycle, frame)));
        }
    }

    /// <remarks>Use the destination bytes only when the committed-frame copy succeeds.</remarks>
    public bool TryCopyFrameInto(string sessionId, Span<byte> destination, out int width, out int height, out long cycle)
    {
        width = 0;
        height = 0;
        cycle = 0;

        if (!_registry.TryGet(sessionId, out var session))
            return false;

        // Lock-free read of the emulation thread's published frame straight into the
        // caller's buffer (e.g. the WriteableBitmap). No allocation, no lock.
        return session.TryCopyLatestFrameInto(destination, out width, out height, out cycle);
    }

    public bool TryGetFrameGeometry(string sessionId, out int width, out int height, out int bufferLength)
    {
        width = 0;
        height = 0;
        bufferLength = 0;

        if (!_registry.TryGet(sessionId, out var session))
            return false;

        lock (session.SyncRoot)
        {
            if (!_registry.IsCurrent(session) || session.Machine.Devices.GetByRole(DeviceRole.VideoChip) is not IVideoChip video)
                return false;

            width = video.FrameWidth;
            height = video.FrameHeight;
            bufferLength = video.FrameBuffer.Length;
        }

        return width > 0 && height > 0 && bufferLength > 0;
    }
}
