using ViceSharp.Abstractions;

namespace ViceSharp.Core;

public sealed class InterruptLine : IInterruptLine
{
    private readonly HashSet<DeviceId> _sources = new();
    private bool _risingEdge;
    private long? _assertClock;
    private bool _fallingEdge;
    private long? _releaseClock;

    public bool IsAsserted => _sources.Count > 0;
    public InterruptType Type { get; }

    public InterruptLine(InterruptType type)
    {
        Type = type;
    }

    public void Assert(IInterruptSource source) => AssertCore(source, null);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Retain the device's assertion clock for the combined bus line.
    /// </summary>
    public void Assert(IInterruptSource source, long sourceClock) => AssertCore(source, sourceClock);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Record a new combined IRQ assertion or the first unobserved NMI edge.
    /// </summary>
    private void AssertCore(IInterruptSource source, long? sourceClock)
    {
        if (_sources.Add(source.SourceId) && _sources.Count == 1 && (!_risingEdge || Type != InterruptType.Nmi))
        {
            _risingEdge = true;
            _assertClock = sourceClock;
            _fallingEdge = false;
            _releaseClock = null;
        }
    }

    public void Release(IInterruptSource source) => ReleaseCore(source, null);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-06.
    /// Retain the source clock when the final source releases.
    /// </summary>
    public void Release(IInterruptSource source, long sourceClock) => ReleaseCore(source, sourceClock);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06.
    /// A release changes the combined line only after its last active source releases.
    /// </summary>
    private void ReleaseCore(IInterruptSource source, long? sourceClock)
    {
        if (_sources.Remove(source.SourceId) && _sources.Count == 0)
        {
            _fallingEdge = true;
            _releaseClock = sourceClock;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Reset both line edges and their stamps.
    /// </summary>
    public void Clear()
    {
        _sources.Clear();
        AcknowledgeRisingEdge();
        _fallingEdge = false;
        _releaseClock = null;
    }

    /// <summary>
    /// Consumes a combined-line 0 to 1 edge (VICE <c>nirq</c> 0 to 1).
    /// Same-cycle Release then Assert still reports the edge even if
    /// <see cref="IsAsserted"/> is true at poll time.
    /// </summary>
    public bool ConsumeRisingEdge() => ConsumeRisingEdge(out _);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Return the source clock even if the line has since released.
    /// </summary>
    internal bool ConsumeRisingEdge(out long? sourceClock)
    {
        var pending = _risingEdge;
        sourceClock = _assertClock;
        AcknowledgeRisingEdge();
        return pending;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-06.
    /// Consume the last combined release since the assertion.
    /// </summary>
    internal bool ConsumeFallingEdge(out long? sourceClock)
    {
        var pending = _fallingEdge;
        sourceClock = _releaseClock;
        _fallingEdge = false;
        _releaseClock = null;
        return pending;
    }

    /// <summary>
    /// Drops a 0-to-1 edge without releasing the line. Replay already
    /// recorded when that edge happened.
    /// </summary>
    internal void AcknowledgeRisingEdge()
    {
        _risingEdge = false;
        _assertClock = null;
    }

    // Clock snapshots preserve the physical combined line as well as its
    // unconsumed edge; replaying chip registers cannot reconstruct either.
    internal bool PendingRisingEdge => _risingEdge;
    internal uint[] CaptureSources() => _sources.Select(source => source.Value).Order().ToArray();

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply.
    /// Restore one source like interrupt_restore_irq, without creating a new combined-line edge.
    /// </summary>
    internal void RestoreSource(IInterruptSource source, bool asserted)
    {
        if (asserted)
            _sources.Add(source.SourceId);
        else
            _sources.Remove(source.SourceId);
    }

    internal void RestoreSources(ReadOnlySpan<uint> sources, bool risingEdge)
    {
        Clear();
        foreach (var source in sources)
            _sources.Add(new DeviceId(source));
        _risingEdge = risingEdge;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06 and FR-SNP-003.
    /// Physical sources and any edge that has yet to be consumed by the staged clock.
    /// </summary>
    internal sealed record ReplayState(uint[] Sources, bool Rising, long? AssertClock, bool Falling, long? ReleaseClock);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Capture raw edges with their source stamps.
    /// </summary>
    internal ReplayState CaptureReplayState() =>
        new(CaptureSources(), _risingEdge, _assertClock, _fallingEdge, _releaseClock);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Restore physical sources without emitting new edges.
    /// </summary>
    internal void RestoreReplayState(ReplayState state)
    {
        RestoreSources(state.Sources, state.Rising);
        _assertClock = state.AssertClock;
        _fallingEdge = state.Falling;
        _releaseClock = state.ReleaseClock;
    }
}
