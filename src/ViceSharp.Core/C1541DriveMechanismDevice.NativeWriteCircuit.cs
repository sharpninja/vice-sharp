using System.Runtime.InteropServices;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

/// <remarks>Analyzer repair context (2026-12-12): FR-DRV-005 fr-drv-005-ac-1. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class C1541DriveMechanismDevice
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-write.
    /// Follow pinned rotation.c write mode. An embedded GCR surface owns its byte changes in memory.
    /// </summary>
    private NativeRotationCheckpoint AdvanceNativeComplexWrite(NativeRotationCheckpoint current, ulong clock, ulong ioLead)
    {
        var phase = current.Phase;
        var circuit = phase.Circuit;
        ulong remaining = CountNativeReferenceCycles(phase, clock, ioLead, out ulong lead);
        if (remaining == 0)
            return current with { Phase = phase with { Clock = clock, Circuit = circuit with { Lead = lead } } };

        bool hasGcr = !current.GcrTracks.IsDefaultOrEmpty;
        int slot = current.HalfTrack - C64Native1541MechanismContinuation.MinHalfTrack;
        var track = hasGcr ? current.GcrTracks[slot] : [];
        uint trackBits = (uint)track.Length * 8;
        uint cadence = Math.Max(1u, trackBits);
        uint bitCell = (uint)(96_000_000_000L / phase.Rpm + phase.WobbleFactor);
        uint accumulator = phase.Accumulator;
        uint head = current.HeadOffset;
        uint index = circuit.Index;
        uint readShift = phase.ReadShift;
        byte writeShift = phase.WriteShift;
        int bitCount = phase.BitCount;
        int ue7 = circuit.Ue7;
        int uf4 = circuit.Uf4;
        int soDelay = circuit.SoDelay;
        byte[]? rewritten = null;

        while (remaining > 0)
        {
            uint elapsed = NativeReferenceBatch(remaining, cadence, bitCell, accumulator, ue7, soDelay);
            ApplyNativeSoDelay(elapsed, ref soDelay);
            accumulator += cadence * elapsed;
            if (accumulator >= bitCell)
                accumulator -= bitCell;

            AdvanceNativeWriteShift(elapsed, current, phase, circuit, hasGcr, track, trackBits, cadence, index,
                ref ue7, ref uf4, ref readShift, ref head, ref rewritten, ref writeShift,
                ref accumulator, ref bitCount, ref soDelay);

            index += elapsed;
            remaining -= elapsed;
        }

        return current with
        {
            Phase = phase with
            {
                Clock = clock, Accumulator = accumulator, BitCount = bitCount, ReadShift = readShift, WriteShift = writeShift,
                Circuit = circuit with { Lead = lead, Index = index, Ue7 = ue7, Uf4 = uf4, SoDelay = soDelay }
            },
            HeadOffset = head,
            GcrTracks = rewritten is null
                ? current.GcrTracks
                : current.GcrTracks.SetItem(slot, ImmutableCollectionsMarshal.AsImmutableArray(rewritten)),
            GcrDirtyTrack = current.GcrDirtyTrack || rewritten is not null
        };
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: factor the original native circuit statements with explicit reference state and no allocations.</summary>
    private static void AdvanceNativeWriteShift(uint elapsed, NativeRotationCheckpoint current,
        C64Native1541RotationContinuation phase, C64Native1541ReferenceCircuit circuit, bool hasGcr,
        System.Collections.Immutable.ImmutableArray<byte> track, uint trackBits, uint cadence, uint index,
        ref int ue7, ref int uf4, ref uint readShift, ref uint head, ref byte[]? rewritten,
        ref byte writeShift, ref uint accumulator, ref int bitCount, ref int soDelay)
    {
        ue7 += (int)elapsed;
        if (ue7 == 16)
        {
            ue7 = circuit.Ue7Reload;
            uf4 = (uf4 + 1) & 0x0f;
            if ((uf4 & 3) == 2)
            {
                readShift = ((readShift << 1) & 0x3fe) | (uint)(((uf4 + 0x1c) >> 4) & 1);
                if (hasGcr)
                {
                    uint oldBit = head;
                    head = oldBit + 1 < trackBits ? oldBit + 1 : 0;
                    if (trackBits != 0)
                    {
                        rewritten ??= track.ToArray();
                        int position = (int)(oldBit >> 3);
                        int mask = 1 << (int)(~oldBit & 7);
                        rewritten[position] = (byte)((writeShift & 0x80) != 0
                            ? rewritten[position] | mask
                            : rewritten[position] & ~mask);
                    }
                }

                writeShift = (byte)(writeShift << 1);
                accumulator = cadence * 2;
                if (++bitCount == 8)
                {
                    bitCount = 0;
                    writeShift = phase.WriteLatch;
                    if ((current.ReadyMask & ByteReadyActiveBit) != 0)
                        soDelay = NativeByteReadyDelay(index, elapsed);
                }
            }
        }
    }
}
