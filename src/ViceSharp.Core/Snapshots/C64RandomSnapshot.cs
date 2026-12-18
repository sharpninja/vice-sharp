using System.Buffers.Binary;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// Seeded C64 random and processor-port continuation shared by managed replay
/// and version 4 machine files.
/// 2026-11-26, TR-DET-001 ac-vice-random-stream, FR-MOS6510-PORT-001 ac-06.
/// </summary>
internal sealed record C64RandomSnapshot(
    ulong Seed, ulong State, ulong LastPowerUpClock, byte VspChannels, byte VspLines,
    byte Direction, byte Data, byte OutputHistory, int FirstPin,
    C64ProcessorPortCharge.PinCharge[] Pins)
{
    private const int PinCount = 5;
    private const int PinBytes = sizeof(ulong) + 1;
    private const int HeaderBytes = 3 * sizeof(ulong) + 6;

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Size of the v4 continuation block.</summary>
    internal const int ByteCount = HeaderBytes + PinCount * PinBytes;

    /// <summary>
    /// Write the recorded seed, current state, raw latches and five pin samples.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    internal void Write(Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(destination, Seed);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[8..], State);
        BinaryPrimitives.WriteUInt64LittleEndian(destination[16..], LastPowerUpClock);
        destination[24] = VspChannels;
        destination[25] = VspLines;
        destination[26] = Direction;
        destination[27] = Data;
        destination[28] = OutputHistory;
        destination[29] = (byte)FirstPin;
        for (var index = 0; index < PinCount; index++)
        {
            var offset = HeaderBytes + index * PinBytes;
            var charge = Pins[index];
            BinaryPrimitives.WriteUInt64LittleEndian(destination[offset..], charge.Deadline);
            destination[offset + 8] = (byte)((charge.Active ? 1 : 0) | (charge.High ? 2 : 0));
        }
    }

    /// <summary>
    /// Read and validate a complete continuation block before any machine update.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    internal static C64RandomSnapshot Read(ReadOnlySpan<byte> source)
    {
        if (source.Length != ByteCount || source[29] is not (3 or 6))
            throw new ArgumentException("Invalid C64 random snapshot header.", nameof(source));

        var firstPin = source[29];
        var pins = new C64ProcessorPortCharge.PinCharge[PinCount];
        for (var index = 0; index < pins.Length; index++)
        {
            var offset = HeaderBytes + index * PinBytes;
            var deadline = BinaryPrimitives.ReadUInt64LittleEndian(source[offset..]);
            var flags = source[offset + 8];
            if (flags is not (0 or 1 or 3) || (index + 3 < firstPin && (deadline != 0 || flags != 0)))
                throw new ArgumentException("Invalid C64 processor-port charge in snapshot.", nameof(source));
            pins[index] = new(deadline, High: (flags & 2) != 0, Active: (flags & 1) != 0);
        }

        return new(BinaryPrimitives.ReadUInt64LittleEndian(source), BinaryPrimitives.ReadUInt64LittleEndian(source[8..]),
            BinaryPrimitives.ReadUInt64LittleEndian(source[16..]), source[24], source[25],
            source[26], source[27], source[28], firstPin, pins);
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Compare captured state and pin contents for replay.</summary>
    internal static bool SameState(C64RandomSnapshot? left, C64RandomSnapshot? right) =>
        left is null ? right is null
        : right is not null
            && left.Seed == right.Seed && left.State == right.State
            && left.LastPowerUpClock == right.LastPowerUpClock
            && left.VspChannels == right.VspChannels && left.VspLines == right.VspLines
            && left.Direction == right.Direction && left.Data == right.Data
            && left.OutputHistory == right.OutputHistory && left.FirstPin == right.FirstPin
            && left.Pins.AsSpan().SequenceEqual(right.Pins);
}
