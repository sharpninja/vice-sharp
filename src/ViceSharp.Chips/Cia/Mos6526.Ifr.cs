namespace ViceSharp.Chips.Cia;

public sealed partial class Mos6526
{
    private const byte TimerAInterrupt = 0x01;
    private const byte TimerBInterrupt = 0x02;
    private const byte TimerInterrupts = TimerAInterrupt | TimerBInterrupt;
    private const byte IcrMaster = 0x80;

    // Pinned VICE ciacore.c: the three pipelines each shift one slot when
    // an alarm or register access advances IFR.
    private const int AckNext = 0x0001;
    private const int AckNow = 0x0002;
    private const int AckPrevious = 0x0004;
    private const int MasterNext = 0x0010;
    private const int MasterNow = 0x0020;
    private const int RaiseNext = 0x0100;
    private const int RaiseNow = 0x0200;
    private const int IcrReadNow = 0x1000;
    private const int IcrReadPrevious = 0x2000;
    private const int IfrExpiredLanes = 0x4448;
    private const int MaxIdleClocks = 5000;

    private IrqPipelineReplayState _ifr = NewIrqPipeline();

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04 and FR-SNP-003 AC3.
    /// Retains due alarms, the raw ICR latch and its pending transitions in same-process playback.
    /// </summary>
    internal struct IrqPipelineReplayState
    {
        public long Clock;
        public long NextClock;
        public long LastRead;
        public long IdleAlarm;
        public long IrqClock;
        public int Delay;
        public byte Flags;
        public byte NewFlags;
        public byte AckFlags;
        public byte TimerAlarms;
        public byte QueuedUnderflows;
        public byte UnreportedUnderflows;
        public bool LineAsserted;
        public bool TimerBReadQuirk;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-01/ac-02. Gets the source stamp of the last CIA IRQ edge.</summary>
    internal long DebugInterruptRequestClock => _ifr.IrqClock;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Resolves the
    /// current board source clock when publishing a CIA-local IRQ stamp.
    /// </summary>
    internal Func<long>? ReadBoardSourceClock { get; set; }

    private static IrqPipelineReplayState NewIrqPipeline() => new()
    {
        LastRead = -2,
        IdleAlarm = MaxIdleClocks
    };

    /// <summary>2026-11-24, FR-SNP-003 AC3. Captures the raw latch and the pending IFR transitions.</summary>
    internal IrqPipelineReplayState CaptureIrqPipeline() => _ifr;

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-cia-snapshot-flag-ack.
    /// Sample ICR at the stock snapshot writer's boundary. Process pending
    /// timer and acknowledgement stages without issuing a new ICR read.
    /// </summary>
    internal byte ReadNativeSnapshotInterruptFlags()
    {
        SynchronizeTimerInterrupts(TimerInterrupts);
        AdvanceInterrupts(lookAhead: false);
        return _ifr.Flags;
    }

