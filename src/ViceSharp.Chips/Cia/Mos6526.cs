using System.Runtime.InteropServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Cia;

/// <summary>
/// MOS 6526 CIA (Complex Interface Adapter) chip.
/// Timer and I/O port emulation with VICE-compatible behavior.
/// </summary>
public sealed partial class Mos6526 : IClockedDevice, IAddressSpace, IInterruptSource
{
    public DeviceId Id => new DeviceId(0x0005);
    public DeviceId SourceId => Id;
    public string Name => "MOS 6526 CIA";
    public uint ClockDivisor => 1;
    public ClockPhase Phase => ClockPhase.Phi2;
    public ushort BaseAddress { get; init; }
    public ushort Size => 64;
    
    // Timer modes
    public enum TimerMode { OneShot, Continuous, Cascade }
    
    // Timer output modes
    public enum TimerOutput { Toggle, Pulse, Continuous }
    
    // Port modes
    public enum PortMode { Input, Output }
    
    // TOD alarm modes
    public enum TodMode { Hours12, Hours24, Alarm12, Alarm24 }
    
    // Interrupt sources
    public enum IrqSource { None, UnderflowA, UnderflowB, Alarm, Serial, Flag }

    /// <summary>2026-11-24, FR-CIA-005 ac-03 and FR-CIA-007. Native CIA revision.</summary>
    public enum ChipRevision { Mos6526, Mos6526A }

    /// <summary>2026-11-24, FR-CIA-007. Revision selected by the machine profile.</summary>
    public ChipRevision Revision { get; init; }

    // Timer A state
    private TimerState _timerA = new();
    private TimerState _timerB = new();

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline. The countdown
    /// stages can drain after changing the input source.
    /// 2026-11-26, FR-CIA-001 ac-timer-b-clock-and-cascade-pipeline,
    /// ac-timer-one-shot-underflow-window, and ac-timer-latch-writes-during-load.
    /// Preserve the in-flight timing stages for both timers.
    /// </summary>
    [Flags]
    internal enum TimerPipeline : byte
    {
        None = 0,
        Count2 = 1,
        Count3 = 2,
        Step = 4,
        ForceLoad = 8,
        Load1 = 16,
        Load = 32,
        OneShot0 = 64,
        OneShot = 128
    }
    
    private struct TimerState
    {
        public ushort Latch;
        public ushort Counter;
        public byte Control;
        public bool Running;
        public TimerPipeline Pipeline;
    }

    // I/O Ports
    private byte _portA;
    private byte _portB;
    private byte _portADir;
    private byte _portBDir;

    private const byte TimerAPortBit = 0x40;
    private const byte TimerBPortBit = 0x80;
    private const byte TimerPortEnabled = 0x02;
    private const byte TimerPortToggleMode = 0x04;
    private byte _timerPortToggles;
    private byte _timerPortPulses;
    private byte _publishedPortB = 0xff;

