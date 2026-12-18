namespace ViceSharp.Chips.IEC;

public sealed partial class Via6522
{
    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback.
    /// The private VIA execution state, including both CPU-visible timer phases.
    /// 2026-11-27, FR-VIA-001 ac-t1-one-shot-keeps-counting. Include the phase after the one-shot alarm.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install. Include imported timer anchors.
    /// </summary>
    internal readonly record struct Checkpoint(
        byte PortAOutput, byte PortBOutput, byte DdrA, byte DdrB,
        ushort Timer1, ushort Timer1Latch, ushort Timer2, bool Timer1Running, bool Timer2Running,
        bool Timer1ZeroPending, ushort Timer1BusVisible, ushort Timer2BusVisible,
        byte Sr, byte Acr, byte Pcr, byte Ifr, byte Ier, bool IrqAsserted,
        int SrShiftCount, bool SrShifting, bool Pb7TimerToggle, bool Cb2State, bool Ca2State,
        int Ca2PulseRemaining, int Cb2PulseRemaining, int Timer1AfterAlarmPhase, RestoredTimers? NativeTimers,
        byte InputLatchA, byte InputLatchB);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback. Capture without touching port or IRQ state.</summary>
    internal Checkpoint CaptureCheckpoint() =>
        new(_portAOutput, _portBOutput, _ddra, _ddrb, _t1Counter, _t1Latch, _t2Counter,
            _t1Running, _t2Running, _t1ZeroStatePending, _t1BusVisible, _t2BusVisible,
            _sr, _acr, _pcr, _ifr, _ier, _irqAsserted, _srShiftCount, _srShifting,
            _pb7TimerToggle, _cb2State, _ca2State, _ca2PulseRemaining, _cb2PulseRemaining, _t1AfterAlarmPhase,
            _restoredTimers, _inputLatchA, _inputLatchB);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-via-timer-rollback.
    /// Set latches and counters without replaying register writes. The board restores line ownership separately.
    /// </summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        _portAOutput = state.PortAOutput;
        _portBOutput = state.PortBOutput;
        _ddra = state.DdrA;
        _ddrb = state.DdrB;
        _inputLatchA = state.InputLatchA;
        _inputLatchB = state.InputLatchB;
        _t1Counter = state.Timer1;
        _t1Latch = state.Timer1Latch;
        _t2Counter = state.Timer2;
        _t1Running = state.Timer1Running;
        _t1AfterAlarmPhase = state.Timer1AfterAlarmPhase;
        _restoredTimers = state.NativeTimers;
        _restoredBusOpen = false;
        _t2Running = state.Timer2Running;
        _t1ZeroStatePending = state.Timer1ZeroPending;
        _t1BusVisible = state.Timer1BusVisible;
        _t2BusVisible = state.Timer2BusVisible;
        _sr = state.Sr;
        _acr = state.Acr;
        _pcr = state.Pcr;
        _ifr = state.Ifr;
        _ier = state.Ier;
        _irqAsserted = state.IrqAsserted;
        _srShiftCount = state.SrShiftCount;
        _srShifting = state.SrShifting;
        _pb7TimerToggle = state.Pb7TimerToggle;
        _cb2State = state.Cb2State;
        _ca2State = state.Ca2State;
        _ca2PulseRemaining = state.Ca2PulseRemaining;
        _cb2PulseRemaining = state.Cb2PulseRemaining;
    }
}
