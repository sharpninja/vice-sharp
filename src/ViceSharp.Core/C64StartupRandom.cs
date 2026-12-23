namespace ViceSharp.Core;

/// <summary>
/// Per-board x64sc random stream. Seed once and refresh the two VIC-II VSP
/// masks on each power request, including when VSP corruption is disabled.
/// 2026-11-26, TR-DET-001 ac-vice-random-stream. Match pinned VICE
/// lib.c, viciisc/vicii-cycle.c and ram.c.
/// </summary>
internal sealed class C64StartupRandom
{
    private readonly ViceStartupRandom _stream;

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. The original run seed.</summary>
    internal ulong Seed { get; private set; }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. State before the next draw.</summary>
    internal ulong State => _stream.State;

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. VIC-II safe VSP channels.</summary>
    internal byte VspChannels { get; private set; }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. VIC-II VSP line mask.</summary>
    internal byte VspLines { get; private set; }

    /// <summary>
    /// Create the stream once per machine with VICE's seed warmup.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    /// <param name="seed">The recorded or host-selected initial state.</param>
    internal C64StartupRandom(ulong seed)
    {
        Seed = seed;
        _stream = new ViceStartupRandom(seed);
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Source clock of the most recent power request.</summary>
    internal ulong? LastPowerUpClock { get; private set; }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Restore the captured continuation and its VSP masks.</summary>
    internal void Restore(ulong seed, ulong state, ulong lastPowerUpClock, byte vspChannels, byte vspLines)
    {
        Seed = seed;
        _stream.State = state;
        LastPowerUpClock = lastPowerUpClock;
        VspChannels = vspChannels;
        VspLines = vspLines;
    }

    /// <summary>
    /// Refresh the two VIC-II VSP masks and report whether main RAM should refill.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Pinned machine_powerup
    /// runs VIC-II initialization before applying its same-clock RAM guard.
    /// </summary>
    internal bool BeginPowerUp(ulong sourceClock)
    {
        VspChannels = (byte)(_stream.NextWord() >> 24);
        VspLines = (byte)(_stream.NextWord() >> 24);
        if (LastPowerUpClock == sourceClock)
            return false;

        LastPowerUpClock = sourceClock;
        return true;
    }

    /// <summary>
    /// Apply the default x64sc geometric bit spacing to physical main RAM.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    /// <param name="ram">RAM already initialized to VICE's base pattern.</param>
    internal void ApplyRamBitFlips(Span<byte> ram) => _stream.ApplyRamBitFlips(ram);

    /// <summary>
    /// Project one word to the inclusive integer range, in native draw order.
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. Matches lib_unsigned_rand(0, max).
    /// </summary>
    internal uint NextInclusive(uint maximum) => (uint)((_stream.NextWord() * ((ulong)maximum + 1)) >> 32);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
    /// Continue from the stream state observed after the pinned VICE load.
    /// </summary>
    internal void AdoptNativeState(ulong state) => _stream.State = state;
}
