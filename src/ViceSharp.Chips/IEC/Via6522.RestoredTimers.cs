namespace ViceSharp.Chips.IEC;

public sealed partial class Via6522
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Keep the counter reload anchor separate from the interrupt alarm.
    /// Clock is the next source clock to process.
    /// </summary>
    internal readonly record struct RestoredTimers(ulong Clock, ulong Timer1Reload, ulong? Timer1Alarm,
        byte Timer2LatchLow, RestoredTimer2 Timer2, RestoredShift Shift)
    {
        /// <summary>Project Timer 1 using the loaded reload anchor, including the $FFFF interval.</summary>
        internal ushort Timer1At(ushort latch) => Clock < Timer1Reload
            ? unchecked((ushort)(Timer1Reload - Clock - 2))
            : unchecked((ushort)(latch - (long)((Clock - Timer1Reload) % ((ulong)latch + 2))));
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Preserve the
    /// independent T2 anchor, cascaded byte counter, and both native alarms.
    /// </summary>
    internal readonly record struct RestoredTimer2(ulong ZeroClock, ulong? LowAlarm, ulong? UnderflowAlarm,
        byte Low, byte High, bool LowActive, bool IrqAllowed)
    {
        /// <summary>Project viacore_t2 at a source clock without performing a bus read.</summary>
        internal ushort CounterAt(ulong clock, bool countPulses)
        {
            if (countPulses)
                return (ushort)(High << 8 | Low);
            ushort counter = unchecked((ushort)(ZeroClock - clock));
            return LowActive ? (ushort)(High << 8 | (byte)counter) : counter;
        }
    }

    private RestoredTimers? _restoredTimers;
    private bool _restoredBusOpen;

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Track the native alarm schedule from cold reset for an optional idle drive.</summary>
    internal bool TrackDriveIdleAlarms { get; set; }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Report the first of the five VIA alarms relative to the opening clock.</summary>
    internal ulong DriveIdleAlarmDistance()
    {
        if (_restoredTimers is not { } timers)
            return ulong.MaxValue;

        var next = Math.Min(timers.Timer1Alarm ?? ulong.MaxValue, timers.Timer2.LowAlarm ?? ulong.MaxValue);
        next = Math.Min(next, timers.Timer2.UnderflowAlarm ?? ulong.MaxValue);
        next = Math.Min(next, timers.Shift.Timer2Alarm ?? ulong.MaxValue);
        next = Math.Min(next, timers.Shift.Phi2Alarm ?? ulong.MaxValue);
        return next == ulong.MaxValue ? next : next - timers.Clock;
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Dispatch due alarms before a selectable drive fetch without advancing time.</summary>
    internal void DispatchDriveIdleOpeningAlarms()
    {
        if (TrackDriveIdleAlarms && _restoredTimers is { } timers)
        {
            timers = DispatchRestoredTimer1Alarm(timers);
            _restoredTimers = DispatchRestoredLowAndShiftAlarms(timers, timers.Clock);
        }
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. The owning
    /// board clock closes the T2 alarm after its guest bus access.
    /// </summary>
    internal bool CloseRestoredViaAfterBus { get; set; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Dispatch the source-clock alarm, then project the visible counter at the closing clock.
    /// </summary>
    private void TickRestoredTimers(RestoredTimers timers)
    {
        timers = DispatchRestoredTimer1Alarm(timers);
        timers = timers with { Clock = timers.Clock + 1 };
        _t1Counter = timers.Timer1At(_t1Latch);
        _restoredTimers = timers;
        _restoredBusOpen = true;
        if (!CloseRestoredViaAfterBus)
            CompleteRestoredBusCycle();
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Process a due Timer 1 alarm at the opening source clock.
    /// 2026-12-19, ac-vic20-live-via-timer1-interrupt. Preserve the board-specific assertion timestamp after restore.</summary>
    private RestoredTimers DispatchRestoredTimer1Alarm(RestoredTimers timers)
    {
        if (timers.Timer1Alarm is { } alarm && alarm == timers.Clock)
        {
            timers = timers with
            {
                Timer1Alarm = (_acr & AcrT1ContinuousMask) != 0 ? alarm + (ulong)_t1Latch + 2 : null
            };
            _t1Running = timers.Timer1Alarm.HasValue;
            _pb7TimerToggle = !_pb7TimerToggle;
            _ifr |= IfrTimer1;
            RefreshIrq(Timer1InterruptSourceClock?.Invoke());
        }

        return timers;
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Dispatch
    /// viacore.c's low-zero and underflow work on their separate clocks.
    /// </summary>
    internal void CompleteRestoredBusCycle()
    {
        if (!_restoredBusOpen || _restoredTimers is not { } timers)
            return;

        _restoredBusOpen = false;
        _restoredTimers = DispatchRestoredLowAndShiftAlarms(timers, timers.Clock - 1);
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Process due Timer 2 and shift alarms for the specified source clock.</summary>
    private RestoredTimers DispatchRestoredLowAndShiftAlarms(RestoredTimers timers, ulong sourceClock)
    {
        var t2 = timers.Timer2;
        var shift = timers.Shift;
        int shiftMode = GetShiftMode();
        if (t2.LowAlarm == sourceClock)
        {
            t2 = t2 with { High = unchecked((byte)(t2.High - 1)), LowAlarm = null, UnderflowAlarm = sourceClock + 1 };
            if (t2.High == 0xFF && t2.IrqAllowed)
            {
                t2 = t2 with { IrqAllowed = false };
                _ifr |= IfrTimer2;
                RefreshIrq((long)sourceClock);
            }
        }
        if (t2.UnderflowAlarm == sourceClock)
        {
            bool drivesShift = Timer2ClocksShift(shiftMode);
            bool rearm = drivesShift || t2.High != 0xFF;
            byte low = drivesShift ? timers.Timer2LatchLow : (byte)0xFF;
            ulong period = drivesShift ? (ulong)low + 2 : 256;
            ulong zero = rearm ? t2.ZeroClock + period : t2.ZeroClock;
            t2 = t2 with { ZeroClock = zero, LowAlarm = rearm ? zero : null, UnderflowAlarm = null, Low = low, LowActive = rearm };
            if (drivesShift)
                shift = shift with { Timer2Alarm = sourceClock + 1 };
        }

        shift = DispatchRestoredShiftAlarms(shift, shiftMode, sourceClock);
        _t2Running = t2.IrqAllowed;
        _t2Counter = t2.CounterAt(timers.Clock, (_acr & AcrT2PulseCountMask) != 0);
        return timers with { Timer2 = t2, Shift = shift };
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-08 and ac-t2-native-cascaded-underflow.
    /// The high-byte write loads both bytes and schedules the next low zero
    /// starting one source clock after the access.
    /// </summary>
    private void ReloadRestoredTimer2(byte high)
    {
        if (_restoredTimers is not { } timers)
            return;

        byte low = timers.Timer2LatchLow;
        var t2 = timers.Timer2 with { Low = low, High = high, IrqAllowed = true };
        if ((_acr & AcrT2PulseCountMask) == 0)
        {
            ulong zero = FirstClockAfterTimer2Access(timers) + low;
            t2 = t2 with { ZeroClock = zero, LowAlarm = zero, UnderflowAlarm = null, LowActive = true };
        }
        _restoredTimers = timers with { Timer2 = t2 };
    }

    /// <summary>2026-11-27, FR-VIA-001 ac-05. Rebase Timer 2 when ACR changes its input clock.</summary>
    private void SwitchRestoredTimer2Clock(byte nextAcr)
    {
        if (((_acr ^ nextAcr) & AcrT2PulseCountMask) == 0 || _restoredTimers is not { } timers)
            return;

        bool toPulses = (nextAcr & AcrT2PulseCountMask) != 0;
        var t2 = timers.Timer2;
        ulong nextClock = FirstClockAfterTimer2Access(timers);
        if (toPulses)
        {
            ushort stopped = unchecked((ushort)(t2.CounterAt(nextClock - 1, countPulses: false) - 1));
            t2 = t2 with { Low = (byte)stopped, High = (byte)(stopped >> 8), LowAlarm = null, LowActive = false };
            _t2Counter = stopped;
        }
        else if (t2.LowAlarm is null && t2.UnderflowAlarm is null)
        {
            ulong zero = nextClock + t2.Low;
            t2 = t2 with { ZeroClock = zero, LowAlarm = zero, LowActive = true };
        }
        _restoredTimers = timers with { Timer2 = t2 };
    }

    /// <summary>2026-11-27, ac-t2-native-cascaded-underflow. Distinguish a PHI2 access from a paused board access.</summary>
    private ulong FirstClockAfterTimer2Access(RestoredTimers timers) =>
        _restoredBusOpen ? timers.Clock : timers.Clock + 1;

    /// <summary>2026-11-27, ac-t2-native-cascaded-underflow. Paused native reads use the closing counter value.</summary>
    private ushort ReadTimer2BusCounter() =>
        _restoredTimers.HasValue && !_restoredBusOpen ? _t2Counter : _t2BusVisible;

    /// <summary>2026-11-27, FR-VIA-001 ac-05. Keep the pulse-count value in the imported counter state.</summary>
    private void PreserveRestoredTimer2Pulse()
    {
        if (_restoredTimers is { } timers)
            _restoredTimers = timers with
            {
                Timer2 = timers.Timer2 with { Low = (byte)_t2Counter, High = (byte)(_t2Counter >> 8) }
            };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Advance the old period to the first reload after the write before changing the latch.
    /// </summary>
    private void SetTimer1Latch(ushort latch)
    {
        ushort previousLatch = _t1Latch;
        _t1Latch = latch;
        if (_restoredTimers is not { } timers)
            return;

        ulong sourceClock = timers.Clock == 0 ? 0 : timers.Clock - 1;
        if (sourceClock >= timers.Timer1Reload)
        {
            ulong period = (ulong)previousLatch + 2;
            ulong periods = (sourceClock - timers.Timer1Reload) / period + 1;
            timers = timers with { Timer1Reload = timers.Timer1Reload + periods * period };
        }
        _restoredTimers = timers;
        _t1Counter = timers.Timer1At(latch);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Match the new alarm and reload anchors after a write to the high counter byte.
    /// </summary>
    private void ReloadRestoredTimer1()
    {
        if (_restoredTimers is { } timers)
        {
            ulong alarm = timers.Clock + _t1Latch;
            _restoredTimers = timers with { Timer1Alarm = alarm, Timer1Reload = alarm + 2 };
            _pb7TimerToggle = false;
        }
    }
}