    public Func<byte>? PortAInput { get; set; }
    public Func<byte>? PortBInput { get; set; }
    public byte PortAExternalInputMask { get; set; }
    public byte PortAOutputLatch => _portA;
    public byte PortBOutputLatch => _portB;
    /// <summary>ICR source flags without the master bit or read acknowledgement.</summary>
    public byte DebugInterruptFlags => (byte)(_ifr.Flags & 0x7F);
    /// <summary>ICR enable mask without read-side effects (lockstep diagnostics).</summary>
    public byte DebugInterruptMask => _interruptMask;
    public byte PortADataDirection => _portADir;
    public byte PortBDataDirection => _portBDir;
    public Action<byte>? PortAOutputChanged { get; set; }
    public Action<byte>? PortBOutputChanged { get; set; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Publish the effective Port A pins and whether a live write changed them.
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. Distinguish a changed DDR from an undump.
    /// </summary>
    internal Action<byte, bool, PortAUpdate>? PortAOutputPublished { get; set; }

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. What caused a Port A pin publication.</summary>
    internal enum PortAUpdate : byte { Undump, RegisterWrite, DirectionChange }
    
    // TOD (Time of Day) clock - VICE-style
    private byte _todTenths;
    private byte _todSeconds;
    private byte _todMinutes;
    private byte _todHours = 1;
    private byte _todAlarmTenths;
    private byte _todAlarmSeconds;
    private byte _todAlarmMinutes;
    private byte _todAlarmHours;

    // TOD read latch (HOUR read latches; TENTHS read unlatches).
    private bool _todLatched;
    private byte _todLatchedTenths;
    private byte _todLatchedSeconds;
    private byte _todLatchedMinutes;
    private byte _todLatchedHours = 1;

    // 2026-11-26, FR-CIA-002 ac-02/ac-03. The board owns the pulse rate,
    // while CRA bit 7 selects a match state in the CIA's divider.
    private bool _todStopped = true;
    private byte _todDivider;
    private int _todCycleCounter;
    private int _todPowerPeriod;
    private int _todPowerTicks;
    private int _todPowerPulse;
    private int _todPowerHz = 50;
    private int _todClockHz;
    private Func<uint, uint>? _drawTodPowerJitter;
    public int TodCyclesPer50HzTick { get; init; } = 1_000_000 / 50;
    public int TodCyclesPer60HzTick { get; init; } = 1_000_000 / 60;
    
    // Interrupt state
    private byte _interruptMask;

    // FR-CIA-005, ciacore_intsdr: events advance one slot per clock.
    // Keep a separate path for cancelled CNT events so closely spaced
    // Timer A underflows also suppress the next toggle after cancellation.
    private const uint CntInTwoClocks = 1u << 0;
    private const uint CntNextClock = 1u << 1;
    private const uint CntNow = 1u << 2;
    private const uint SuppressCntInTwoClocks = 1u << 4;
    private const uint SuppressCntNextClock = 1u << 5;
    private const uint FinishInTwoClocks = 1u << 8;
    private const uint FinishNow = 1u << 10;
    private const uint CntHistoryNow = 1u << 12;
    private const uint CntHistoryHigh = 0xFu << 12;
    private const uint CntHistoryPreviousTwo = 3u << 13;
    private const uint CntHistoryTwoClocksAgo = 1u << 14;
    private const uint LoadSdrNextClock = 1u << 17;
    private const uint LoadSdrNow = 1u << 18;
    private const uint SerialCntEvents = CntInTwoClocks | CntNextClock | CntNow |
        SuppressCntInTwoClocks | SuppressCntNextClock;
    private const uint SerialRetainedEvents = CntNextClock | CntNow | SuppressCntNextClock |
        (FinishInTwoClocks << 1) | FinishNow | (CntHistoryHigh & ~CntHistoryNow) | LoadSdrNow;
    // Pinned VICE core/ciacore.c:77-118. Keep the ready and previously dispatched
    // lanes in a restored native delay word until the stock alarm shifts them out.
    private const uint NativeSuppressCntNow = 1u << 6;
    private const uint NativeFinishInTwoClocks = 1u << 9;
    private const uint NativeFinishNow = 1u << 11;
    private const uint NativeLoadSdr = 1u << 19;
    private const uint NativeSerialEvents = 0x000F0FFF;
    private const uint NativeSerialClear = 0x00111110;
    private byte _sdr;
    private byte _sdrShiftRegister;
    private int _sdrShiftCount;
    private int _srBits;
    private int _sdrShifter;
    private uint _sdrDelay = CntHistoryHigh;
    private bool _nativeSerialTiming;
    private long? _nativeSerialAlarm;
    private bool _nativeSerialTimerUnderflow;
    private bool _sdrForceFinish;
    private bool _cntOutput = true;
    private bool _sdrValid;
    private bool _sdrTransmitting;
    private int _sdrInputEdges;
    private byte _sdrInputShifter;
    private bool _cntInput = true;

    /// <summary>
    /// FR-CIA-005. Level of the serial port pin after the last output shift.
    /// The bit is the MSB that was shifted, held until the next shift.
    /// </summary>
    public bool SerialPortPin { get; private set; }

    /// <summary>FR-CIA-005. SP input sampled on a rising CNT edge.</summary>
    public bool SerialDataIn { get; set; }

    /// <summary>
    /// FR-CIA-005. True after an output shift has produced a CNT edge.
    /// </summary>
    public bool SerialClockPin { get; private set; }
    
    private readonly IBus _bus;
    private readonly IInterruptLine _irqLine;
    public IReadOnlyList<IInterruptLine> ConnectedLines => new[] { _irqLine };
    
    // Registers
    private byte[] _registers = new byte[0x10];

    public Mos6526(IBus bus, IInterruptLine irqLine)
    {
        _bus = bus;
        _irqLine = irqLine;
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry and
    /// ac-tod-alarm-on-changed-value. Complete one tenth when live TOD is running.
    /// </summary>
    public void ClockTod() => ClockTod(_ifr.Clock);

    /// <summary>2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot. Apply TOD at the callback's original deadline.</summary>
    private void ClockTod(long sourceClock)
    {
        if (_todStopped)
            return;

        _todTenths = (byte)((_todTenths + 1) & 0x0F);
        if (_todTenths == 10)
        {
            _todTenths = 0;
            if (AdvanceTodPair(ref _todSeconds) && AdvanceTodPair(ref _todMinutes))
                _todHours = AdvanceTodHour(_todHours);
        }

        CheckTodAlarm(sourceClock);
        AdvanceInterruptsAt(sourceClock);
    }

    /// <summary>2026-11-26, FR-CIA-002 ac-tod-alarm-on-changed-value. Latch a full four-byte match.</summary>
    private void CheckTodAlarm(long? sourceClock = null)
    {
        if (_todTenths == _todAlarmTenths && 
            _todSeconds == _todAlarmSeconds && 
            _todMinutes == _todAlarmMinutes && 
            _todHours == _todAlarmHours)
            LatchInterrupt(0x04, sourceClock);
    }

    /// <summary>
    /// Advances the CIA by one PHI2 clock.
    /// 2026-11-26, FR-CIA-001 ac-stopped-timer-b-force-load.
    /// A stopped Timer B still advances its pending force-load pipeline.
    /// FR-CIA-001 ac-timer-output-pb6-pb7 retains the underflow pulse separately
    /// from the interrupt latch and inverts the persistent toggle on underflow.
    /// </summary>
    public void Tick() => TickCore(deferIdleAlarm: false, sourceOrderedTod: false);

    /// <summary>
    /// 2026-11-28, FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal.
    /// Continue clocking the physical counters when the bus scheduler holds a
    /// CPU read and postpones the idle callback.
    /// </summary>
    internal void TickOnSourceOrderedBoard(bool deferIdleAlarm) => TickCore(deferIdleAlarm, sourceOrderedTod: true);

    /// <summary>
    /// 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot.
    /// Source-ordered boards close TOD alarms after the CPU access. The chip's
    /// other clock domains still advance through their normal PHI2 paths.
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close; TEST-SNP-002/ac-01.
    /// Run a restored native serial callback at its saved source clock.
    /// 2026-12-16, ac-c64-native-cia-serial-timer-dispatch. Dispatch a Timer A serial event after its physical underflow closes.
    /// </summary>
    private void TickCore(bool deferIdleAlarm, bool sourceOrderedTod)
    {
        // Input mode pulses CNT for one tick. Output mode holds the VICE
        // cnt_out_state until the next serial half-cycle.
        if ((_timerA.Control & 0x40) == 0)
            SerialClockPin = false;

        TickInterruptAlarms(deferIdleAlarm);

        bool dispatchNativeSerialTimer = _nativeSerialTimerUnderflow;
        _nativeSerialTimerUnderflow = false;
        if (!_nativeSerialTiming && (_sdrDelay & LoadSdrNow) != 0)
            LoadSerialShifter();

        var timerAUnderflowed = TickTimer(ref _timerA, (_timerA.Control & 0x20) == 0);
        if (timerAUnderflowed)
            UnderflowTimerA();

        if (dispatchNativeSerialTimer)
            QueueTimerSerialEvent();
        TickSerialAlarm();

        // 2026-11-26, FR-CIA-001 ac-timer-b-clock-and-cascade-pipeline.
        // ciacore_intta updates B through the A underflow clock, then queues STEP.
        bool timerBUnderflowed = TickTimer(ref _timerB, TimerBCountsPhi2());
        if (timerBUnderflowed)
            _ifr.QueuedUnderflows |= TimerBInterrupt;
        if (timerAUnderflowed && _timerB.Running && TimerBCountsTimerAUnderflow())
        {
            _timerB.Pipeline |= TimerPipeline.Step;
            if (TimerBStepWillUnderflow())
                _ifr.TimerAlarms |= TimerBInterrupt;
        }

        _timerPortPulses = (byte)((timerAUnderflowed ? TimerAPortBit : 0) | (timerBUnderflowed ? TimerBPortBit : 0));
        _timerPortToggles ^= _timerPortPulses;

        if (sourceOrderedTod)
            _todCycleCounter++;
        else
            TickTodFromCycleSource();
        _ifr.Clock++;
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-002 ac-02. Bind the board's oscillator, power frequency
    /// and shared VICE-compatible jitter source before the board starts.
    /// </summary>
    internal void ConfigureTodPowerSource(int clockHz, int powerHz, Func<uint, uint> drawJitter)
    {
        _todClockHz = clockHz;
        _todPowerHz = powerHz;
        _drawTodPowerJitter = drawJitter;
    }

    /// <summary>2026-11-26, FR-CIA-002 ac-02/ac-03. Clock the six-state divider from the external power alarm.</summary>
    private void TickTodFromCycleSource()
    {
        if (++_todCycleCounter < TodPowerPeriod)
            return;

        _todCycleCounter = 0;
        ApplyTodPowerPulse(_ifr.Clock);
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot. Calculate the due source
    /// clock after PHI2. The counter has already included the closing clock.
    /// </summary>
    internal long PendingSourceOrderedTodClock => _todCycleCounter > TodPowerPeriod
        ? _ifr.Clock - (_todCycleCounter - TodPowerPeriod)
        : long.MaxValue;

    /// <summary>
    /// 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot.
    /// Rebase the next power deadline to the dispatch clock and apply IFR at
    /// the original alarm deadline, following pinned ciacore_inttod_entry.
    /// </summary>
    internal void CompleteSourceOrderedTod(long originalDeadline)
    {
        _todCycleCounter = 1;
        ApplyTodPowerPulse(originalDeadline);
    }

    /// <summary>2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot. Execute one due mains pulse.</summary>
    private void ApplyTodPowerPulse(long originalDeadline)
    {
        if (_todClockHz != 0)
            ScheduleNextTodPowerPulse();

        if (!_todStopped)
        {
            int match = (_timerA.Control & 0x80) != 0 ? 4 : 5;
            if (_todDivider == match)
            {
                _todDivider = 0;
                ClockTod(originalDeadline);
                return;
            }

            _todDivider = (byte)((_todDivider + 1) % 6);
        }

        AdvanceInterruptsAt(originalDeadline);
    }

    /// <summary>2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot. The current nominal or scheduled period.</summary>
    private int TodPowerPeriod => _todPowerPeriod > 0 ? _todPowerPeriod : NominalTodPeriod();

    /// <summary>
    /// 2026-11-26, FR-CIA-002 ac-02 and TR-DET-001 ac-vice-random-stream.
    /// Use the power phase and proportional correction from pinned ciacore.c:1879–1905.
    /// </summary>
    private void ScheduleNextTodPowerPulse()
    {
        int expected = _todPowerPulse * _todClockHz / _todPowerHz;
        int period = NominalTodPeriod();
        if (_todPowerTicks != expected && _drawTodPowerJitter is { } draw)
            period += (_todPowerTicks < expected ? 1 : -1) * (int)draw(3);

        if (++_todPowerPulse == _todPowerHz)
        {
            period = _todClockHz - _todPowerTicks;
            _todPowerPulse = 0;
            _todPowerTicks = 0;
        }
        else
        {
            _todPowerTicks += period;
        }

        _todPowerPeriod = period;
    }

    /// <summary>2026-11-26, FR-CIA-002 ac-02. Nominal period before VICE's power-phase correction.</summary>
    private int NominalTodPeriod() => _todClockHz != 0 ? _todClockHz / _todPowerHz
        : _todPowerHz == 50 ? TodCyclesPer50HzTick : TodCyclesPer60HzTick;

    public void Reset()
    {
        Array.Clear(_registers);
        _timerA = CreateResetTimer();
        _timerB = CreateResetTimer();
        _portA = 0;
        _portB = 0;
        _portADir = 0;
        _portBDir = 0;
        // ciacore_reset clears OUT and the last published port byte, but
        // leaves the toggle latches until a new START write or underflow.
        _timerPortPulses = 0;
        _publishedPortB = 0xff;
        ResetTod();
        _interruptMask = 0;
        _ifr = NewIrqPipeline();
        _sdr = 0;
        _sdrShiftRegister = 0;
        _sdrShiftCount = 0;
        _sdrTransmitting = false;
        _srBits = 0;
        _sdrShifter = 0;
        _sdrDelay = CntHistoryHigh;
        _nativeSerialTiming = false;
        _nativeSerialAlarm = null;
        _nativeSerialTimerUnderflow = false;
        _sdrForceFinish = false;
        _cntOutput = true;
        _sdrValid = false;
        _sdrInputShifter = 0;
        // VICE ciacore_reset sets sr_bits to 0. A leftover count latches
        // the next input byte before eight new CNT edges.
        _sdrInputEdges = 0;
        _cntInput = true;
        SerialDataIn = false;
        _irqLine.Release(this);
    }

    /// <summary>2026-11-28, FR-CIA-002. Reset TOD before releasing the CIA interrupt line.</summary>
    private void ResetTod()
    {
        _todTenths = 0;
        _todSeconds = 0;
        _todMinutes = 0;
        _todHours = 1;
        _todAlarmTenths = 0;
        _todAlarmSeconds = 0;
        _todAlarmMinutes = 0;
        _todAlarmHours = 0;
        _todLatched = false;
        _todLatchedTenths = 0;
        _todLatchedSeconds = 0;
        _todLatchedMinutes = 0;
        _todLatchedHours = 1;
        _todStopped = true;
        _todDivider = 0;
        _todCycleCounter = 0;
    }

    /// <summary>
    /// Snapshot-resume state injection (TR-LOCKSTEP-VSF-001): adopts the .vsf
    /// CIA module state a resumed machine needs - port output latches and data
    /// directions, the LIVE timer counters with their reload latches, the
    /// control registers (bit 0 = running, force-load bit 4 masked off exactly
    /// like the CRA/CRB write path), the latched interrupt flags, and the ICR
    /// interrupt-enable mask (ciacore irq_enabled). Timers resume mid-count
    /// with no start-pipeline delay, matching VICE's restored ciat state.
    /// </summary>
    /// <summary>
    /// Symmetric capture of the state <see cref="InjectSnapshotState"/> restores
    /// (FIX-XSNAPWARP-001: the in-app machine snapshot). The control registers are
    /// reconstructed with the LIVE run bit (a one-shot underflow clears
    /// <c>Running</c> without touching the stored control byte), so
    /// capture-&gt;inject round-trips the timers exactly.
    /// </summary>
    /// <returns>The CIA snapshot state, field-for-field what injection consumes.</returns>
    internal CiaSnapshotState CaptureSnapshotState() => new(
        _portA,
        _portB,
        _portADir,
        _portBDir,
        _timerA.Counter,
        _timerA.Latch,
        _timerB.Counter,
        _timerB.Latch,
        (byte)((_timerA.Control & 0xFE) | (_timerA.Running ? 1 : 0)),
        (byte)((_timerB.Control & 0xFE) | (_timerB.Running ? 1 : 0)),
        DebugInterruptFlags,
        _interruptMask);

    /// <summary>
    /// FR-SNP-003. Partial SP input that has not yet latched SDR.
    /// VICE ciacore saves <c>sr_bits</c> and the shifter beside the CIA
    /// registers. These fields stay off <see cref="CiaSnapshotState"/> so
    /// the fixed v2 machine-snapshot payload does not grow.
    /// </summary>
    internal (byte Shifter, int Edges, bool DataIn, bool ClockIn) CaptureSerialInput()
        => (_sdrInputShifter, _sdrInputEdges, SerialDataIn, _cntInput);

    /// <summary>
    /// Puts an unfinished input byte back after <see cref="InjectSnapshotState"/>.
    /// Register writes do not rebuild the shifter. VICE snapshots
    /// <c>sp_in_state</c> with the shifter. The held SP pin is sampled by
    /// later CNT edges. 2026-11-28, ac-c64-native-cia-cnt-input. Restore
    /// the held CNT input silently and independently of the output pin.
    /// </summary>
    internal void InjectSerialInput(byte shifter, int edges, bool dataIn, bool clockIn)
    {
        _sdrInputShifter = shifter;
        _sdrInputEdges = edges;
        SerialDataIn = dataIn;
        _cntInput = clockIn;
    }

    /// <summary>
    /// FR-SNP-003. VICE ciat_save_snapshot stores the timer state word. The fixed
    /// v2 <see cref="CiaSnapshotState"/> payload contains registers only.
    /// 2026-11-26, FR-CIA-001 ac-timer-b-clock-and-cascade-pipeline. Capture
    /// both timers' pending stages for exact in-process replay.
    /// </summary>
    internal (TimerPipeline A, TimerPipeline B) CaptureTimerPipeline() => (_timerA.Pipeline, _timerB.Pipeline);

    /// <summary>2026-11-26, FR-SNP-003. Restore both timer pipelines after register injection.</summary>
    internal void InjectTimerPipeline(TimerPipeline a, TimerPipeline b)
    {
        _timerA.Pipeline = a;
        _timerB.Pipeline = b;
    }

    /// <summary>
    /// FR-SNP-003. Live timer run flags. <see cref="InjectSnapshotState"/>
    /// treats a one-shot Timer B whose counter equals its latch as stopped.
    /// That matches a completed VSF one-shot. A force-load that has not
    /// counted yet has the same register picture and is still running.
    /// These flags stay off <see cref="CiaSnapshotState"/>.
    /// </summary>
    internal (bool RunA, bool RunB) CaptureTimerRunning() => (_timerA.Running, _timerB.Running);

    /// <summary>Puts the live run flags back after the VSF one-shot heuristic.</summary>
    internal void InjectTimerRunning(bool runA, bool runB)
    {
        _timerA.Running = runA;
        _timerB.Running = runB;
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7 and FR-SNP-003.
    /// Holds the resolved timer pin latches, the last driven pins, and the
    /// written START bits (which can differ from the live one-shot run bits).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct TimerPortBReplay(byte Toggles, byte Pulses, byte Published, byte StartA, byte StartB);

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Capture state beyond the CIA register image.</summary>
    internal TimerPortBReplay CaptureTimerPortB() =>
        new(_timerPortToggles, _timerPortPulses, _publishedPortB,
            (byte)(_timerA.Control & 1), (byte)(_timerB.Control & 1));

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Restore the last port drive and current timer pins.</summary>
    internal void InjectTimerPortB(TimerPortBReplay state)
    {
        _timerPortToggles = state.Toggles;
        _timerPortPulses = state.Pulses;
        _registers[0x0E] = _timerA.Control = (byte)((_timerA.Control & 0xfe) | state.StartA);
        _registers[0x0F] = _timerB.Control = (byte)((_timerB.Control & 0xfe) | state.StartB);
        PublishPortB(state.Published);
    }

    /// <summary>
    /// FR-SNP-003. Completed SDR. VICE ciacore saves CIA_SDR. A bus write
    /// cannot restore it while character ROM is mapped over I/O, and
    /// <see cref="CiaSnapshotState"/> does not carry the byte.
    /// </summary>
    internal byte CaptureSdr() => _sdr;

    /// <summary>Puts a completed SDR byte back after register injection.</summary>
    internal void InjectSdr(byte value)
    {
        _sdr = value;
        _registers[0x0C] = value;
    }

    /// <summary>
    /// FR-SNP-003. Time-of-day clock, alarm, latch, and the cycle count
    /// toward the next tick. VICE ciacore saves these beside the CIA
    /// registers. They stay off <see cref="CiaSnapshotState"/>. A bus write
    /// cannot reach them while character ROM covers I/O.
    /// </summary>
    internal readonly struct TodReplayState
    {
        public byte Tenths { get; init; }
        public byte Seconds { get; init; }
        public byte Minutes { get; init; }
        public byte Hours { get; init; }
        public byte AlarmTenths { get; init; }
        public byte AlarmSeconds { get; init; }
        public byte AlarmMinutes { get; init; }
        public byte AlarmHours { get; init; }
        public bool Latched { get; init; }
        public byte LatchedTenths { get; init; }
        public byte LatchedSeconds { get; init; }
        public byte LatchedMinutes { get; init; }
        public byte LatchedHours { get; init; }
        public int CycleCounter { get; init; }
        public bool Stopped { get; init; }
        public byte Divider { get; init; }
        public int PowerPeriod { get; init; }
        public int PowerTicks { get; init; }
        public int PowerPulse { get; init; }
        public int ClockHz { get; init; }
        public int PowerHz { get; init; }
    }

    /// <summary>Copies the TOD clock that <see cref="InjectTod"/> writes back.</summary>
    internal TodReplayState CaptureTod() => new()
    {
        Tenths = _todTenths,
        Seconds = _todSeconds,
        Minutes = _todMinutes,
        Hours = _todHours,
        AlarmTenths = _todAlarmTenths,
        AlarmSeconds = _todAlarmSeconds,
        AlarmMinutes = _todAlarmMinutes,
        AlarmHours = _todAlarmHours,
        Latched = _todLatched,
        LatchedTenths = _todLatchedTenths,
        LatchedSeconds = _todLatchedSeconds,
        LatchedMinutes = _todLatchedMinutes,
        LatchedHours = _todLatchedHours,
        CycleCounter = _todCycleCounter,
        Stopped = _todStopped,
        Divider = _todDivider,
        PowerPeriod = _todPowerPeriod,
        PowerTicks = _todPowerTicks,
        PowerPulse = _todPowerPulse,
        ClockHz = _todClockHz,
        PowerHz = _todPowerHz
    };

    /// <summary>Puts the TOD clock back after register injection.</summary>
    internal void InjectTod(TodReplayState state)
    {
        _todTenths = state.Tenths;
        _todSeconds = state.Seconds;
        _todMinutes = state.Minutes;
        _todHours = state.Hours;
        _todAlarmTenths = state.AlarmTenths;
        _todAlarmSeconds = state.AlarmSeconds;
        _todAlarmMinutes = state.AlarmMinutes;
        _todAlarmHours = state.AlarmHours;
        _todLatched = state.Latched;
        _todLatchedTenths = state.LatchedTenths;
        _todLatchedSeconds = state.LatchedSeconds;
        _todLatchedMinutes = state.LatchedMinutes;
        _todLatchedHours = state.LatchedHours;
        _todCycleCounter = state.CycleCounter;
        _todStopped = state.Stopped;
        _todDivider = state.Divider;
        _todPowerPeriod = state.PowerPeriod;
        _todPowerTicks = state.PowerTicks;
        _todPowerPulse = state.PowerPulse;
        _todClockHz = state.ClockHz;
        _todPowerHz = state.PowerHz;
    }

    /// <summary>
    /// FR-SNP-003. In-progress SP output shift. VICE ciacore saves the
    /// shifter and the bit count. <see cref="InjectSnapshotState"/> does
    /// not carry them, and a fresh CIA would start the byte over.
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close.
    /// Keep the imported native alarm in the same local clock domain as the CIA interrupt state.
    /// 2026-12-16, ac-c64-native-cia-serial-timer-dispatch. Retain the pending Timer A serial event across rollback.
    /// </summary>
    internal readonly struct SerialOutputReplayState
    {
        public byte ShiftRegister { get; init; }
        public int ShiftCount { get; init; }
        public bool Transmitting { get; init; }
        public bool PortPin { get; init; }
        public bool ClockPin { get; init; }
        public int SrBits { get; init; }
        public int Shifter { get; init; }
        public uint Delay { get; init; }
        public bool ForceFinish { get; init; }
        public bool CntOutput { get; init; }
        public bool Valid { get; init; }
        public bool NativeTiming { get; init; }
        public long? NativeAlarm { get; init; }
        public bool NativeTimerUnderflow { get; init; }
    }

    /// <summary>Copies the output shift that <see cref="InjectSerialOutput"/> writes back.</summary>
    internal SerialOutputReplayState CaptureSerialOutput() => new()
    {
        ShiftRegister = _sdrShiftRegister,
        ShiftCount = _sdrShiftCount,
        Transmitting = _sdrTransmitting,
        PortPin = SerialPortPin,
        ClockPin = SerialClockPin,
        SrBits = _srBits,
        Shifter = _sdrShifter,
        Delay = _sdrDelay,
        ForceFinish = _sdrForceFinish,
        CntOutput = _cntOutput,
        Valid = _sdrValid,
        NativeTiming = _nativeSerialTiming,
        NativeAlarm = _nativeSerialAlarm,
        NativeTimerUnderflow = _nativeSerialTimerUnderflow
    };

    /// <summary>Continues an output byte that was mid-shift at capture.</summary>
    internal void InjectSerialOutput(SerialOutputReplayState state)
    {
        _sdrShiftRegister = state.ShiftRegister;
        _sdrShiftCount = state.ShiftCount;
        _sdrTransmitting = state.Transmitting;
        SerialPortPin = state.PortPin;
        SerialClockPin = state.ClockPin;
        _srBits = state.SrBits;
        _sdrShifter = state.Shifter;
        _sdrDelay = state.Delay;
        _sdrForceFinish = state.ForceFinish;
        _cntOutput = state.CntOutput;
        _sdrValid = state.Valid;
        _nativeSerialTiming = state.NativeTiming;
        _nativeSerialAlarm = state.NativeAlarm;
        _nativeSerialTimerUnderflow = state.NativeTimerUnderflow;
    }

    /// <summary>
    /// Installs the CIA snapshot registers and timer state.
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
    /// Use the loaded latch and line separately when native IFR stages are supplied.
    /// </summary>
    internal void InjectSnapshotState(
        byte portA,
        byte portB,
        byte ddrA,
        byte ddrB,
        ushort timerACounter,
        ushort timerALatch,
        ushort timerBCounter,
        ushort timerBLatch,
        byte cra,
        byte crb,
        byte interruptFlags,
        byte irqMask,
        IrqPipelineReplayState? interruptPipeline = null)
    {
        _portA = portA;
        _portB = portB;
        _portADir = ddrA;
        _portBDir = ddrB;

        _timerA.Counter = timerACounter;
        _timerA.Latch = timerALatch;
        _timerA.Control = (byte)(cra & 0xEF);
        _timerA.Running = (cra & 0x01) != 0;
        _timerA.Pipeline = GetSteadyTimerPipeline(_timerA, (cra & 0x20) == 0);
        _registers[0x0E] = _timerA.Control;

        _timerB.Counter = timerBCounter;
        _timerB.Latch = timerBLatch;
        _timerB.Control = (byte)(crb & 0xEF);
        // VICE ciacore_read returns (CRB & ~START) | running. A one-shot
        // saved with the counter at its reload latch is stopped, so the
        // readable START bit is clear (Wolf64 menu VSF: TB remains $04FF).
        var timerBOneShotStoppedAtLatch =
            (crb & 0x09) == 0x09 && timerBCounter == timerBLatch;
        _timerB.Running = (crb & 0x01) != 0 && !timerBOneShotStoppedAtLatch;
        _timerB.Pipeline = GetSteadyTimerPipeline(_timerB, TimerBCountsPhi2());
        _registers[0x0F] = _timerB.Control;

        _interruptMask = (byte)(irqMask & 0x7F);
        if (interruptPipeline is { } loaded)
        {
            loaded.Flags = interruptFlags;
            InjectIrqPipeline(loaded);
        }
        else
        {
            _ifr = NewIrqPipeline();
            _ifr.Flags = (byte)(interruptFlags & 0x7F);
            var asserted = (_ifr.Flags & _interruptMask) != 0;
            if (asserted)
                _ifr.Flags |= IcrMaster;
            SetIrqOutput(asserted, _ifr.Clock);
        }
        ArmTimerAlarms(TimerInterrupts);
        // VICE ciacore_snapshot_read_module calls undump_ciapa with
        // PRA | ~DDRA. The live write path uses the same pin value.
        // Assigning the latches alone leaves the VIC bank at power-up
        // when the $DD00 write was not replayed through the bus.
        PublishPortA(ComposePortPins(_portA, _portADir), liveChange: false, PortAUpdate.Undump);
        _timerPortToggles = 0;
        _timerPortPulses = 0;
        _publishedPortB = ComposePortPins(_portB, _portBDir);
        PortBOutputChanged?.Invoke(_publishedPortB);
    }

    public byte Peek(ushort address)
    {
        // VICE peek does not ack ICR or latch TOD (ciacore.c read_icr is the
        // CPU read path only). Lockstep dumps Peek $DC0D.
        int register = (address - BaseAddress) & 0x0F;
        return register switch
        {
            0x00 => ReadPortValue(_portA, _portADir, PortAInput, PortAExternalInputMask),
            0x01 => ApplyTimerPortB(ReadPortValue(_portB, _portBDir, PortBInput)),
            0x02 => _portADir,
            0x03 => _portBDir,
            0x04 => (byte)_timerA.Counter,
            0x05 => (byte)(_timerA.Counter >> 8),
            0x06 => (byte)_timerB.Counter,
            0x07 => (byte)(_timerB.Counter >> 8),
            0x08 => _todLatched ? _todLatchedTenths : _todTenths,
            0x09 => _todLatched ? _todLatchedSeconds : _todSeconds,
            0x0A => _todLatched ? _todLatchedMinutes : _todMinutes,
            0x0B => _todLatched ? _todLatchedHours : _todHours,
            0x0C => _sdr,
            0x0D => _ifr.Flags,
            0x0E => ReadControl(_timerA.Control, _timerA.Running),
            0x0F => ReadControl(_timerB.Control, _timerB.Running),
            _ => _registers[register]
        };
    }

    public byte Read(ushort address)
    {
        int register = (address - BaseAddress) & 0x0F;
        SynchronizeTimerRegister(register);
        return register switch
        {
            0x00 => ReadPortValue(_portA, _portADir, PortAInput, PortAExternalInputMask),
            0x01 => ApplyTimerPortB(ReadPortValue(_portB, _portBDir, PortBInput)),
            0x02 => _portADir,
            0x03 => _portBDir,
            0x04 => (byte)_timerA.Counter,
            0x05 => (byte)(_timerA.Counter >> 8),
            0x06 => (byte)_timerB.Counter,
            0x07 => (byte)(_timerB.Counter >> 8),
            0x08 or 0x09 or 0x0A or 0x0B => ReadTod(register),
            0x0C => _sdr,
            0x0D => ReadInterruptControlRegister(),
            // VICE ciacore.c CIA_CRA and CIA_CRB: (c_cia & ~CIA_CR_START) | running.
            0x0E => ReadControl(_timerA.Control, _timerA.Running),
            0x0F => ReadControl(_timerB.Control, _timerB.Running),
            _ => _registers[register]
        };
    }

    private static byte ReadControl(byte control, bool running)
        => (byte)((control & 0xFE) | (running ? 1 : 0));

    /// <summary>2026-11-26, FR-CIA-002 ac-04. Synchronize the read buffer when it is unlocked.</summary>
    private byte ReadTod(int register)
    {
        // Reading HOUR latches a snapshot of the current TOD; subsequent
        // reads of MIN/SEC return the latched values until TENTHS is read.
        if (!_todLatched)
        {
            _todLatchedTenths = _todTenths;
            _todLatchedSeconds = _todSeconds;
            _todLatchedMinutes = _todMinutes;
            _todLatchedHours = _todHours;
        }
        if (register == 0x08)
            _todLatched = false;
        else if (register == 0x0B)
            _todLatched = true;

        return register switch
        {
            0x08 => _todLatchedTenths,
            0x09 => _todLatchedSeconds,
            0x0A => _todLatchedMinutes,
            _ => _todLatchedHours
        };
    }

    public void Write(ushort address, byte value)
    {
        int register = (address - BaseAddress) & 0x0F;
        SynchronizeTimerRegister(register);
        _registers[register] = value;
        if (TryWriteTimer(register, value))
            return;
        
        switch (register)
        {
            case 0x0B: WriteTodOrAlarm(register, ref _todHours, ref _todAlarmHours, value); break;
            case 0x0A: WriteTodOrAlarm(register, ref _todMinutes, ref _todAlarmMinutes, value); break;
            case 0x09: WriteTodOrAlarm(register, ref _todSeconds, ref _todAlarmSeconds, value); break;
            case 0x08: WriteTodOrAlarm(register, ref _todTenths, ref _todAlarmTenths, value); break;

            case 0x0C:
                _sdr = value;
                _registers[0x0C] = value;
                if ((_timerA.Control & 0x40) != 0)
                    QueueSerialEvent(LoadSdrNextClock, NativeLoadSdr >> 1);

                break;
                
            // Ports
            case 0x00:
                WritePortA(ref _portA, value);
                break;
            case 0x02:
                WritePortA(ref _portADir, value, directionRegister: true);
                break;
            case 0x01:
                _portB = value;
                PublishPortB();
                break;
            case 0x03:
                _portBDir = value;
                PublishPortB();
                break;
            
            // Interrupt mask
            case 0x0D:
                WriteInterruptMask(value);
                break;
        }
    }

    /// <summary>Dispatch a synchronized timer-register write after storing its raw byte.</summary>
    /// <remarks>2026-12-12, FR-CIA-001/ac-timer-latch-writes-during-load and ac-07: factor the existing latch/control paths without changing LOAD or alarm order.</remarks>
    /// <param name="register">Mirrored CIA register number, already synchronized by the caller.</param>
    /// <param name="value">Original guest write byte.</param>
    /// <returns>True after handling one of the six timer registers; false for every other register.</returns>
    private bool TryWriteTimer(int register, byte value)
    {
        switch (register)
        {
            case 0x04:
                WriteTimerLatchLow(ref _timerA, value);
                ArmTimerAlarms(TimerAInterrupt);
                break;
            case 0x05:
                WriteTimerLatchHigh(ref _timerA, value);
                ArmTimerAlarms(TimerAInterrupt);
                break;
            case 0x0E:
                WriteTimerAControl(register, value);
                break;
            case 0x06:
                WriteTimerLatchLow(ref _timerB, value);
                ArmTimerAlarms(TimerBInterrupt);
                break;
            case 0x07:
                WriteTimerLatchHigh(ref _timerB, value);
                ArmTimerAlarms(TimerBInterrupt);
                break;
            case 0x0F:
                WriteTimerBControl(register, value);
                break;
            default:
                return false;
        }
        return true;
    }

    /// <summary>Apply the existing Timer A control, serial-direction, alarm, and port sequence.</summary>
    /// <remarks>2026-12-12, FR-CIA-001/ac-07 and ac-timer-output-pb6-pb7: retain force-load scheduling and output-latch ordering.</remarks>
    /// <param name="register">Control register slot receiving the stored control byte.</param>
    /// <param name="value">Original guest control byte, including the transient force-load strobe.</param>
    private void WriteTimerAControl(int register, byte value)
    {
        var wasOutput = (_timerA.Control & 0x40) != 0;
        UpdateTimerControl(ref _timerA, register, value, TimerAPortBit);
        var nowOutput = (_timerA.Control & 0x40) != 0;
        if (wasOutput != nowOutput)
            ChangeSerialDirection(nowOutput);
        ScheduleForceLoad(ref _timerA, value);
        ArmTimerAlarms(TimerAInterrupt);
        PublishPortB();
    }

    /// <summary>Apply Timer B control while retaining its Timer A underflow alarm selection.</summary>
    /// <remarks>2026-12-12, FR-CIA-001/ac-07 and ac-timer-b-clock-and-cascade-pipeline: retain the existing force-load and cascade scheduling.</remarks>
    /// <param name="register">Control register slot receiving the stored control byte.</param>
    /// <param name="value">Original guest control byte.</param>
    private void WriteTimerBControl(int register, byte value)
    {
        UpdateTimerControl(ref _timerB, register, value, TimerBPortBit);
        ScheduleForceLoad(ref _timerB, value);
        ArmTimerAlarms(TimerBCountsTimerAUnderflow() ? TimerInterrupts : TimerBInterrupt);
        PublishPortB();
    }

    /// <summary>FR-CIA-001/ac-07. Apply the shared START edge and control-register writes before timer-specific scheduling.</summary>
    private void UpdateTimerControl(ref TimerState timer, int register, byte value, byte portBit)
    {
        bool starts = (value & 1) != 0;
        if (starts && (timer.Control & 1) == 0)
            _timerPortToggles |= portBit;
        timer.Control = (byte)(value & 0xEF);
        _registers[register] = timer.Control;
        timer.Running = starts;
    }

    public bool HandlesAddress(ushort address) => address >= BaseAddress && address < BaseAddress + 0x0100;

    private static byte ReadPortValue(byte outputLatch, byte dataDirection, Func<byte>? inputReader, byte externalInputMask = 0)
    {
        byte input = inputReader?.Invoke() ?? (byte)0xFF;
        var value = (byte)((outputLatch & dataDirection) | (input & ~dataDirection));
        return (byte)((value & ~externalInputMask) | (input & externalInputMask));
    }

    private static byte ComposePortPins(byte outputLatch, byte dataDirection)
    {
        return (byte)(outputLatch | ~dataDirection);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Compare the full driven pin byte before and after either port-register write.
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. Report only an actual DDR change as such.
    /// </summary>
    private void WritePortA(ref byte register, byte value, bool directionRegister = false)
    {
        byte previous = ComposePortPins(_portA, _portADir);
        var update = directionRegister && register != value ? PortAUpdate.DirectionChange : PortAUpdate.RegisterWrite;
        register = value;
        byte pins = ComposePortPins(_portA, _portADir);
        PublishPortA(pins, liveChange: pins != previous, update);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Publish the pins to the existing port hook, then signal the owning interface.
    /// </summary>
    private void PublishPortA(byte pins, bool liveChange, PortAUpdate update)
    {
        PortAOutputChanged?.Invoke(pins);
        PortAOutputPublished?.Invoke(pins, liveChange, update);
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Overlay the enabled
    /// timer pins on either the read inputs or the write-driven port pins.
    /// </summary>
    private byte ApplyTimerPortB(byte pins)
    {
        pins = ApplyTimerPortBit(pins, _timerA.Control, TimerAPortBit);
        return ApplyTimerPortBit(pins, _timerB.Control, TimerBPortBit);
    }

    private byte ApplyTimerPortBit(byte pins, byte control, byte mask)
    {
        if ((control & TimerPortEnabled) == 0)
            return pins;
        byte levels = (control & TimerPortToggleMode) != 0 ? _timerPortToggles : _timerPortPulses;
        return (byte)((pins & ~mask) | (levels & mask));
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Publish driven Port B after a register write.</summary>
    private void PublishPortB() => PublishPortB(ApplyTimerPortB(ComposePortPins(_portB, _portBDir)));

    private void PublishPortB(byte pins)
    {
        if (_publishedPortB == pins)
            return;

        _publishedPortB = pins;
        PortBOutputChanged?.Invoke(pins);
    }

    private static TimerState CreateResetTimer() => new()
    {
        Latch = 0xFFFF,
        Counter = 0xFFFF
    };

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-07. Schedule VICE's FLOAD to LOAD1 to LOAD
    /// sequence. The register write path masks the strobe from readback.
    /// A subsequent write replaces FLOAD and preserves any stage already advanced.
    /// </summary>
    private static void ScheduleForceLoad(ref TimerState timer, byte control)
    {
        timer.Pipeline &= ~TimerPipeline.ForceLoad;
        if ((control & 0x10) != 0)
            timer.Pipeline |= TimerPipeline.ForceLoad;
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-06/ac-timer-latch-writes-during-load. During LOAD, change the counter low byte too.</summary>
    private static void WriteTimerLatchLow(ref TimerState timer, byte value)
    {
        timer.Latch = (ushort)((timer.Latch & 0xFF00) | value);
        if ((timer.Pipeline & TimerPipeline.Load) != TimerPipeline.None)
            timer.Counter = (ushort)((timer.Counter & 0xFF00) | value);
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-06/ac-timer-latch-writes-during-load. Copy the full latch during LOAD or while stopped.</summary>
    private static void WriteTimerLatchHigh(ref TimerState timer, byte value)
    {
        timer.Latch = (ushort)((timer.Latch & 0x00FF) | (value << 8));
        if (!timer.Running || (timer.Pipeline & TimerPipeline.Load) != TimerPipeline.None)
            timer.Counter = timer.Latch;
    }

    /// <summary>2026-11-26, FR-SNP-003. Infer steady stages for register-only snapshots.</summary>
    private static TimerPipeline GetSteadyTimerPipeline(TimerState timer, bool phi2)
    {
        var steady = timer.Running && phi2 ? TimerPipeline.Count2 | TimerPipeline.Count3 : TimerPipeline.None;
        if ((timer.Control & 0x08) != 0)
            steady |= TimerPipeline.OneShot0 | TimerPipeline.OneShot;
        return steady;
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline. The previous
    /// COUNT3 decrements the counter before the transition.
    /// 2026-11-26, FR-CIA-001 ac-03, ac-timer-b-clock-and-cascade-pipeline, and
    /// ac-timer-one-shot-underflow-window. Advance the VICE stages and resolve
    /// underflow, reload, and live START in native order (ciatimer.c:130-160,
    /// ciatimer.h:321-341).
    /// </summary>
    private static bool TickTimer(ref TimerState timer, bool phi2)
    {
        var old = timer.Pipeline;
        if ((old & TimerPipeline.Count3) != TimerPipeline.None && timer.Counter != 0)
            timer.Counter--;

        var next = timer.Running && phi2 ? TimerPipeline.Count2 : TimerPipeline.None;
        if ((old & TimerPipeline.Count2) != TimerPipeline.None ||
            (timer.Running && (old & TimerPipeline.Step) != TimerPipeline.None))
            next |= TimerPipeline.Count3;
        if ((old & TimerPipeline.ForceLoad) != TimerPipeline.None)
            next |= TimerPipeline.Load1;
        if ((old & TimerPipeline.Load1) != TimerPipeline.None)
            next |= TimerPipeline.Load;
        if ((timer.Control & 0x08) != 0)
            next |= TimerPipeline.OneShot0;
        if ((old & TimerPipeline.OneShot0) != TimerPipeline.None)
            next |= TimerPipeline.OneShot;

        bool underflow = timer.Counter == 0 && (next & TimerPipeline.Count3) != TimerPipeline.None;
        if (underflow)
            next |= TimerPipeline.Load;
        if ((next & TimerPipeline.Load) != TimerPipeline.None)
        {
            timer.Counter = timer.Latch;
            next &= ~TimerPipeline.Count3;
        }
        if (underflow && (next & (TimerPipeline.OneShot0 | TimerPipeline.OneShot)) != TimerPipeline.None)
        {
            timer.Running = false;
            next &= ~TimerPipeline.Count2;
        }

        timer.Pipeline = next;
        return underflow;
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-timer-dispatch; TEST-SNP-002/ac-01.
    /// Record the physical underflow separately from the native alarm taking effect on the following source slot.</summary>
    private void UnderflowTimerA()
    {
        _ifr.QueuedUnderflows |= TimerAInterrupt;
        if (_nativeSerialTiming)
            _nativeSerialTimerUnderflow = true;
        else
            QueueTimerSerialEvent();
    }

    /// <summary>2026-12-16, ac-c64-native-cia-serial-timer-dispatch. Inspect the shifter and adjacent CNT lanes at the dispatch clock.</summary>
    private void QueueTimerSerialEvent()
    {
        // VICE ciacore_intta: output mode (CRA bit 6) advances one
        // half-cycle per Timer A underflow. Input mode is CNT-driven.
        if ((_timerA.Control & 0x40) != 0 && (_srBits != 0 || _sdrValid))
        {
            var pendingMask = _nativeSerialTiming ? CntNow | NativeSuppressCntNow : CntNextClock | SuppressCntNextClock;
            var adjacentUnderflow = (_sdrDelay & pendingMask) != 0;
            var feed = adjacentUnderflow ? SuppressCntInTwoClocks : CntInTwoClocks;
            QueueSerialEvent(feed, feed << 1);
        }
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-04. Load or queue the effective SDR write.</summary>
    private void LoadSerialShifter()
    {
        if (_srBits == 0)
        {
            _srBits = 16;
            _sdrShifter = _sdr << 1;
            _sdrTransmitting = true;
        }
        else if (_srBits == 1)
        {
            _sdrShifter |= _sdr;
            _srBits = 17;
        }
        else
            _sdrValid = true;
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close. Schedule a serial event at its source cycle.</summary>
    private void QueueSerialEvent(uint legacyFeed, uint nativeFeed)
    {
        _sdrDelay |= _nativeSerialTiming ? nativeFeed : legacyFeed;
        if (_nativeSerialTiming)
            _nativeSerialAlarm = _ifr.Clock;
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close. Dispatch and rearm the stock serial alarm.</summary>
    private void TickSerialAlarm()
    {
        uint history = _sdrDelay & CntHistoryHigh;
        if (!_nativeSerialTiming)
        {
            if (_sdrDelay != history || (history != 0 && history != CntHistoryHigh))
                TickSerialOutput();
            return;
        }

        if (_nativeSerialAlarm is not { } alarm || alarm > _ifr.Clock)
            return;

        if ((_sdrDelay & NativeLoadSdr) != 0)
            LoadSerialShifter();
        TickSerialOutput();
        history = _sdrDelay & CntHistoryHigh;
        _nativeSerialAlarm = (_sdrDelay & NativeSerialEvents) != 0 || (history != 0 && history != CntHistoryHigh)
            ? _ifr.Clock + 1 : null;
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-01/ac-03/ac-06. Advance the serial events and publish IRQ.
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close. Retain the exact stock delay lanes in native snapshots.</summary>
    private void TickSerialOutput()
    {
        var finish = 0u;
        if ((_sdrDelay & CntNow) != 0 && AdvanceSerialOutput())
            finish = _nativeSerialTiming ? NativeFinishInTwoClocks : FinishInTwoClocks;

        if ((_sdrDelay & (_nativeSerialTiming ? NativeFinishNow : FinishNow)) != 0)
            LatchInterrupt(0x08);
        AdvanceInterrupts();

        uint retained = _nativeSerialTiming ? ~NativeSerialClear : SerialRetainedEvents;
        _sdrDelay = (((_sdrDelay | finish) << 1) & retained) |
            (_cntOutput ? CntHistoryNow : 0);
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-01/ac-03/ac-06. Emit one scheduled CNT half-cycle.</summary>
    private bool AdvanceSerialOutput()
    {
        if (_srBits != 0 && (--_srBits & 1) != 0)
        {
            SerialPortPin = ((_sdrShifter >> 8) & 1) != 0;
            _cntOutput = false;
            SerialClockPin = false;
            _sdrShiftRegister = (byte)(_sdrShifter & 0xFF);
            if (_srBits != 1)
                return false;

            if (_sdrValid)
            {
                _sdrShifter |= _sdr;
                _sdrValid = false;
                _srBits = 17;
            }
            return true;
        }

        _sdrShifter = (_sdrShifter << 1) & 0xFFFF;
        _cntOutput = true;
        SerialClockPin = true;
        _sdrShiftRegister = (byte)(_sdrShifter & 0xFF);
        if (_srBits == 0)
            _sdrTransmitting = false;
        return false;
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-02/ac-03. Preserve VICE's partial-byte completion on CRA changes.</summary>
    private void ChangeSerialDirection(bool output)
    {
        if (_srBits is > 1 and < 15 || (_srBits == 15 && (_sdrDelay & CntHistoryTwoClocksAgo) == 0))
            QueueSerialEvent(FinishInTwoClocks, NativeFinishInTwoClocks);

        if (output)
        {
            if (_sdrForceFinish)
                QueueSerialEvent(FinishInTwoClocks, NativeFinishInTwoClocks);
            _sdrForceFinish = false;
            SerialClockPin = true;
        }
        else
        {
            _sdrForceFinish = (_sdrDelay & CntHistoryPreviousTwo) != CntHistoryPreviousTwo ||
                (_srBits != 2 && (_sdrDelay & (CntInTwoClocks | CntNextClock | CntNow)) == CntNow);
        }

        _srBits = 0;
        _sdrValid = false;
        _sdrTransmitting = false;
        _cntOutput = true;
        _sdrDelay &= ~(_nativeSerialTiming ? 0xffu : SerialCntEvents);
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-cnt-input.
    /// Drive the CNT input level. An unchanged level has no side effects.
    /// </summary>
    public void SetSerialClockInput(bool high)
    {
        if (high == _cntInput)
            return;
        _cntInput = high;
        if (high)
            TriggerCntEdge();
    }

    /// <summary>
    /// FR-CIA-005. One external CNT edge. In input mode (CRA bit 6 clear)
    /// eight edges latch ICR bit 3. Output mode clocks from Timer A, so an
    /// external edge does not shift.
    /// 2026-11-24, FR-CIA-005 ac-05 and ac-03. The SDR flag latches on the
    /// eighth rising edge. VICE runs the asynchronous IRQ on a later gate.
    /// </summary>
    public void TriggerCntEdge()
    {
        if ((_timerA.Control & 0x40) != 0)
            return;

        // VICE ciacore_set_cnt samples SP on the rising edge and shifts it in.
        _sdrInputShifter = (byte)((_sdrInputShifter << 1) | (SerialDataIn ? 1 : 0));
        _sdrInputEdges++;
        if (_sdrInputEdges < 8)
            return;

        _sdr = _sdrInputShifter;
        _sdrInputEdges = 0;
        _sdrInputShifter = 0;
        LatchPinInterrupt(0x08);
    }

    /// <summary>
    /// FR/TR: FR-CIA (BACKFILL-CIA FLAG pin).
    /// Models a high-to-low transition on the CIA FLAG pin (FLG, pin 24).
    /// 2026-11-24, FR-CIA-007 ac-02/ac-06. The edge sets ICR bit 4 before
    /// the asynchronous alarm advances the shared interrupt stages.
    /// </summary>
    public void TriggerFlagPin() => LatchPinInterrupt(0x10);

    // Timer B input-source select (CRB bits 5-6, INMODE):
    //   00 -> phi2 cycles (default; counts every Tick).
    //   01 -> CNT pin transitions (NOT IMPLEMENTED; CNT not yet plumbed).
    //   10 -> Timer A underflow events (chained mode for 32-bit timers).
    //   11 -> shares the underflow STEP path with mode 10 in pinned VICE.
    private bool TimerBCountsPhi2() => (_timerB.Control & 0x60) == 0x00;

    private bool TimerBCountsTimerAUnderflow() => (_timerB.Control & 0x40) != 0;

    /// <summary>
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. A queued STEP
    /// primes COUNT3 on the next gate. With a zero counter, VICE schedules
    /// that gate as Timer B's own alarm (ciatimer.h:155-223,382-389).
    /// </summary>
    private bool TimerBStepWillUnderflow()
        => _timerB.Running && _timerB.Counter == 0 && (_timerB.Pipeline & TimerPipeline.Step) != TimerPipeline.None;

    /// <summary>
    /// 2026-11-26, FR-CIA-002 ac-03/ac-tod-pinned-hours-and-digit-carry/ac-tod-alarm-on-changed-value.
    /// Mask time or alarm writes, handle the live divider, and test actual changes for an alarm match.
    /// </summary>
    private void WriteTodOrAlarm(int register, ref byte clockRegister, ref byte alarmRegister, byte value)
    {
        bool alarm = (_timerB.Control & 0x80) != 0;
        value &= register switch
        {
            0x08 => (byte)0x0F,
            0x0B => (byte)0x9F,
            _ => (byte)0x7F
        };

        if (!alarm)
        {
            if (register == 0x0B)
            {
                _todStopped = true;
                if ((value & 0x1F) == 0x12)
                    value ^= 0x80;
            }
            else if (register == 0x08 && _todStopped)
            {
                _todStopped = false;
                _todDivider = 0;
            }
        }

        ref byte target = ref (alarm ? ref alarmRegister : ref clockRegister);
        if (target == value)
            return;

        target = value;
        CheckTodAlarm();
        AdvanceInterrupts();
    }

    /// <summary>2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry. Carry only at the pinned equality values.</summary>
    private static bool AdvanceTodPair(ref byte value)
    {
        int low = (value + 1) & 0x0F;
        int high = value & 0x70;
        if (low == 10)
        {
            low = 0;
            high = (high + 0x10) & 0x70;
            if (high == 0x60)
            {
                value = 0;
                return true;
            }
        }

        value = (byte)(high | low);
        return false;
    }

    /// <summary>2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry. Flip AM/PM when the clock enters twelve.</summary>
    private static byte AdvanceTodHour(byte hour)
    {
        int next = (hour & 0x1F) switch
        {
            0x09 => 0x10,
            0x12 => 0x01,
            _ => (hour & 0x10) | ((hour + 1) & 0x0F)
        };
        int amPm = hour & 0x80;
        return (byte)(next | (next == 0x12 ? amPm ^ 0x80 : amPm));
    }

}
