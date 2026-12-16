using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

public static unsafe partial class ViceNative
{
    internal delegate int ReadIecDriveCpu(IntPtr instance, int unit, Snapshot1541CpuAbi* state);

    internal delegate int ReadIecDriveVia(IntPtr instance, int unit, int chip, SnapshotViaAbi* state);

    internal delegate int ReadIecDriveMechanism(IntPtr instance, int unit, Snapshot1541MechanismAbi* state);

    internal delegate int ReadIecDriveTrack(IntPtr instance, int unit, uint slot, byte* data, uint capacity, uint* written);

    internal delegate int ReadIecDriveRotation(IntPtr instance, int unit, Snapshot1541RotationAbi* state);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-1540-export.
    /// Read the same paused NMOS drive layout from either board's native library.
    /// </summary>
    internal sealed class SnapshotIecDriveReader(IntPtr instance, string machineName, ReadIecDriveCpu readCpu,
        ReadIecDriveVia readVia, ReadIecDriveMechanism readMechanism, ReadIecDriveTrack readTrack,
        ReadIecDriveRotation readRotation)
    {
        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export.
        /// Collect the paused drive states in IEC order before the native lease is released.
        /// 2026-11-27, ac-c64-native-c1541-mechanism-export. Capture mechanism state from the same boundary.
        /// </summary>
        internal ImmutableArray<C64Native1541CpuContinuation> Read()
        {
            var drives = ImmutableArray.CreateBuilder<C64Native1541CpuContinuation>(4);
            for (int index = 0; index < 4; index++)
            {
                Snapshot1541CpuAbi state;
                int result = readCpu(instance, index, &state);
                if (result == 0)
                    continue;
                if (result != 1 || state.Fraction > ushort.MaxValue || state.SyncFactor == 0)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                        $"The pinned {machineName} runtime could not export the CPU state of drive {index + 8}.");

                drives.Add(new C64Native1541CpuContinuation(index + 8, state.Clock, state.Pc, state.A, state.X,
                    state.Y, state.S, state.P, state.LastData, state.LastHost, state.StopClock, (ushort)state.Fraction,
                    state.Excess, state.LastOpcodeInfo, state.SyncFactor, state.IrqClock, state.NmiClock,
                    state.PendingInterrupts, ImmutableArray.Create(new ReadOnlySpan<byte>(state.Ram, 2048)),
                    [ReadSnapshotDriveVia(index, 0, state.Clock), ReadSnapshotDriveVia(index, 1, state.Clock)],
                    ReadSnapshotDriveMechanism(index, state.Clock)));
            }
            return drives.ToImmutable();
        }

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
        /// Export the VIA alongside its owning drive, at the same clock and in chip order.
        /// </summary>
        private NativeViaContinuation ReadSnapshotDriveVia(int unit, int chip, ulong driveClock)
        {
            SnapshotViaAbi state;
            if (readVia(instance, unit, chip, &state) != 1 || state.Clock != driveClock)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned {machineName} runtime could not export VIA{chip + 1} of drive {unit + 8} at its paused clock.");
            return state.ToContinuation();
        }

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
        /// Export the mechanism only at the paused clock of its owning drive.
        /// 2026-11-27, ac-c64-native-c1541-live-rotation-export. Include live state separately from saved anchors.
        /// 2026-11-27, ac-c64-native-c1541-gcr-tracks. Copy the raw image only when the drive holds one.
        /// 2026-11-27, ac-c64-native-c1541-write-protect-export. Keep a zero-valued legacy export unavailable.
        /// </summary>
        private C64Native1541MechanismContinuation ReadSnapshotDriveMechanism(int unit, ulong driveClock)
        {
            Snapshot1541MechanismAbi state;
            if (readMechanism(instance, unit, &state) != 1 || state.Clock != driveClock)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned {machineName} runtime could not export the mechanism of drive {unit + 8} at its paused clock.");
            return new C64Native1541MechanismContinuation(state.HalfTrack, state.Side, state.LedOn != 0,
                state.ByteReadyMask, state.ByteReadyLevel != 0, state.ByteReadyEdge != 0, state.HeadOffset,
                state.HasGcrImage != 0, state.HasP64Image != 0, state.ReadMode != 0, state.GcrRead,
                state.SavedRotationClock, state.SavedRotationAccumulator, state.HasImage != 0, state.TrackLength,
                ReadSnapshotDriveRotation(unit, driveClock),
                state.HasGcrImage != 0 ? ReadSnapshotDriveGcrTracks(unit) : default,
                state.WriteProtectMode switch { 1 => false, 2 => true, _ => null });
        }

        /// <summary>2026-11-27, ac-c64-native-c1541-gcr-tracks. Retain every slot in pinned gcr.h order, including unpopulated half-tracks.</summary>
        private ImmutableArray<ImmutableArray<byte>> ReadSnapshotDriveGcrTracks(int unit)
        {
            const uint slotCount = C64Native1541MechanismContinuation.GcrSlotCount;
            const uint maxTrackLength = C64Native1541MechanismContinuation.MaxTrackLength;
            var tracks = ImmutableArray.CreateBuilder<ImmutableArray<byte>>((int)slotCount);
            for (uint slot = 0; slot < slotCount; slot++)
            {
                uint length;
                int status = readTrack(instance, unit, slot, null, 0, &length);
                if (status == 0 && length == 0)
                {
                    tracks.Add([]);
                    continue;
                }
                if (status != 1 || length == 0 || length > maxTrackLength)
                    throw TrackExportError(slot);

                var bytes = new byte[length];
                fixed (byte* data = bytes)
                {
                    uint written;
                    if (readTrack(instance, unit, slot, data, length, &written) != 1
                        || written != length)
                        throw TrackExportError(slot);
                }
                tracks.Add(ImmutableArray.Create(bytes));
            }

            return tracks.MoveToImmutable();

            ViceSnapshotCompatibilityException TrackExportError(uint slot) =>
                new(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned {machineName} runtime could not export drive {unit + 8} GCR slot {slot} at its paused clock.");
        }

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
        /// Validate the live rotation export against the same paused drive clock.
        /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Keep the inputs used by simple write mode.
        /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Copy the live reference circuit.
        /// </summary>
        private C64Native1541RotationContinuation ReadSnapshotDriveRotation(int unit, ulong driveClock)
        {
            Snapshot1541RotationAbi state;
            if (readRotation(instance, unit, &state) != 1 || state.DriveClock != driveClock)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned {machineName} runtime could not export the live rotation of drive {unit + 8} at its paused clock.");
            return new C64Native1541RotationContinuation(state.RotationClock, state.Accumulator, state.Frequency,
                state.SpeedZone, state.BitCount, state.ReadShift, state.WriteShift, state.ComplexMode != 0,
                state.AttachClock, state.DetachClock, state.AttachDetachClock, state.Rpm, state.WobbleFactor,
                state.WriteLatch, new C64Native1541ReferenceCircuit(state.ReferenceLead, state.ReferenceIndex,
                    state.NoFluxCounter, state.NoiseState, state.Ue7Reload, state.Ue7, state.Uf4, state.SoDelay,
                    state.FilterCounter, state.FilterState, state.PreviousFilterState, state.WriteFlux));
        }
    }
}
