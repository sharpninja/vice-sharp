namespace ViceSharp.Abstractions;

/// <remarks>2026-12-12: Declaration copied from IViceNative.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct NativeVicState
{
    public uint Cycle { get; init; }
    public ushort RasterLine { get; init; }
    public byte RasterCycle { get; init; }
    public byte BadLine { get; init; }
    public byte DisplayState { get; init; }
    public byte SpriteDma { get; init; }

    /// <summary>
    /// Snapshot of the 64-byte VIC-II register file ($D000-$D03F) as the native
    /// shim sees it, with $D019 reflecting the live IRQ latch. Used to seed a
    /// managed VIC for snapshot-resume lockstep diagnostics. May be null if the
    /// binding did not populate it.
    /// </summary>
    public byte[]? Registers { get; init; }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001: the .vsf VIC-II module's allow_bad_lines latch
    /// (DEN seen at line $30). Gates check_badline and therefore every badline
    /// BA-low CPU stall for the remainder of the frame; must be seeded when
    /// resuming a managed VIC from a mid-frame snapshot.
    /// </summary>
    public byte AllowBadLines { get; init; }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001: the .vsf VIC-II module's display/idle g-access
    /// state (vicii.idle_state).
    /// </summary>
    public byte IdleState { get; init; }
}
