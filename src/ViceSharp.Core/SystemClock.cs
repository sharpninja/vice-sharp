using System.Runtime.CompilerServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core;

/// <remarks>Analyzer repair context (2026-12-12): TR-CYCLE-001 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class SystemClock : IClock
{
    // PERF-CLOCK-001: pre-sorted dispatch arrays eliminate per-cycle Phase/ClockDivisor
    // virtual property reads and long modulo from the hot TickPhase path.
    // FR-VIC-006, TR-CYCLE-001: phi1/phi2 split mirrors VICE vicii-cycle.c dispatch order.
    private struct SlowDeviceEntry
    {
        public IClockedDevice Device;
        public uint Divisor;
        public uint Counter;
    }

    private readonly List<IClockedDevice> _devices = new();
    private readonly List<ICpuCycleStealer> _cycleStealers = new();
    private IClockedDevice[] _phi1FastDevices = [];
    private IClockedDevice[] _phi2FastDevices = [];
    private SlowDeviceEntry[] _phi1SlowDevices = [];
    private SlowDeviceEntry[] _phi2SlowDevices = [];
    private Via6522[] _viaAfterPhi2 = [];
    private Mos6526[] _ciaTodAfterPhi2 = [];

    private readonly Mos6502? _cpu;
    private readonly IInterruptLine? _irqLine;
    private readonly IInterruptLine? _nmiLine;
    private long _cycle;
    private bool _nmiWasAsserted;
    private bool _nmiPending;
    /// <summary>
    /// VICE <c>INTERRUPT_DELAY</c> (interrupt.h): x64sc
    /// <c>interrupt_check_irq_delay</c> (mainc64cpu.c) dispatches when
    /// <c>irq_delay_cycles &gt;= INTERRUPT_DELAY</c> (+1 when last opcode
    /// DELAYS_INTERRUPT). <c>interrupt_delay</c> increments that counter on
    /// CLK_INC while <c>irq_clk &lt;= maincpu_clk</c>.
    /// </summary>
    private const int InterruptDelayCycles = 2;
    /// <summary>Cycle when IRQ line last rose; <see cref="long.MaxValue"/> when clear.</summary>
    private long _irqAssertCycle = long.MaxValue;
    /// <summary>
    /// VICE <c>irq_delay_cycles</c>: incremented on CPU <c>CLK_INC</c> while
    /// <c>irq_clk &lt;= maincpu_clk</c>. Not incremented on extra JUMP/RTS
    /// host ticks (no VICE CLK) or on the latch tick itself (Wolf64 2109675).
    /// </summary>
    private int _irqDelayCycles;
    private FetchIrqSample _debugFetchIrqSample;

    /// <summary>
    /// TR-ALLOC-001 ac-01 and D6/R18, 2026-11-23. Stores the last fetch
    /// IRQ diagnostic as values so a CPU clock does not allocate a string.
    /// </summary>
    private readonly record struct FetchIrqSample(
        string? Result, bool Boundary, int Delay, int DelayNeeded, bool? Line,
        bool DelaysInterrupt, bool EnablesInterrupt, int SequenceRemaining, bool SuppressedBoundary);

    /// <summary>
    /// Host cycle of the last nirq 0 to 1 (VICE <c>irq_clk</c>).
    /// <see cref="long.MaxValue"/> when the IRQ line is clear.
    /// </summary>
    public long DebugIrqAssertCycle => _irqAssertCycle;

    /// <summary>VICE <c>irq_delay_cycles</c> (CLK_INC count since nirq 0 to 1).</summary>
    public int DebugIrqDelayCycles => _irqDelayCycles;

    /// <summary>
    /// Last IRQ sample taken while the CPU was at cycle 0 (FETCH or last CLK).
    /// Post-tick samples after FETCH (cycle &gt; 0) do not overwrite this.
    /// 2026-11-23, TR-ALLOC-001 and D6/R18: format only when the caller reads the note.
    /// </summary>
    public string DebugFetchIrqNote
    {
        get
        {
            var sample = _debugFetchIrqSample;
            return sample.Result is null
                ? ""
                : $"{sample.Result} bound={sample.Boundary} delay={sample.Delay}/{sample.DelayNeeded} line={sample.Line} delays={sample.DelaysInterrupt} en={sample.EnablesInterrupt} seq={sample.SequenceRemaining} supp={sample.SuppressedBoundary}";
        }
    }

    public long TotalCycles => _cycle;

    /// <summary>FR-SNP-003 ac-c64-replay-reset-epoch. First usable source clock after board reset.</summary>
    internal int BoardResetCycle { get; private set; }

    private bool _executingPhi2;
    private (ICpuCycleStealer Device, Func<bool> ReadBa, Func<bool>? TryDma, Action<long>? DispatchAlarms)? _sourceOrderedBus;

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Whether PHI2 devices tick before the PHI1 video draw boundary.
    /// </summary>
    internal bool UsesSourceOrderedBus => _sourceOrderedBus is not null;

    /// <summary>
    /// Bind a board whose CPU transfer precedes the next PHI1 fetch and
    /// samples the BA published by the preceding VIC cycle.
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Other bus devices retain their own arbitration.
    /// TR-REU1764-C64-001 ac-clock-ownership. A configured DMA master can
    /// take the source clock before CPU admission and close it with the VIC fetch.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-glue-bank-alarm. Dispatch
    /// board alarms at the instruction boundary and before the next VIC cycle.
    /// </summary>
    internal void ConfigureSourceOrderedBus(ICpuCycleStealer device, Func<bool> readBa, Func<bool>? tryDma = null,
        Action<long>? dispatchAlarms = null) =>
        _sourceOrderedBus = (device, readBa, tryDma, dispatchAlarms);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06 and TR-CYCLE-001 ac-04.
    /// Guest PHI2 transfers occur at the source clock before this gate closes.
    /// Direct board accesses between ticks use the current elapsed clock.
    /// </summary>
    internal ulong CpuBusSourceClock => (ulong)(_cycle - (_executingPhi2 ? 1 : 0) + _driveFetchClockOffset);

    private int _driveFetchClockOffset;

    /// <summary>
    /// Sets the elapsed cycle counter without ticking devices.
    /// Replay uses this when the restored image already contains those cycles.
    /// </summary>
    internal void AdoptElapsedCycles(long cycle)
    {
        if (cycle < 0)
            throw new ArgumentOutOfRangeException(nameof(cycle));

        _cycle = cycle;
    }

    /// <summary>
    /// VICE interrupt snapshot: <c>irq_clk</c>, <c>irq_delay_cycles</c>, and
    /// the NMI edge latch. Not part of the serialized machine image.
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Also retain the staged source stamps.
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi. Preserve the VIC-20 edge age on rollback.
    /// </summary>
    internal readonly struct InterruptReplayState
    {
        public long IrqAssertCycle { get; init; }
        public int IrqDelayCycles { get; init; }
        public bool NmiWasAsserted { get; init; }
        public bool NmiPending { get; init; }
        public StagedInterruptClocks StagedClocks { get; init; }
        public StagedClockReplay? StagedSchedule { get; init; }
        public ReleasedVicIrq? RestoredVicIrq { get; init; }
        public ulong? VicNmiAssertionClock { get; init; }
        public bool Vic20StartupResetPending { get; init; }
        public Vic20.Vic20SystemRam.PowerState? Vic20Power { get; init; }
    }

    /// <summary>Copies the interrupt timing <see cref="InjectInterruptTiming"/> writes back.</summary>
    internal InterruptReplayState CaptureInterruptTiming() => new()
    {
        IrqAssertCycle = _irqAssertCycle,
        IrqDelayCycles = _irqDelayCycles,
        NmiWasAsserted = _nmiWasAsserted,
        NmiPending = _nmiPending,
        RestoredVicIrq = _restoredVicIrq,
        VicNmiAssertionClock = _vicNmiAssertionClock,
        Vic20StartupResetPending = _vic20StartupResetPending,
        Vic20Power = Vic20PowerRam?.CapturePowerState(),
        StagedClocks = _stagedInterruptClocks,
        StagedSchedule = _cycleExecution is not null ? CaptureStagedSchedule() : null
    };

    /// <summary>
    /// Puts a captured IRQ latch back. Restoring a CIA that is already
    /// asserting IRQ raises a new 0-to-1 edge. That edge is the old one,
    /// so it must not replace <c>irq_clk</c>.
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Restore the staged stamps alongside it.
    /// </summary>
    internal void InjectInterruptTiming(InterruptReplayState state)
    {
        _irqAssertCycle = state.IrqAssertCycle;
        _irqDelayCycles = state.IrqDelayCycles;
        _nmiWasAsserted = state.NmiWasAsserted;
        _nmiPending = state.NmiPending;
        _restoredVicIrq = state.RestoredVicIrq;
        _vicNmiAssertionClock = state.VicNmiAssertionClock;
        _vic20StartupResetPending = state.Vic20StartupResetPending;
        if (state.Vic20Power is { } power)
            Vic20PowerRam!.RestorePowerState(power);
        _stagedInterruptClocks = state.StagedClocks;
        if (state.StagedSchedule is { } schedule)
        {
            RestoreStagedSchedule(schedule);
            return;
        }
        if (_irqLine is InterruptLine irq)
        {
            irq.AcknowledgeRisingEdge();
            irq.ConsumeFallingEdge(out _);
        }
        if (_nmiLine is InterruptLine nmi)
            nmi.AcknowledgeRisingEdge();
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-pending-irq.
    /// Resume an active instruction-core IRQ at its saved assertion clock.
    /// </summary>
    /// <param name="assertionClock">The previously validated source timestamp.</param>
    internal void AdoptInstructionCoreIrqClock(long assertionClock)
    {
        // The instruction core needs at most one extra clock for a taken branch.
        int age = (int)Math.Min(_cycle - assertionClock, InterruptDelayCycles + 1);
        InjectInterruptTiming(CaptureInterruptTiming() with
        {
            IrqAssertCycle = assertionClock,
            IrqDelayCycles = age
        });
    }

    public long FrequencyHz { get; }

    /// <summary>
    /// Creates a new SystemClock with default C64 PAL frequency (985248 Hz).
    /// </summary>
    public SystemClock() : this(985248)
    {
    }

    /// <summary>
    /// Creates a new SystemClock with the specified frequency.
    /// </summary>
    public SystemClock(long frequencyHz)
    {
        FrequencyHz = frequencyHz;
    }

    /// <summary>
    /// Creates a new SystemClock with CPU and IRQ line for interrupt handling.
    /// </summary>
    public SystemClock(long frequencyHz, Mos6502 cpu, IInterruptLine irqLine)
        : this(frequencyHz, cpu, irqLine, null)
    {
    }

    /// <summary>
    /// Creates a new SystemClock with CPU, IRQ line, and NMI line for interrupt handling.
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-vector-arbitration.
    /// Wire the live VIC-20 NMI arbitration separately from opcode-boundary sampling.
    /// </summary>
    public SystemClock(long frequencyHz, Mos6502 cpu, IInterruptLine irqLine, IInterruptLine? nmiLine)
    {
        FrequencyHz = frequencyHz;
        _cpu = cpu;
        _irqLine = irqLine;
        _nmiLine = nmiLine;
        // Soft-deferred imm commits on the same host tick as the next FETCH;
        // VICE DO_INTERRUPT runs before that FETCH. CPU invokes this after the
        // soft commit and before reading the next opcode (NTSC c=520829).
        // Phi2 order is VIA then CPU (IRQ line updated); timer CPU reads use
        // Via6522 pre-Tick bus-visible counters (VICE LOAD before CLK_INC).
        cpu.TrySampleInterruptBeforeFetch = TryDispatchInterrupts;
        cpu.ReadRewoundDriveFetch = ReadRewoundDriveFetch;
        if (cpu.UsesVic20InstructionCore)
        {
            cpu.TryAcknowledgeVectorNmi = TryAcknowledgeVic20VectorNmi;
            cpu.RequestVic20JamReset = powerUp => _vic20JamReset = powerUp;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Sample live source clocks for the staged CPU after the device phases.
    /// </summary>
    /// <summary>
    /// Advance one device cycle, or resolve a zero-clock JAM host action.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Resolve that host action before ticking the next C64 clock.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read.
    /// Finish the drive's trailing-edge action before sampling the instruction boundary.
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// A saved C64 reset rebases the clock before the first opcode transfer.
    /// </summary>
    public void Step()
    {
        if (!ApplyRestoredC64Reset() && ApplyJamHostReset())
            return;

        ApplyVic20StartupReset();
        _cycle++;

        bool driveCpuRan = _cpu?.NeedsEarlyDriveFetch == true;
        if (driveCpuRan)
        {
            bool noClock = RunSelectableDriveFetch();
            if (CompleteDriveIdleAdvance())
                return;
            if (noClock)
            {
                _cycle--;
                return;
            }
        }

        if (_sourceOrderedBus is null)
            TickPhase(ClockPhase.Phi1, skipCpu: false);
        // 2026-11-27, ac-c64-native-glue-bank-alarm. The stock main loop
        // dispatches due alarms at the source clock before a new opcode.
        var dispatchAlarms = _sourceOrderedBus?.DispatchAlarms;
        if (dispatchAlarms is not null && _cycleExecution?.IsInstructionBoundary == true)
            dispatchAlarms(_cycle - 1);
        var (cpuSkipped, sourceOrderedVideoHold) = TickExecutingPhi2(driveCpuRan);

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so.
        // VICE drive stores run after incrementing the clock used by the addressed device.
        _cpu?.CompleteDriveBusAccess();
        if (ApplyVic20JamReset())
            return;

        // 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Dispatch
        // the native Timer 2 and shift alarms after the source-clock bus access.
        foreach (var via in _viaAfterPhi2)
            via.CompleteRestoredBusCycle();

        if (_sourceOrderedBus is not null)
        {
            // c64cpusc.c CLK_INC dispatches at the old clock before advancing VIC-II.
            if (!(sourceOrderedVideoHold && cpuSkipped))
                CompleteSourceOrderedTodAlarms();
            dispatchAlarms?.Invoke(_cycle - 1);
            TickPhase(ClockPhase.Phi1, skipCpu: false);
        }

        if (_cycleExecution is not null)
        {
            CloseStagedInterruptClock(cpuSkipped);
            return;
        }

        CompleteInstructionInterruptClock(cpuSkipped);
    }

    /// <summary>
    /// 2026-12-19, ac-jam-host-action. A selectable drive fetch uses the
    /// opening source clock. Defer periodic VIA and mechanism advances until
    /// the CPU's host action confirms that this clock closes.
    /// </summary>
    private bool RunSelectableDriveFetch()
    {
        _executingPhi2 = true;
        try
        {
            foreach (var via in _viaAfterPhi2)
            {
                via.DispatchDriveIdleOpeningAlarms();
                via.CaptureBusVisibleCounters();
            }
            _cpu!.Tick();
            return _cpu.SharedJammedOpcode.HasValue && !_cpu.ConsumedViceClockThisTick;
        }
        finally
        {
            _executingPhi2 = false;
        }
    }

    /// <summary>
    /// 2026-12-12, TR-REU1764-C64-001: factor PHI2 without resampling stealers or changing bus ownership order.
    /// 2026-12-19, ac-jam-host-action. Do not tick a drive CPU a second time after its selectable fetch.
    /// </summary>
    private (bool CpuSkipped, bool SourceOrderedVideoHold) TickExecutingPhi2(bool driveCpuRan)
    {
        _executingPhi2 = true;
        try
        {
            // 2026-11-26, TR-REU1764-C64-001 ac-clock-ownership. DMA
            // can occupy the same source clock the CPU was about to use.
            var dmaOwnsBus = _sourceOrderedBus?.TryDma?.Invoke() == true;
            // PERF-CLOCK-002: sample each stealer property once per clock.
            var cpuCycleStolen = IsCpuCycleStolen(out var cpuCycleStealConditional, out var cpuCycleStealMandatory,
                out var sourceOrderedVideoHold);
            var cpuSkipped = TickPhase(
                ClockPhase.Phi2,
                skipCpu: cpuCycleStolen || dmaOwnsBus,
                conditionalCpuSkip: cpuCycleStealConditional,
                mandatoryCpuSkip: cpuCycleStealMandatory || dmaOwnsBus,
                deferCiaIdleAlarm: sourceOrderedVideoHold && _cycleExecution?.CanStealCurrentCycle == true,
                omitDriveCpu: driveCpuRan);
            return (cpuSkipped, sourceOrderedVideoHold);
        }
        finally
        {
            _executingPhi2 = false;
        }
    }

    /// <summary>2026-12-12, FR-MOS6510-INTERRUPT-001: retain instruction-engine interrupt sampling after device completion.</summary>
    private void CompleteInstructionInterruptClock(bool cpuSkipped)
    {
        UpdateNmiEdgeLatch();
        UpdateIrqAssertClock();

        // VICE interrupt_delay increments on CLK_INC, including stolen
        // clocks (mainc64cpu.c steal_cycles / CLK still advances). Extra
        // JUMP/RTS host ticks are not CLK_INC (ConsumedViceClockThisTick).
        var viceClock = cpuSkipped
            || (_cpu is not null && _cpu.ConsumedViceClockThisTick);
        if (_irqLine is not null
            && _irqLine.IsAsserted
            && _irqAssertCycle != long.MaxValue)
        {
            if (viceClock && _irqAssertCycle < _cycle)
            {
                var clocks = 1;
                if (!cpuSkipped && _cpu is not null && _cpu.ViceClocksThisTick > 1)
                    clocks = _cpu.ViceClocksThisTick;
                _irqDelayCycles += clocks;
            }
            else if (!cpuSkipped
                && _cpu is not null
                && !_cpu.ConsumedViceClockThisTick
                && _irqAssertCycle == _cycle - 1)
            {
                // Previous tick was the IRQ latch on a real STORE CLK
                // (VICE irq_clk <= clk increments on that CLK). Managed
                // skipped the latch tick (assert == cycle). Count it on
                // the following apply host tick, which is not a CLK_INC
                // of its own (Wolf64 2865090 STA abs write at 2865084).
                // Latch on the apply tick itself (2175366) has
                // assert == cycle, so this does not fire.
                _irqDelayCycles++;
            }
        }

        if (cpuSkipped)
            return;

        // Check for pending interrupts after all devices have ticked.
        // Soft-deferred imm may also sample mid-CPU-tick via TrySampleInterruptBeforeFetch.
        TryDispatchInterrupts();
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Sample the VIC-20 source edge before fetch and admit it through the aged boundary path.
    /// 2026-12-19, ac-vic20-live-via-timer1-interrupt. Use the VIC-20 sequencer at
    /// an eligible fetch for both live and restored board interrupts.</summary>
    private void TryDispatchInterrupts()
    {
        if (_cpu is null)
            return;
        if (_cpu.SharedJammedOpcode.HasValue)
        {
            DiscardSharedJamInterrupts();
            return;
        }

        // Pre-FETCH samples run inside the CPU tick, after CIA Phi2 but before
        // the post-Phi2 UpdateIrqAssertClock. Latch the rising edge here so a
        // fresh irq_clk is not treated as already elapsed (Wolf64 2191785:
        // native STA zp nPC=$E5D1 nIrqClk=2191788 vs managed IRQ push).
        UpdateIrqAssertClock();

        // VICE interrupt_check_irq_delay: fire when cpu_clk >= irq_clk +
        // INTERRUPT_DELAY (2), plus one when last opcode DELAYS_INTERRUPT.
        if (_cpu.UsesVic20InstructionCore)
        {
            if (_executingPhi2 && _nmiLine is { } line)
                LatchLiveVic20Nmi(line);
            AdmitVic20InterruptAtFetch(_cpu);
            return;
        }
        else if (_nmiPending && _cpu.IsInstructionBoundary)
        {
            _nmiPending = false;
            _cpu.Nmi();
            return;
        }

        if (_irqLine != null
            && _irqLine.IsAsserted
            && _cpu.IsInstructionBoundary
            && IsIrqDelayElapsed())
        {
            // VICE interrupt_check_irq_delay: OPINFO_ENABLES_IRQ (CLI) must
            // not dispatch; it sets IK_IRQPEND so the next instruction runs.
            // OPCODE_DELAYS_INTERRUPT is not skip-all: IsIrqDelayElapsed already
            // adds +1 to the threshold (need 3 instead of 2). Skipping here
            // blocked the KERNAL CIA IRQ after taken BEQ (Wolf64 2208208).
            if (_cpu.LastOpcodeEnablesIrq)
            {
                NoteFetchIrqSample("enables");
                return;
            }
            _cpu.Irq();
            NoteFetchIrqSample("irq");
            return;
        }

        NoteFetchIrqSample("skip");
    }

    /// <summary>
    /// TR-ALLOC-001 ac-01, 2026-11-23. Capture the diagnostic without formatting on the clock path.
    /// </summary>
    private void NoteFetchIrqSample(string result)
    {
        if (_cpu is null || _cpu.DebugCycle != 0)
            return;
        var delaysInterrupt = _cpu.LastOpcodeDelaysInterrupt;
        _debugFetchIrqSample = new FetchIrqSample(
            result, _cpu.IsInstructionBoundary, _irqDelayCycles, InterruptDelayCycles + (delaysInterrupt ? 1 : 0),
            _irqLine?.IsAsserted, delaysInterrupt, _cpu.LastOpcodeEnablesIrq,
            _cpu.DebugInterruptSequenceRemaining, _cpu.DebugSuppressBootstrapBoundary);
    }

    private bool UpdateIrqAssertClock()
    {
        if (_irqLine is null)
            return false;

        // VICE interrupt_set_irq: irq_clk latches only on nirq 0 to 1.
        // Polling IsAsserted misses a same-cycle Release then Assert
        // (Wolf64 2208208 nIrqClk=2208210 vs stale elapsed pre-FETCH IRQ).
        if (_irqLine is InterruptLine line && line.ConsumeRisingEdge(out long? sourceClock))
        {
            // 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. An
            // alarm may publish at the bus clock before this closing sample.
            _irqAssertCycle = sourceClock ?? _cycle;
            _irqDelayCycles = 0;
            return true;
        }

        if (_irqLine.IsAsserted)
        {
            if (_irqAssertCycle == long.MaxValue)
            {
                _irqAssertCycle = _cycle;
                return true;
            }
        }
        else
        {
            _irqAssertCycle = long.MaxValue;
        }

        return false;
    }

    private bool IsIrqDelayElapsed()
    {
        if (_irqAssertCycle == long.MaxValue || _cpu is null)
            return false;

        // VICE interrupt_check_irq_delay: irq_delay_cycles >= INTERRUPT_DELAY
        // (2), plus one when last opcode DELAYS_INTERRUPT. Do not use
        // wall-clock _cycle: extra JUMP host ticks are not CLK_INC
        // (Wolf64 2175366). Do not increment every Step (regressed 2109675).
        var need = InterruptDelayCycles;
        if (_cpu.LastOpcodeDelaysInterrupt)
            need++;
        return _irqDelayCycles >= need;
    }

    // PERF-CLOCK-001: iterate pre-sorted phase arrays directly instead of the
    // full _devices list with per-entry Phase/ClockDivisor checks.
    /// <summary>
    /// 2026-11-28, FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal.
    /// Clock the C64 CIA counters during a held read and service the idle callback on release.
    /// 2026-12-19, ac-jam-host-action. Skip the CPU slot after a selectable drive fetch has run.
    /// </summary>
    /// <remarks>2026-12-15, TR-CYCLE-001 ac-02/ac-04 and TR-AUDIO-WARP-001. Allow the JIT to specialize the existing dispatch for its constant PHI1 and PHI2 callers.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TickPhase(
        ClockPhase phase,
        bool skipCpu,
        bool conditionalCpuSkip = false,
        bool mandatoryCpuSkip = false,
        bool deferCiaIdleAlarm = false,
        bool omitDriveCpu = false)
    {
        var cpuSkipped = false;
        var fastDevices = phase == ClockPhase.Phi1 ? _phi1FastDevices : _phi2FastDevices;
        var slowDevices = phase == ClockPhase.Phi1 ? _phi1SlowDevices : _phi2SlowDevices;
        bool sourceOrderedPhi2 = phase == ClockPhase.Phi2 && _sourceOrderedBus is not null;

        foreach (var device in fastDevices)
        {
            if (omitDriveCpu && ReferenceEquals(device, _cpu))
                continue;
            if (skipCpu && CanSkipCpu(device, conditionalCpuSkip, mandatoryCpuSkip))
            {
                cpuSkipped = true;
                if (device is ICpuCycleStealTarget stealTarget
                    && (stealTarget.NotifyOnStolenCycle
                        || (mandatoryCpuSkip && stealTarget.CanForceStealCurrentCycle)))
                    stealTarget.OnStolenCycle();
                continue;
            }
            if (_cycleExecution is not null && ReferenceEquals(device, _cycleExecution))
                ResumeStagedRead();
            if (sourceOrderedPhi2 && device is Mos6526 cia)
                cia.TickOnSourceOrderedBoard(deferCiaIdleAlarm);
            else
                device.Tick();
        }

        for (int i = 0; i < slowDevices.Length; i++)
        {
            ref var entry = ref slowDevices[i];
            entry.Counter++;
            if (entry.Counter < entry.Divisor)
                continue;
            entry.Counter = 0;

            if (skipCpu && CanSkipCpu(entry.Device, conditionalCpuSkip, mandatoryCpuSkip))
            {
                cpuSkipped = true;
                if (entry.Device is ICpuCycleStealTarget stealTarget
                    && (stealTarget.NotifyOnStolenCycle
                        || (mandatoryCpuSkip && stealTarget.CanForceStealCurrentCycle)))
                    stealTarget.OnStolenCycle();
                continue;
            }
            entry.Device.Tick();
        }

        return cpuSkipped;
    }

    /// <summary>
    /// 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot.
    /// Dispatch due TOD alarms at the C64 source clock after the CPU bus.
    /// The earliest pending alarm consumes the shared PCG draw first.
    /// </summary>
    private void CompleteSourceOrderedTodAlarms()
    {
        while (true)
        {
            Mos6526? next = null;
            long deadline = long.MaxValue;
            foreach (var cia in _ciaTodAfterPhi2)
            {
                long sample = cia.PendingSourceOrderedTodClock;
                if (sample < deadline)
                {
                    deadline = sample;
                    next = cia;
                }
            }
            if (next is null)
                return;
            next.CompleteSourceOrderedTod(deadline);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Honor an explicit
    /// current-cycle hold target even when its clock adapter exposes
    /// only the clock interface. Other CPUs keep their existing default.
    /// </summary>
    private static bool CanSkipCpu(IClockedDevice device, bool conditionalCpuSkip, bool mandatoryCpuSkip)
    {
        return device is ICpuCycleStealTarget target
            ? (conditionalCpuSkip && target.CanStealCurrentCycle) ||
                (mandatoryCpuSkip && target.CanForceStealCurrentCycle)
            : device is ICpu && (conditionalCpuSkip || mandatoryCpuSkip);
    }

    /// <summary>
    /// PERF-CLOCK-002. Sample each bus master once.
    /// 2026-11-28, FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal.
    /// Preserve the VIC-II request separately from other bus masters.
    /// </summary>
    private bool IsCpuCycleStolen(out bool conditional, out bool mandatory, out bool sourceOrderedVideoHold)
    {
        conditional = false;
        mandatory = false;
        sourceOrderedVideoHold = false;
        foreach (var stealer in _cycleStealers)
        {
            if (_sourceOrderedBus is { } bus && ReferenceEquals(stealer, bus.Device))
            {
                sourceOrderedVideoHold = bus.ReadBa();
                conditional |= sourceOrderedVideoHold;
                continue;
            }

            bool stolen = stealer.IsCpuCycleStolen;
            bool mand = stealer.IsCpuCycleStealMandatory;
            if (stolen || mand)
            {
                conditional |= stolen;
                mandatory |= mand;
                return true;
            }
        }

        // 2026-11-26, TR-CYCLE-001 ac-02. The configured BA sample
        // can be the only stealer that requested this clock.
        return conditional || mandatory;
    }

    public void Step(long cycles)
    {
        for (long i = 0; i < cycles; i++)
            Step();
    }

    public void Register(IClockedDevice device)
    {
        _devices.Add(device);
        if (device is Via6522 via)
            via.CloseRestoredViaAfterBus = true;
        if (device is ICpuCycleStealer cycleStealer)
            _cycleStealers.Add(cycleStealer);
        RebuildDispatchArrays();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06.
    /// Remove the device and detach the staged CPU's live interrupt callbacks if selected.
    /// </summary>
    public void Unregister(IClockedDevice device)
    {
        if (_cycleExecution is not null && ReferenceEquals(_cycleExecution, device))
        {
            _cycleExecution.ReadNmiTiming = null;
            _cycleExecution.AcknowledgeNmi = null;
            _cycleExecution.SelectHardwareInterrupt = null;
            _cycleExecution.DetachFromCpu();
            _cycleExecution = null;
            _stagedInterruptClocks = default;
        }
        _devices.Remove(device);
        if (device is Via6522 via)
            via.CloseRestoredViaAfterBus = false;
        if (device is ICpuCycleStealer cycleStealer)
            _cycleStealers.Remove(cycleStealer);
        RebuildDispatchArrays();
    }

    /// <inheritdoc />
    public void Reset() => Reset(deferredDevice: null);

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Reset the clock and its devices, leaving the specified device for
    /// the machine to reset after memory and mapping are initialized.
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Clear the staged source latches.
    /// </summary>
    /// <param name="deferredDevice">CPU adapter whose reset is handled by the machine.</param>
    /// <param name="initialCycle">Clock at which device reset occurs, zero on ordinary managed reset.</param>
    internal void Reset(IClockedDevice? deferredDevice, long initialCycle = 0)
    {
        if (deferredDevice is not null)
            BoardResetCycle = checked((int)initialCycle);
        _vic20StartupResetPending = false;
        _cycle = initialCycle;
        foreach (var device in _devices)
        {
            if (!ReferenceEquals(device, deferredDevice))
                device.Reset();
        }

        // Reset slow-device counters so divisor counting restarts from zero,
        // matching original behavior where _cycle % divisor used _cycle=0.
        for (int i = 0; i < _phi1SlowDevices.Length; i++)
            _phi1SlowDevices[i].Counter = 0;
        for (int i = 0; i < _phi2SlowDevices.Length; i++)
            _phi2SlowDevices[i].Counter = 0;

        if (_irqLine is InterruptLine irq)
            irq.Clear();
        if (_nmiLine is InterruptLine nmi)
            nmi.Clear();
        _nmiWasAsserted = false;
        _nmiPending = false;
        _restoredVicIrq = null;
        _vicNmiAssertionClock = null;
        _irqAssertCycle = long.MaxValue;
        _irqDelayCycles = 0;
        _stagedInterruptClocks = default;
    }

    // PERF-CLOCK-001: rebuild dispatch arrays whenever the device set changes.
    // Called only on Register/Unregister (not on the hot Step() path).
    private void RebuildDispatchArrays()
    {
        var phi1Fast = new List<IClockedDevice>();
        var phi2Fast = new List<IClockedDevice>();
        var phi1Slow = new List<SlowDeviceEntry>();
        var phi2Slow = new List<SlowDeviceEntry>();

        foreach (var device in _devices)
        {
            bool isPhi1 = device.Phase == ClockPhase.Phi1;
            if (device.ClockDivisor == 1)
            {
                (isPhi1 ? phi1Fast : phi2Fast).Add(device);
            }
            else
            {
                var entry = new SlowDeviceEntry { Device = device, Divisor = device.ClockDivisor, Counter = 0 };
                (isPhi1 ? phi1Slow : phi2Slow).Add(entry);
            }
        }

        _phi1FastDevices = phi1Fast.ToArray();
        _phi2FastDevices = phi2Fast.ToArray();
        _viaAfterPhi2 = phi2Fast.OfType<Via6522>().ToArray();
        _ciaTodAfterPhi2 = phi2Fast.OfType<Mos6526>().ToArray();
        _phi1SlowDevices = phi1Slow.ToArray();
        _phi2SlowDevices = phi2Slow.ToArray();
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Capture live VIC-20 edge timestamps even on clocks that cannot admit an interrupt.</summary>
    private void UpdateNmiEdgeLatch()
    {
        if (_nmiLine is null)
            return;

        if (_cpu?.UsesVic20InstructionCore == true)
        {
            LatchLiveVic20Nmi(_nmiLine);
            return;
        }

        var isAsserted = _nmiLine.IsAsserted;
        if (isAsserted && !_nmiWasAsserted)
            _nmiPending = true;

        _nmiWasAsserted = isAsserted;
    }
}
