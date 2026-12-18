namespace ViceSharp.Chips.IEC;

public sealed partial class Via6522
{
    /// <summary>
    /// 2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Retain the saved
    /// shift counter, native alarm clocks, and independent control-pin states.
    /// </summary>
    internal readonly record struct RestoredShift(byte Phase, ulong? Timer2Alarm, ulong? Phi2Alarm,
        bool Cb1Input, bool Cb1Output, bool Cb2Input);

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Decode VICE's T2-clocked shift modes.</summary>
    private static bool Timer2ClocksShift(int mode) => mode is 1 or 4 or 5;

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Dispatch the independent saved shift alarms.</summary>
    private RestoredShift DispatchRestoredShiftAlarms(RestoredShift shift, int mode, ulong sourceClock)
    {
        if (shift.Timer2Alarm == sourceClock)
            shift = ShiftRestoredHalfPhase(shift, mode, sourceClock) with { Timer2Alarm = null };
        if (shift.Phi2Alarm == sourceClock)
            shift = ShiftRestoredHalfPhase(shift, mode, sourceClock) with { Phi2Alarm = sourceClock + 1 };
        return shift;
    }

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Advance one stock <c>do_shiftregister</c> phase.</summary>
    private RestoredShift ShiftRestoredHalfPhase(RestoredShift shift, int mode, ulong sourceClock)
    {
        if (shift.Phase >= 16)
            return shift;

        bool output = (mode & 4) != 0;
        bool odd = (shift.Phase & 1) != 0;
        if (output && !odd)
        {
            int outgoing = _sr >> 7;
            _sr = (byte)(_sr << 1 | outgoing);
            _cb2State = outgoing != 0;
        }
        else if (!output && odd)
        {
            _sr = (byte)(_sr << 1 | (shift.Cb2Input ? 1 : 0));
        }

        byte next = (byte)(shift.Phase + 1);
        if (next == 16)
        {
            if (mode == 4)
                next = 0;
            else
            {
                _ifr |= IfrSr;
                RefreshIrq((long)sourceClock);
            }
        }
        return shift with { Phase = next };
    }

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Apply stock <c>setup_shifting</c> on an SR access.</summary>
    private void RearmRestoredShift()
    {
        if (_restoredTimers is not { } timers)
            return;
        var shift = timers.Shift;
        int mode = GetShiftMode();
        if (mode == 4)
            shift = shift with { Phase = (byte)(shift.Phase & 0x0F) };
        else if (mode != 0 && shift.Phase == 16)
            shift = shift with { Phase = 0 };
        else
            return;

        if (mode is 2 or 6)
            shift = shift with { Phi2Alarm = FirstClockAfterTimer2Access(timers) };
        _restoredTimers = timers with { Shift = shift };
    }

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Follow ACR changes for the pending phase and source alarms.</summary>
    private void ConfigureRestoredShift(byte newAcr)
    {
        if (_restoredTimers is not { } timers)
            return;

        int oldMode = GetShiftMode();
        int mode = (newAcr & AcrShiftModeMask) >> 2;
        ulong sourceClock = FirstClockAfterTimer2Access(timers) - 1;
        var shift = timers.Shift;
        var t2 = timers.Timer2;
        if (mode is 2 or 6)
            shift = shift with { Phi2Alarm = shift.Phi2Alarm ?? sourceClock + 3 };
        else
            shift = shift with { Phi2Alarm = null };

        if (mode == 0)
        {
            _ifr &= unchecked((byte)~IfrSr);
            RefreshIrq((long)sourceClock);
            _cb2State = GetCb2Mode() != Cb2ModeManualLow;
        }
        if (Timer2ClocksShift(mode) && !Timer2ClocksShift(oldMode) && (newAcr & AcrT2PulseCountMask) == 0
            && t2.LowAlarm is null && t2.UnderflowAlarm is null)
        {
            ushort counter = t2.CounterAt(sourceClock, countPulses: false);
            ulong zero = sourceClock + (byte)counter;
            t2 = t2 with { Low = (byte)counter, High = (byte)(counter >> 8), ZeroClock = zero, LowAlarm = zero, LowActive = true };
        }
        _restoredTimers = timers with { Shift = shift, Timer2 = t2 };
    }

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Preserve stock external CB1 shift side effects.</summary>
    private void UpdateRestoredCb1Input(bool high)
    {
        if (_restoredTimers is not { } timers || timers.Shift.Cb1Input == high)
            return;
        var shift = timers.Shift with { Cb1Input = high };
        int mode = GetShiftMode();
        if (mode is 0 or 3 or 7)
        {
            int phase = !high && shift.Phase == 16 ? 0 : shift.Phase;
            phase++;
            if (high)
            {
                _sr = (byte)(_sr << 1 | (shift.Cb2Input ? 1 : 0));
                if (phase == 16)
                {
                    if (mode == 3)
                    {
                        _ifr |= IfrSr;
                        RefreshIrq();
                    }
                    phase = 0;
                }
            }
            shift = shift with { Phase = unchecked((byte)phase) };
        }
        _restoredTimers = timers with { Shift = shift };
    }

    /// <summary>2026-11-27, FR-VIA-002 ac-native-shift-half-phase. Admit only a changed input when stock CB2 is listening.</summary>
    private bool UpdateRestoredCb2Input(bool high)
    {
        if (_restoredTimers is not { } timers)
            return true;
        int mode = GetShiftMode();
        bool listening = mode is 1 or 2 or 3 || GetCb2Mode() < Cb2ModeHandshakeOut;
        if (!listening || timers.Shift.Cb2Input == high)
            return false;
        _restoredTimers = timers with { Shift = timers.Shift with { Cb2Input = high } };
        return true;
    }
}
