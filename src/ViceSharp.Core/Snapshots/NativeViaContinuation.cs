using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
/// 2026-11-28, ac-02. Raw VIA state on the clock of its owning board.
/// A null absolute alarm is disarmed.
/// Pins retain the five native CA2/CB1/CB2 port levels.
/// </summary>
internal sealed record NativeViaContinuation(ulong Clock, ushort Timer1Latch, ulong? Timer1Alarm,
    ulong Timer1Reload, ulong Timer2Zero, ulong? Timer2LowAlarm, ulong? Timer2UnderflowAlarm,
    ulong? Timer2ShiftAlarm, ulong? Phi2ShiftAlarm, byte PortA, byte PortB, byte Ddra, byte Ddrb,
    byte ShiftRegister, byte Acr, byte Pcr, byte Ifr, byte Ier, byte Timer2LatchLow, byte Timer2LatchHigh,
    byte Timer2Low, byte Timer2High, bool Timer2LowActive, bool Timer2IrqAllowed, byte OldPa, byte OldPb,
    byte InputLatchA, byte InputLatchB, byte ShiftState, byte Timer1Pb7, byte Pins)
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// 2026-11-28, ac-02. Share the timer and port projection on the drive and VIC-20 board clocks.
    /// </summary>
    internal Via6522.Checkpoint ProjectTimerAndPortCheckpoint(ulong boardClock, string board)
    {
        if (Clock != boardClock || Clock > long.MaxValue
            || Timer1Reload > long.MaxValue || (Timer1Alarm is { } alarm && (alarm < Clock || alarm > long.MaxValue))
            || (Timer2LowAlarm is { } low && (low < Clock || low != Timer2Zero || low > long.MaxValue))
            || (Timer2UnderflowAlarm is { } underflow && (underflow < Clock || underflow > long.MaxValue))
            || (Timer2ShiftAlarm is { } t2Shift && (t2Shift < Clock || t2Shift > long.MaxValue))
            || (Phi2ShiftAlarm is { } phi2Shift && (phi2Shift < Clock || phi2Shift > long.MaxValue))
            || ShiftState > 16)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                $"The saved {board} VIA is outside the supported timer-and-port continuation.");

        // 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Retain the
        // post-reader low anchor and both alarm stages, even when both are armed.
        var timer2 = new Via6522.RestoredTimer2(Timer2Zero, Timer2LowAlarm, Timer2UnderflowAlarm,
            Timer2Low, Timer2High, Timer2LowActive, Timer2IrqAllowed);
        // 2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Copy input pin
        // levels independently of drive levels and keep the saved half-phase.
        var shift = new Via6522.RestoredShift(ShiftState, Timer2ShiftAlarm, Phi2ShiftAlarm,
            (Pins & 0x02) != 0, (Pins & 0x04) != 0, (Pins & 0x08) != 0);
        var timers = new Via6522.RestoredTimers(Clock, Timer1Reload, Timer1Alarm, Timer2LatchLow, timer2, shift);
        ushort t1 = timers.Timer1At(Timer1Latch);
        ushort t2 = timer2.CounterAt(Clock, (Acr & 0x20) != 0);
        bool asserted = (Ifr & Ier & 0x7f) != 0;
        byte ifr = (byte)((Ifr & 0x7f) | (asserted ? 0x80 : 0));
        return new(PortA, PortB, Ddra, Ddrb,
            t1, Timer1Latch, t2, Timer1Alarm.HasValue, Timer2Running: Timer2IrqAllowed,
            Timer1ZeroPending: false, t1, t2, ShiftRegister, Acr, Pcr, ifr, (byte)(Ier & 0x7f),
            asserted, SrShiftCount: 0, SrShifting: false, Pb7TimerToggle: Timer1Pb7 != 0,
            Cb2State: (Pins & 0x10) != 0, Ca2State: (Pins & 0x01) != 0,
            Ca2PulseRemaining: 0, Cb2PulseRemaining: 0, Timer1AfterAlarmPhase: 0, NativeTimers: timers,
            InputLatchA, InputLatchB);
    }
}
