using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

/// <remarks>Analyzer repair context (2026-12-12): FR-DRV-005 fr-drv-005-ac-1. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class C1541DriveMechanismDevice
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
    /// Advance the VICE GCR read circuit, including the delayed SO edge.
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Feed the same pinned
    /// reference circuit with raw GCR bits when a track is installed.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a. Publish the completed byte to the native data port latch.
    /// </summary>
    /// <param name="phase">The saved rotational phase and reference circuit.</param>
    /// <param name="clock">The requesting drive CPU clock.</param>
    /// <param name="ioLead">Additional reference clocks for the mapped access.</param>
    /// <param name="readyMask">The physical motor and byte-ready gates.</param>
    /// <param name="track">Raw bytes for the current half-track, or an empty span.</param>
    /// <param name="hasGcrImage">Whether a GCR disk is installed, even if the half-track is empty.</param>
    /// <param name="headOffset">The next bit position on the current half-track.</param>
    /// <returns>The advanced rotational phase and reference circuit.</returns>
    internal C64Native1541RotationContinuation AdvanceNativeComplexRead(C64Native1541RotationContinuation phase,
        ulong clock, ulong ioLead, byte readyMask, ReadOnlySpan<byte> track, bool hasGcrImage, ref uint headOffset)
    {
        var circuit = phase.Circuit;
        ulong referenceCycles = CountNativeReferenceCycles(phase, clock, ioLead, out ulong lead);
        if (referenceCycles == 0)
            return phase with { Clock = clock, Circuit = circuit with { Lead = lead } };

        uint accumulator = phase.Accumulator;
        var bitCell = (uint)(96_000_000_000L / phase.Rpm + phase.WobbleFactor);
        var trackBits = (uint)track.Length * 8;
        uint cadence = Math.Max(1u, trackBits);
        int bitCount = phase.BitCount;
        uint readShift = phase.ReadShift;
        byte writeShift = phase.WriteShift;
        uint index = circuit.Index;
        uint noFlux = circuit.NoFluxCounter;
        uint noise = circuit.NoiseState;
        int ue7 = circuit.Ue7;
        int uf4 = circuit.Uf4;
        int soDelay = circuit.SoDelay;
        int filterCounter = circuit.FilterCounter;
        int filter = circuit.FilterState;
        int previousFilter = circuit.PreviousFilterState;
        int writeFlux = circuit.WriteFlux;

        // rotation.c:381-492 groups reference clocks only until a circuit event can occur.
        while (referenceCycles > 0)
        {
            uint elapsed = NativeReferenceBatch(referenceCycles, cadence, bitCell, accumulator, ue7, soDelay);
            if (filterCounter < 40)
                elapsed = Math.Min(elapsed, (uint)(40 - filterCounter));
            if (noFlux > 0)
                elapsed = Math.Min(elapsed, noFlux);
            ApplyNativeSoDelay(elapsed, ref soDelay);

            AdvanceNativeReadFilter(elapsed, circuit, ref filterCounter, ref previousFilter, filter, ref ue7, ref uf4, ref noFlux, ref noise);

            AdvanceNativeReadShift(elapsed, circuit, readyMask, index, ref ue7, ref uf4, ref readShift, ref writeFlux, ref writeShift, ref bitCount, ref soDelay);

            accumulator += cadence * elapsed;
            AdvanceNativeReadHead(ref accumulator, bitCell, hasGcrImage, track, trackBits, ref headOffset, ref filterCounter, ref filter);

            index += elapsed;
            referenceCycles -= elapsed;
        }

        return phase with
        {
            Clock = clock, Accumulator = accumulator, BitCount = bitCount, ReadShift = readShift, WriteShift = writeShift,
            Circuit = circuit with
            {
                Lead = lead, Index = index, NoFluxCounter = noFlux, NoiseState = noise, Ue7 = ue7, Uf4 = uf4,
                SoDelay = soDelay, FilterCounter = filterCounter, FilterState = filter,
                PreviousFilterState = previousFilter, WriteFlux = writeFlux
            }
        };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
    /// Continue the drive circuit's pinned xorshift state when the filtered-flux countdown expires.
    /// </summary>
    private static uint NextNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: factor the original native circuit statements with explicit reference state and no allocations.</summary>
    private static void AdvanceNativeReadFilter(uint elapsed, C64Native1541ReferenceCircuit circuit,
        ref int filterCounter, ref int previousFilter, int filter, ref int ue7, ref int uf4,
        ref uint noFlux, ref uint noise)
    {
        filterCounter += (int)elapsed;
        if (filterCounter >= 40 && previousFilter != filter)
        {
            previousFilter = filter;
            ue7 = circuit.Ue7Reload;
            uf4 = 0;
            noFlux = ((NextNoise(ref noise) >> 16) % 31) + 289;
        }
        else if ((noFlux = unchecked(noFlux - elapsed)) == 0)
        {
            ue7 = circuit.Ue7Reload;
            uf4 = 0;
            noFlux = ((NextNoise(ref noise) >> 16) % 367) + 33;
        }
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: factor the original native circuit statements with explicit reference state and no allocations.</summary>
    private void AdvanceNativeReadShift(uint elapsed, C64Native1541ReferenceCircuit circuit, byte readyMask, uint index,
        ref int ue7, ref int uf4, ref uint readShift, ref int writeFlux, ref byte writeShift,
        ref int bitCount, ref int soDelay)
    {
        ue7 += (int)elapsed;
        if (ue7 == 16)
        {
            ue7 = circuit.Ue7Reload;
            uf4 = (uf4 + 1) & 0x0f;
            if ((uf4 & 3) == 2)
            {
                readShift = ((readShift << 1) & 0x3fe) | (uint)(((uf4 + 0x1c) >> 4) & 1);
                writeFlux = writeShift & 0x80;
                writeShift = (byte)(writeShift << 1);
                if (readShift == 0x3ff)
                    bitCount = 0;
                else if (++bitCount == 8)
                {
                    bitCount = 0;
                    writeShift = (byte)readShift;
                    _nativeGcrReadLatch = writeShift;
                    if ((readyMask & ByteReadyActiveBit) != 0)
                        soDelay = NativeByteReadyDelay(index, elapsed);
                }
            }
        }
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: factor the original native circuit statements with explicit reference state and no allocations.</summary>
    private static void AdvanceNativeReadHead(ref uint accumulator, uint bitCell, bool hasGcrImage,
        ReadOnlySpan<byte> track, uint trackBits, ref uint headOffset, ref int filterCounter, ref int filter)
    {
        if (accumulator >= bitCell)
        {
            accumulator -= bitCell;
            if (hasGcrImage)
            {
                uint oldBit = headOffset;
                headOffset = oldBit + 1 < trackBits ? oldBit + 1 : 0;
                if (trackBits != 0 && ((track[(int)(oldBit >> 3)] >> (int)(~oldBit & 7)) & 1) != 0)
                {
                    filterCounter = 39;
                    filter ^= 1;
                }
            }
        }
    }
}
