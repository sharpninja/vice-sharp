using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

public sealed partial class C1541DriveMechanismDevice
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-seek.
    /// Apply the pinned VIA2 store_prb order to an installed raw GCR surface.
    /// </summary>
    private bool ApplyNativeMountedPortBWrite(byte previous, byte pins)
    {
        if (_nativeRotation is not { GcrTracks.IsDefaultOrEmpty: false } current || SourceClock is not { } source)
            return false;

        ulong clock = source.CpuBusSourceClock;
        var advanced = AdvanceNativeRotation(current, clock, 0);

        int oldCoil = (advanced.HalfTrack - C64Native1541MechanismContinuation.MinHalfTrack) & DriveHeadState.StepPhaseMask;
        int newCoil = pins & DriveHeadState.StepPhaseMask;
        int step = (newCoil - oldCoil) & DriveHeadState.StepPhaseMask;
        if (step == 3)
            step = -1;

        bool motorOn = (pins & DriveHeadState.MotorBit) != 0;
        if (motorOn && step is -1 or 1)
            advanced = MoveNativeMountedHead(advanced, step);

        int changed = previous ^ pins;
        var phase = advanced.Phase;
        if ((changed & SpeedZoneMask) != 0)
        {
            int zone = (pins & SpeedZoneMask) >> 5;
            phase = phase with { SpeedZone = zone, Circuit = phase.Circuit with { Ue7Reload = zone } };
        }

        byte mask = advanced.ReadyMask;
        if ((changed & DriveHeadState.MotorBit) != 0)
        {
            mask = (byte)((mask & ~DriveHeadState.MotorBit) | (pins & DriveHeadState.MotorBit));
            if (motorOn)
            {
                phase = phase with { Clock = clock, Circuit = phase.Circuit with { Index = 0 } };
                // The pinned motor-start branch uses the original coils and can move twice.
                if (newCoil != oldCoil)
                    advanced = MoveNativeMountedHead(advanced, step);
            }
            else
            {
                FlushPendingByteReadyEdge();
            }
        }

        _nativeRotation = advanced with { Phase = phase, ReadyMask = mask };
        bool motorRunning = (mask & DriveHeadState.MotorBit) != 0;
        if (_head.HalfTrack != advanced.HalfTrack || _head.MotorOn != motorRunning)
            _head.AdoptNativePosition(advanced.HalfTrack, motorRunning);
        return true;
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-seek.
    /// Follow drive_set_half_track using the previous and next raw lengths and native unsigned arithmetic.
    /// </summary>
    private static NativeRotationCheckpoint MoveNativeMountedHead(NativeRotationCheckpoint state, int step)
    {
        const int first = C64Native1541MechanismContinuation.MinHalfTrack;
        int halfTrack = Math.Clamp(state.HalfTrack + step, first, C64Native1541MechanismContinuation.MaxHalfTrack);
        uint previousLength = (uint)state.GcrTracks[state.HalfTrack - first].Length;
        uint nextLength = (uint)state.GcrTracks[halfTrack - first].Length;
        uint head = previousLength == 0 ? 0 : unchecked(state.HeadOffset * nextLength) / previousLength;
        return state with { HalfTrack = halfTrack, HeadOffset = head };
    }
}