    /// <summary>2026-11-24, FR-SNP-003 AC3. Restores the captured pipeline and applies its line state.</summary>
    internal void InjectIrqPipeline(IrqPipelineReplayState state)
    {
        if (state.LineAsserted)
            _irqLine.Assert(this);
        else
            _irqLine.Release(this);
        _ifr = state;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04. Publishes flags when a timer alarm or access observes them.</summary>
    private void SynchronizeTimerInterrupts(byte sources)
    {
        if ((sources & TimerBInterrupt) != 0 && TimerBCountsTimerAUnderflow())
            sources |= TimerAInterrupt;
        var alarms = (byte)(_ifr.QueuedUnderflows & _ifr.TimerAlarms & sources);
        var underflows = (byte)((_ifr.QueuedUnderflows | _ifr.UnreportedUnderflows) & sources);
        _ifr.QueuedUnderflows &= (byte)~sources;
        _ifr.UnreportedUnderflows &= (byte)~sources;
        _ifr.TimerAlarms &= (byte)~alarms;

        if (underflows != 0)
            LatchInterrupt(underflows);
        if ((underflows & TimerBInterrupt) != 0 && TimerBCountsPhi2())
            _ifr.TimerBReadQuirk = Revision == ChipRevision.Mos6526 && _ifr.LastRead + 1 == _ifr.Clock;

        if ((alarms & TimerAInterrupt) != 0 && (_timerA.Control & 0x28) == 0 && _timerA.Running
            && (((_interruptMask & TimerAInterrupt) != 0 && (_ifr.Flags & IcrMaster) == 0)
                || (_timerA.Control & 0x60) != 0 || TimerBCountsTimerAUnderflow()))
            _ifr.TimerAlarms |= TimerAInterrupt;
        if ((alarms & TimerBInterrupt) != 0 && (_timerB.Control & 0x68) == 0 && _timerB.Running
            && (_interruptMask & TimerBInterrupt) != 0)
            _ifr.TimerAlarms |= TimerBInterrupt;
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-04. Processes callbacks before the next chip clock.
    /// 2026-11-28, ac-c64-cia-idle-ack-after-vicii-steal. The deferred idle callback
    /// uses the original due clock after the bus scheduler releases the CPU.
    /// </summary>
    private void TickInterruptAlarms(bool deferIdleAlarm)
    {
        var alarms = (byte)(_ifr.QueuedUnderflows & _ifr.TimerAlarms);
        if (alarms != 0)
        {
            if ((alarms & TimerAInterrupt) != 0 && TimerBCountsTimerAUnderflow())
                alarms |= TimerBInterrupt;
            SynchronizeTimerInterrupts(alarms);
            AdvanceInterrupts();
        }
        while (!deferIdleAlarm && _ifr.IdleAlarm <= _ifr.Clock)
        {
            long deadline = _ifr.IdleAlarm;
            _ifr.IdleAlarm = deadline + MaxIdleClocks;
            SynchronizeTimerInterrupts(TimerInterrupts);
            AdvanceInterruptsAt(deadline);
        }
        _ifr.UnreportedUnderflows |= _ifr.QueuedUnderflows;
        _ifr.QueuedUnderflows = 0;
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-04. Updates the raw source latch before shifting IFR.
    /// 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot. Accept the original board alarm clock.
    /// </summary>
    private void LatchInterrupt(byte source, long? sourceClock = null)
    {
        CatchUpInterrupts(sourceClock ?? _ifr.Clock);
        _ifr.Flags |= source;
        _ifr.NewFlags |= source;
        _ifr.AckFlags &= (byte)~source;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-02 and FR-CIA-005 ac-05. Latches an asynchronous pin interrupt.</summary>
    private void LatchPinInterrupt(byte source)
    {
        LatchInterrupt(source);
        _ifr.IdleAlarm = Math.Min(_ifr.IdleAlarm, _ifr.Clock + 1);
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-04. Preserves the raw latch until the next IFR-driving event.
    /// 2026-11-28, ac-c64-cia-idle-ack-after-vicii-steal. Advance only up to the callback clock.
    /// </summary>
    private void CatchUpInterrupts(long clock)
    {
        while (_ifr.NextClock < clock && (_ifr.Delay != 0 || _ifr.NewFlags != 0 || _ifr.AckFlags != 0))
            RunInterruptCycle();
        _ifr.NextClock = Math.Max(_ifr.NextClock, clock);
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04. Applies acknowledgement, master bit and raise stages in VICE order.</summary>
    private void RunInterruptCycle()
    {
        var delay = _ifr.Delay;
        if ((delay & AckNow) != 0)
        {
            _ifr.Flags &= (byte)~_ifr.AckFlags;
            if (Revision == ChipRevision.Mos6526)
                _ifr.Flags &= 0x7F;
            _ifr.AckFlags = 0;
        }
        if ((_ifr.NewFlags & _interruptMask) != 0)
        {
            delay |= Revision == ChipRevision.Mos6526 || _ifr.LastRead + 1 == _ifr.NextClock
                ? RaiseNext | MasterNext
                : RaiseNow | MasterNow;
        }
        if ((delay & MasterNow) != 0)
            _ifr.Flags |= IcrMaster;
        if ((delay & RaiseNow) != 0)
            SetIrqOutput(true, _ifr.NextClock);
        _ifr.NewFlags = 0;
        _ifr.Delay = (delay << 1) & ~IfrExpiredLanes;
        _ifr.NextClock++;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04. Advances IFR once at the current source clock.</summary>
    private void AdvanceInterrupts(bool lookAhead = true) => AdvanceInterruptsAt(_ifr.Clock, lookAhead);

    /// <summary>2026-11-28, FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal. Dispatch an IFR callback at its source clock.</summary>
    private void AdvanceInterruptsAt(long clock, bool lookAhead = true)
    {
        CatchUpInterrupts(clock);
        if (_ifr.NextClock != clock)
            return;
        RunInterruptCycle();
        if (lookAhead)
            AnnouncePendingIrq(clock);
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-01/ac-02. Publishes the exact source clock of a pending edge.</summary>
    private void AnnouncePendingIrq() => AnnouncePendingIrq(_ifr.Clock);

    /// <summary>2026-11-28, FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal. Retain the historical edge or idle deadline.</summary>
    private void AnnouncePendingIrq(long clock)
    {
        if ((_ifr.Delay & RaiseNow) != 0)
            SetIrqOutput(true, clock + 1);
        else if ((_ifr.Delay & RaiseNext) != 0)
            _ifr.IdleAlarm = clock + 1;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-01/ac-04. Updates the attached line and keeps its last source stamp.</summary>
    /// <remarks>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Pass the source clock to the physical line on both edges.
    /// 2026-11-26, ac-06. Translate the CIA's local clock to the board
    /// clock while retaining the native one-clock lookahead.
    /// </remarks>
    private void SetIrqOutput(bool asserted, long sourceClock)
    {
        if (asserted && _ifr.LineAsserted)
            return;

        var boardClock = ReadBoardSourceClock is { } readClock
            ? readClock() + (sourceClock - _ifr.Clock)
            : sourceClock;
        if (asserted)
        {
            _ifr.IrqClock = sourceClock;
            _irqLine.Assert(this, boardClock);
        }
        else
            _irqLine.Release(this, boardClock);
        _ifr.LineAsserted = asserted;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-04. Performs the CPU read, acknowledgement and alarm re-arm.</summary>
    private byte ReadInterruptControlRegister()
    {
        SynchronizeTimerInterrupts(TimerInterrupts);
        AdvanceInterrupts(lookAhead: false);
        _ifr.LastRead = _ifr.Clock;
        ArmTimerAlarms(TimerInterrupts);

        // ciacore_do_update_tb / CIA_IM_TBB: the old CIA can raise IRQ
        // while suppressing the Timer B source bit on the next CPU read.
        if (_ifr.TimerBReadQuirk)
        {
            _ifr.Flags &= unchecked((byte)~TimerBInterrupt);
            _ifr.TimerBReadQuirk = false;
        }

        var newer = Revision == ChipRevision.Mos6526A;
        if (newer && (_ifr.Delay & RaiseNow) != 0 && (_ifr.Flags & 0x1F) != 0)
            _ifr.Flags |= IcrMaster;
        var result = _ifr.Flags;
        if (newer)
        {
            if ((_ifr.Flags & 0x9F) != 0)
                _ifr.AckFlags |= (byte)((_ifr.Flags & 0x9F) | IcrMaster);
            _ifr.Delay &= ~MasterNow;
        }
        else
        {
            _ifr.Flags &= IcrMaster;
            _ifr.NewFlags = 0;
        }
        _ifr.Delay = (_ifr.Delay | AckNext | IcrReadNow) & ~RaiseNow;
        SetIrqOutput(false, _ifr.Clock);
        AnnouncePendingIrq();
        return result;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-03/ac-05. Updates the mask and any due IRQ stages.</summary>
    private void WriteInterruptMask(byte value)
    {
        SynchronizeTimerInterrupts(TimerInterrupts);
        AdvanceInterrupts(lookAhead: false);
        if ((value & IcrMaster) != 0)
            _interruptMask |= (byte)(value & 0x7F);
        else
            _interruptMask &= (byte)(~value & 0x7F);

        if ((_ifr.Flags & _interruptMask) != 0)
        {
            if (!_ifr.LineAsserted)
            {
                if (Revision == ChipRevision.Mos6526)
                    _ifr.Delay |= RaiseNext | MasterNext;
                else if ((_ifr.Delay & IcrReadPrevious) == 0)
                    _ifr.Delay |= RaiseNow | MasterNow;
            }
        }
        else if (Revision == ChipRevision.Mos6526 && (_ifr.Delay & AckPrevious) != 0)
            _ifr.Delay &= ~(RaiseNow | MasterNow);

        ArmTimerAlarms((byte)(_interruptMask & TimerInterrupts));
        AnnouncePendingIrq();
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-04. Schedules the next rollover of selected running timers.
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. Keep Timer B's alarm
    /// armed when its queued STEP can underflow on the next gate.
    /// </summary>
    private void ArmTimerAlarms(byte sources)
    {
        _ifr.TimerAlarms &= (byte)~sources;
        if ((sources & TimerAInterrupt) != 0 && _timerA.Running)
            _ifr.TimerAlarms |= TimerAInterrupt;
        if ((sources & TimerBInterrupt) != 0 && _timerB.Running
            && (TimerBCountsPhi2() || TimerBStepWillUnderflow()))
            _ifr.TimerAlarms |= TimerBInterrupt;
    }

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04. Synchronizes timers before their CPU register access.</summary>
    private void SynchronizeTimerRegister(int register)
    {
        var sources = register switch
        {
            0x04 or 0x05 or 0x0E => TimerAInterrupt,
            0x06 or 0x07 => TimerBInterrupt,
            0x0F => TimerInterrupts,
            _ => (byte)0
        };
        if (sources == 0)
            return;

        SynchronizeTimerInterrupts(sources);
        AdvanceInterrupts();
    }
}
