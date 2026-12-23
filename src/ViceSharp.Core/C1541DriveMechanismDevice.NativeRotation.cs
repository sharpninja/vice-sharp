using System.Collections.Immutable;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

public sealed partial class C1541DriveMechanismDevice
{
    private const byte ByteReadyActiveBit = 0x02;

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-a. Reference-clock I/O lead from pinned rotation.h.</summary>
    private const ulong NativeBusReadDelay = 14;

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-a. Media transition intervals from pinned drive.h.</summary>
    private const ulong NativeDetachDelay = 600_000;
    private const ulong NativeReplaceDelay = 1_200_000;
    private const ulong NativeAttachDelay = 1_800_000;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
    /// The installed rotational position and effective VIA2 pin gates.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Carry the device-owned raw image and bit cursor.
    /// 2026-11-27, ac-c64-native-c1541-gcr-write. Retain in-memory raw writes and the active dirty-track state.
    /// </summary>
    internal sealed record NativeRotationCheckpoint(C64Native1541RotationContinuation Phase, bool ReadMode, byte ReadyMask,
        ImmutableArray<ImmutableArray<byte>> GcrTracks, int HalfTrack, uint HeadOffset, bool? ReadOnly, bool GcrDirtyTrack = false);

    private NativeRotationCheckpoint? _nativeRotation;

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation. Clock of the owning drive.</summary>
    internal SystemClock? SourceClock { private get; init; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
    /// Advance the prior rotation before committing the effect of the new CA2 and CB2 gates.
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Use the shared live-rotation dispatch.
    /// </summary>
    private void ApplyNativeControlWrite(byte pcr, byte acr)
    {
        if (_nativeRotation is not { } current || SourceClock is not { } clock)
            return;

        var advanced = AdvanceNativeRotation(current, clock.CpuBusSourceClock, 0);

        // VICE viacore_store drives CA2 high except in manual-low mode.
        byte ready = (pcr & 0x0e) == 0x0c ? (byte)0 : ByteReadyActiveBit;
        byte readyMask = (byte)((current.ReadyMask & ~ByteReadyActiveBit) | ready);
        if (readyMask != current.ReadyMask)
            FlushPendingByteReadyEdge();

        // VICE drives CB2 high in input mode. Shift-register mode owns CB2 when active.
        bool readMode = (acr & 0x1c) == 0 ? (pcr & 0xe0) != 0xc0 : current.ReadMode;
        _nativeRotation = advanced with { ReadMode = readMode, ReadyMask = readyMask };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
    /// Advance the restored circuit to the Port B read including VICE's reference-clock I/O lead.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a. Both mapped ports use the same fixed I/O lead.
    /// </summary>
    private void AdvanceNativePortBRead()
    {
        if (_nativeRotation is { } current && SourceClock is { } clock)
            _nativeRotation = AdvanceNativeRotation(current, clock.CpuBusSourceClock, NativeBusReadDelay);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-branch-so.
    /// Rotate at the drive CPU's V-dependent branch sample and deliver any pending SO edge.
    /// 2026-11-27, ac-c64-native-c1541-status-so. Use the same source-clock operation for PHP.
    /// 2026-12-18, FR-MOS6502-OP-BVC-REL-001 ac-1541-overflow-input.
    /// Sample the source timestamp even when the branch calls after closing FETCH.
    /// </summary>
    internal void SampleNativeOverflowInput()
    {
        if (_nativeRotation is not { } current || SourceClock is not { } clock)
            return;

        _nativeRotation = AdvanceNativeRotation(current, (ulong)Math.Max(0, clock.TotalCycles - 1), 0);
        FlushPendingByteReadyEdge();
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-status-so.
    /// Clock the mechanism through the dummy fetch and drop its pending edge while preserving the ready level.
    /// 2026-11-27, ac-c64-native-c1541-bit-so. Apply at the BIT data-read clock when operand bit six is clear.
    /// 2026-11-27, ac-c64-native-c1541-immediate-so. Apply when the drive arithmetic result clears V.
    /// 2026-11-27, ac-c64-native-c1541-mapped-alu-so. Use the same discard at the end of mapped ADC and SBC.
    /// 2026-11-27, ac-c64-native-c1541-rmw-alu-so. Use elapsed cycles for both Phi2 and post-clock ALU callbacks.
    /// </summary>
    internal void DiscardNativeOverflowEdge()
    {
        if (_nativeRotation is not { } current || SourceClock is not { } clock)
            return;

        _nativeRotation = AdvanceNativeRotation(current, (ulong)clock.TotalCycles, 0);
        _byteReadyEdge = false;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
    /// Select the installed no-media phase and keep motor-off accesses idle.
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Use the same reference circuit for the empty surface.
    /// 2026-11-27, ac-c64-native-c1541-gcr-write. Clock the write shifter and update the owned raw surface in write mode.
    /// </summary>
    private NativeRotationCheckpoint AdvanceNativeRotation(NativeRotationCheckpoint current, ulong clock, ulong ioLead)
    {
        var phase = current.Phase;
        if (!_head.MotorOn || clock < phase.Clock)
            return current;
        if (phase.ComplexMode)
        {
            if (!current.ReadMode)
                return AdvanceNativeComplexWrite(current, clock, ioLead);
            bool hasGcr = !current.GcrTracks.IsDefaultOrEmpty;
            ReadOnlySpan<byte> track = hasGcr
                ? current.GcrTracks[current.HalfTrack - C64Native1541MechanismContinuation.MinHalfTrack].AsSpan()
                : [];
            uint headOffset = current.HeadOffset;
            var advanced = AdvanceNativeComplexRead(phase, clock, ioLead, current.ReadyMask, track, hasGcr, ref headOffset);
            return current with { Phase = advanced, HeadOffset = headOffset };
        }
        if (!current.ReadMode)
            return current with { Phase = AdvanceUnloadedWrite(phase, clock, current.ReadyMask) };
        return current;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-write.
    /// Clock the mechanism with the old write latch, then install the new VIA pin levels.
    /// </summary>
    private void ApplyNativePortAWrite(byte pins)
    {
        if (_nativeRotation is not { } current || SourceClock is not { } source)
            return;

        var advanced = AdvanceNativeRotation(current, source.CpuBusSourceClock, 0);
        _nativeRotation = advanced with { Phase = advanced.Phase with { WriteLatch = pins } };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-write.
    /// Use the same reference lead and rotation window in both directions of the pinned circuit.
    /// </summary>
    private static ulong CountNativeReferenceCycles(C64Native1541RotationContinuation phase, ulong clock,
        ulong ioLead, out ulong lead)
    {
        ulong driveCycles = clock - phase.Clock;
        ulong revolution = phase.Frequency == 0 ? 200000u : 400000u;
        if (driveCycles > 2 * revolution)
            driveCycles = revolution + 1 + (driveCycles - 1) % revolution;
        ulong requested = (driveCycles << (phase.Frequency == 0 ? 4 : 3)) + ioLead;
        if (requested <= phase.Circuit.Lead)
        {
            lead = phase.Circuit.Lead - requested;
            return 0;
        }

        lead = ioLead;
        return requested - phase.Circuit.Lead;
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-write. Bound a reference batch by cell timing, UE7 and any delayed SO edge.
    /// </summary>
    private static uint NativeReferenceBatch(ulong remaining, uint cadence, uint bitCell, uint accumulator,
        int ue7, int soDelay)
    {
        int untilCell = unchecked((int)(bitCell - accumulator));
        if (untilCell <= 0 || cadence * 2 > (uint)untilCell)
            return 1;

        uint elapsed = (uint)Math.Min(remaining, (uint)untilCell / cadence);
        if (ue7 < 16)
            elapsed = Math.Min(elapsed, (uint)(16 - ue7));
        if (soDelay > 0)
            elapsed = Math.Min(elapsed, (uint)soDelay);
        return elapsed;
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-write. Apply the pending SO edge in either circuit direction.</summary>
    private void ApplyNativeSoDelay(uint elapsed, ref int delay)
    {
        if (delay != 0 && (delay -= (int)elapsed) == 0)
        {
            _byteReadyEdge = true;
            _byteReadyLevel = true;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-write. Align the generated byte-ready delay with VICE's CPU phase.</summary>
    private static int NativeByteReadyDelay(uint index, uint elapsed)
    {
        int delay = 16 - (int)((index + elapsed - 1) & 15);
        return delay < 10 ? delay + 16 : delay;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-b.
    /// Observe the rotated SYNC and write-protection lines before the VIA direction mask.
    /// </summary>
    private byte ReadNativeMountedPortB(NativeRotationCheckpoint current, ulong clock)
    {
        var phase = current.Phase;
        byte input = current.ReadMode && phase.AttachClock == 0 && phase.ReadShift == 0x3ff ? (byte)0x6f : (byte)0xef;
        // Pinned drive-writeprotect.c tests removal, replacement, then insertion.
        if (phase.DetachClock != 0 && clock - phase.DetachClock < NativeDetachDelay)
            return input;
        phase = phase with { DetachClock = 0 };
        if (phase.AttachDetachClock != 0 && clock - phase.AttachDetachClock < NativeReplaceDelay)
        {
            _nativeRotation = current with { Phase = phase };
            return (byte)(input | DriveHeadState.WriteProtectBit);
        }
        phase = phase with { AttachDetachClock = 0 };
        if (phase.AttachClock != 0 && clock - phase.AttachClock < NativeAttachDelay)
        {
            _nativeRotation = current with { Phase = phase };
            return input;
        }
        _nativeRotation = current with { Phase = phase with { AttachClock = 0 } };
        return current.ReadOnly is false ? (byte)(input | DriveHeadState.WriteProtectBit) : input;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-a.
    /// Follow rotation_byte_read: service insertion before replacement, otherwise rotate and sample the latch.
    /// </summary>
    private byte ReadNativePortA(byte saved)
    {
        if (_nativeRotation is not { } current || SourceClock is not { } source)
            return saved;

        ulong clock = source.CpuBusSourceClock;
        var phase = current.Phase;
        bool inserting = phase.AttachClock != 0;
        ulong transition = inserting ? phase.AttachClock : phase.AttachDetachClock;
        if (transition == 0)
        {
            _nativeRotation = AdvanceNativeRotation(current, clock, NativeBusReadDelay);
            return _nativeGcrReadLatch.GetValueOrDefault(saved);
        }

        if (clock - transition < (inserting ? NativeAttachDelay : NativeReplaceDelay))
        {
            _nativeGcrReadLatch = 0;
            return 0;
        }

        phase = inserting ? phase with { AttachClock = 0 } : phase with { AttachDetachClock = 0 };
        _nativeRotation = current with { Phase = phase };
        return saved;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
    /// Follow pinned rotation_1541_simple in write mode when no track image is attached.
    /// </summary>
    private C64Native1541RotationContinuation AdvanceUnloadedWrite(
        C64Native1541RotationContinuation phase, ulong clock, byte readyMask)
    {
        // The simple loop advances no bits for a zero-clock access, but still selects complex mode.
        if (clock == phase.Clock)
            return phase with { ComplexMode = true };

        ReadOnlySpan<uint> bitRates = [250000, 266667, 285714, 307692];
        uint bitRate = bitRates[phase.SpeedZone] / (phase.Frequency == 0 ? 1u : 2u);
        ulong scale = (ulong)((1_000_000L + phase.WobbleFactor * 1_000_000L / 3_200_000L) * 30_000L / phase.Rpm);
        UInt128 count = (UInt128)(clock - phase.Clock) * bitRate + phase.Accumulator;
        ulong bits = (ulong)(count / scale);
        uint accumulator = (uint)(count % scale);
        int bitCount = phase.BitCount;
        uint readShift = phase.ReadShift;
        byte writeShift = phase.WriteShift;
        for (ulong i = 0; i < bits; i++)
        {
            readShift = (readShift << 1) & 0x3fe;
            if ((readShift & 0x0f) == 0)
                readShift |= 1;
            writeShift = (byte)(writeShift << 1);

            if (++bitCount != 8)
                continue;
            bitCount = 0;
            writeShift = phase.WriteLatch;
            if ((readyMask & ByteReadyActiveBit) != 0)
            {
                _byteReadyLevel = true;
                _byteReadyEdge = true;
            }
        }

        return phase with
        {
            Clock = clock, Accumulator = accumulator, BitCount = bitCount, ReadShift = readShift,
            WriteShift = writeShift, ComplexMode = true
        };
    }
}
