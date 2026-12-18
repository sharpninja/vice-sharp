using System.Linq;
using ViceSharp.Abstractions;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// Reconstructs RAM as it was at a past captured tick by reverse-applying the write-deltas
/// of every later tick onto a copy of the current (paused) memory image.
/// </summary>
/// <remarks>2026-12-12, FR-HOST-005 ac-06. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public static class TickHistoryReconstruction
{
    /// <summary>
    /// Mutates <paramref name="image"/> (the current memory, 64 KiB) in place so it reflects
    /// memory as it was immediately after <c>ticks[targetIndex]</c> completed: for every tick
    /// newer than the target, undo its writes (newest first, and in reverse order within a
    /// tick) by restoring each address's old byte.
    /// </summary>
    public static void ReconstructInto(Span<byte> image, IReadOnlyList<TickRecord> ticks, int targetIndex)
    {
        ArgumentNullException.ThrowIfNull(ticks);
        if (targetIndex < 0 || targetIndex >= ticks.Count)
            throw new ArgumentOutOfRangeException(nameof(targetIndex));

        for (var i = ticks.Count - 1; i > targetIndex; i--)
        {
            var writes = ticks[i].Writes;
            for (var w = writes.Length - 1; w >= 0; w--)
                image[writes[w].Address] = writes[w].OldValue;
        }
    }
}
