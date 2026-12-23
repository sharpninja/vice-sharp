using System.Numerics;

namespace ViceSharp.Core;

/// <summary>
/// 2026-12-19, TR-DET-001 ac-vice-random-stream and ac-vic20-seeded-power-up-ram.
/// Shared VICE lib.c PCG stream and ram.c geometric RAM bit spacing.
/// </summary>
internal sealed class ViceStartupRandom
{
    private const ulong Multiplier = 6364136223846793005UL;
    private const double Uint32Scale = 1.0 / 4294967296.0;
    private static readonly double LogUnchangedBit = double.LogP1(-10.0 / 10000);

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Seed the stream and consume VICE's warm-up draw.</summary>
    internal ViceStartupRandom(ulong seed)
    {
        State = seed;
        NextWord();
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. The state for the next draw.</summary>
    internal ulong State { get; set; }

    /// <summary>2026-12-19, ac-vice-random-stream. Advance the PCG and project its old state.</summary>
    internal uint NextWord()
    {
        var prior = State;
        State = unchecked(Multiplier * prior + 1);
        var output = unchecked((uint)((prior ^ (prior >> 18)) >> 27));
        return BitOperations.RotateRight(output, (int)(prior >> 59));
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Flip only the positions selected by VICE's draws.</summary>
    internal void ApplyRamBitFlips(Span<byte> ram) => AdvanceRamFill(ram.Length, ram);

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Consume the same fill draws for disabled VFLI RAM.</summary>
    internal void DiscardRamFill(int byteCount) => AdvanceRamFill(byteCount, Span<byte>.Empty);

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Share draw order between mapped RAM and discarded VFLI.</summary>
    private void AdvanceRamFill(int byteCount, Span<byte> ram)
    {
        long nextBit = NextUnchangedBitCount();
        long bitCount = (long)byteCount * 8;
        while (nextBit < bitCount)
        {
            if (!ram.IsEmpty)
                ram[(int)(nextBit >> 3)] ^= (byte)(1U << (int)(nextBit & 7));
            nextBit += 1L + NextUnchangedBitCount();
        }
    }

    /// <summary>2026-12-19, ac-vice-random-stream. Project the draw to the unchanged bits before the next flip.</summary>
    private uint NextUnchangedBitCount() =>
        (uint)Math.Floor(double.LogP1(-NextWord() * Uint32Scale) / LogUnchangedBit);
}
