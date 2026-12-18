using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;

namespace ViceSharp.Core;

public sealed partial class SystemClock
{
    private const byte NativeIrqNmiMask = (1 << 1) | 1;
    private const byte NativeResetMask = 1 << 2;
    private const byte NativeDmaMask = 1 << 5;
    private Mos6502.CycleExecution? _cycleExecution;
    private StagedInterruptClocks _stagedInterruptClocks;

    /// <summary>2026-11-26, TEST-VICE-001 ac-04. Read the live combined IRQ line for exact cycle comparison.</summary>
    internal bool LiveIrqAsserted => _irqLine?.IsAsserted == true;

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// Read the real staged hardware and restored host requests using the pinned interrupt.h flags.
    /// 2026-11-28, ac-c64-native-saved-jam. Include IRQ and NMI loaded during the first jammed instruction.
    /// </summary>
    internal byte CaptureStagedInterruptMask()
    {
        var state = _stagedInterruptClocks;
        return (byte)((state.PendingNmiClock.HasValue ? 1 : 0) | (LiveIrqAsserted ? 2 : 0)
            | (state.NativeResetPending ? NativeResetMask : 0) | (state.NativeDmaPending ? NativeDmaMask : 0)
            | (state.IrqPending ? 64 : 0) | state.NativeJamInterruptMask);
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// Restore the CPU host requests that survive VICE's snapshot load trap on a C64 without monitor checkpoints.
    /// The current callback consumes IK_TRAP, and VICE recomputes IK_MONITOR from the live monitor configuration.
    /// Generic IK_DMA has no REU bus ownership and is admitted at the second opcode boundary after autostart.
    /// 2026-11-28, ac-c64-native-saved-jam. Autostart installs pending IRQ/NMI inside DO_INTERRUPT,
    /// after VICE's jammed interrupt guard has already run for the first resumed instruction.
    /// </summary>
    internal void AdoptNativeC64HostInterrupts(NativeCpuPipelineState native)
    {
        if (_cycleExecution is not { } execution)
            return;

        bool dmaPending = (native.GlobalPendingInt & NativeDmaMask) != 0;
        byte jamInterruptMask = execution.IsJammed ? (byte)(native.GlobalPendingInt & NativeIrqNmiMask) : (byte)0;
        _stagedInterruptClocks = _stagedInterruptClocks with
        {
            NativeResetPending = (native.GlobalPendingInt & NativeResetMask) != 0,
            NativeDmaPending = dmaPending,
            DeferNativeDma = dmaPending,
            NativeJamInterruptMask = jamInterruptMask,
            DeferNativeJamInterrupts = jamInterruptMask != 0
        };
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply.
    /// Adopt the combined IRQ timing from VICE after installing the paused IRQ sources.
    /// </summary>
    internal void AdoptNativeIrqTiming(NativeCpuPipelineState native)
    {
        const uint irqPending = 1u << 6; // VICE IK_IRQPEND in interrupt.h.
        long? sourceClock = native.IrqClk <= long.MaxValue ? (long)native.IrqClk : null;
        uint delay = (uint)native.IrqDelayCycles;
        _irqAssertCycle = sourceClock ?? long.MaxValue;
        _irqDelayCycles = (int)Math.Min(delay, int.MaxValue);
        _stagedInterruptClocks = _stagedInterruptClocks with
        {
            IrqAssertClock = sourceClock,
            IrqReleaseClock = null,
            IrqDelay = delay,
            IrqPending = (native.GlobalPendingInt & irqPending) != 0
        };
        if (_irqLine is InterruptLine irq)
        {
            irq.AcknowledgeRisingEdge();
            irq.ConsumeFallingEdge(out _);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership.
    /// Restore the CPU's NMI admission separately from the restored device line.
    /// </summary>
    internal void AdoptNativeNmiTiming(NativeCpuPipelineState native)
    {
        const uint nmiPending = 1u; // VICE IK_NMI in interrupt.h.
        long? pendingClock = (native.GlobalPendingInt & nmiPending) != 0 && native.NmiClk <= long.MaxValue
            ? (long)native.NmiClk : null;
        _nmiWasAsserted = _nmiLine?.IsAsserted == true;
        _nmiPending = pendingClock.HasValue;
        _stagedInterruptClocks = _stagedInterruptClocks with
        {
            PendingNmiClock = pendingClock,
            NmiDelay = pendingClock.HasValue ? (uint)Math.Min(native.NmiDelayCycles, uint.MaxValue) : 0
        };
        if (_nmiLine is InterruptLine nmi)
            nmi.AcknowledgeRisingEdge();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Prepare the configured machine's board and clock for a JAM reset.
    /// Receives the deferred CPU adapter and whether to power up before reset.
    /// </summary>
    internal Action<IClockedDevice, bool>? ResetBoardAfterJam { get; set; }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Apply a reset before any new device tick, then load the vector at the reset clock.
    /// </summary>
    private bool ApplyJamHostReset()
    {
        if (_cycleExecution is not { } execution)
            return false;

        var action = execution.PrepareJamHostAction();
        if (action is not (Mos6502.CycleExecution.JamHostAction.ResetCpu or Mos6502.CycleExecution.JamHostAction.PowerCycle))
            return false;

        ResetStagedBoard(execution, action == Mos6502.CycleExecution.JamHostAction.PowerCycle);
        return true;
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// Acknowledge a restored reset before the first fetch and continue at closing gate seven.
    /// </summary>
    private bool ApplyRestoredC64Reset()
    {
        if (!_stagedInterruptClocks.NativeResetPending || _cycleExecution is not { } execution)
            return false;

        ResetStagedBoard(execution, powerUp: false);
        return true;
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// The machine owns reset, then the staged CPU reads the two actual vector bytes.
    /// </summary>
    private void ResetStagedBoard(Mos6502.CycleExecution execution, bool powerUp)
    {
        var reset = ResetBoardAfterJam ?? throw new InvalidOperationException("The staged CPU requires a C64 board reset binding.");
        reset(execution, powerUp);
        execution.ReadResetVector();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-06.
    /// Clock stamps of the most recent combined IRQ assertion and release,
    /// and the first NMI edge awaiting acknowledgement.
    /// 2026-11-26, ac-01/ac-02/ac-05. Retain eligibility and any held read
    /// across a captured clock state.
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// Include restored host reset and generic DMA admission in the typed rollback state.
    /// 2026-11-28, ac-c64-native-saved-jam. Retain saved IRQ/NMI and their guard boundary during rollback.
    /// </summary>
    internal readonly record struct StagedInterruptClocks(
        long? IrqAssertClock, long? IrqReleaseClock, long? PendingNmiClock,
        uint IrqDelay = 0, uint NmiDelay = 0, bool IrqPending = false, bool HeldRead = false,
        bool NativeResetPending = false, bool NativeDmaPending = false, bool DeferNativeDma = false,
        byte NativeJamInterruptMask = 0, bool DeferNativeJamInterrupts = false);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-06.
    /// Register the staged CPU with live combined lines and boundary admission.
    /// </summary>
    internal void RegisterStagedCpu(Mos6502.CycleExecution execution)
    {
        if (_cycleExecution is not null || (_cpu is not null && _devices.Contains(_cpu)) || _devices.Contains(execution))
            throw new InvalidOperationException("Remove the current CPU before registering the staged CPU.");

        execution.AttachToCpu();
        _cycleExecution = execution;
        execution.ReadNmiTiming = ReadStagedNmiTiming;
        execution.AcknowledgeNmi = AcknowledgeStagedNmi;
        execution.SelectHardwareInterrupt = SelectStagedHardwareInterrupt;
        Register(execution);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02.
    /// Evaluate one VICE opcode boundary. Expire a released IRQ first,
    /// prefer eligible NMI and apply the last opcode's admission flags.
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
    /// Acknowledge the saved generic DMA request after the first resumed instruction or admitted interrupt sequence.
    /// 2026-11-28, ac-c64-native-saved-jam. At the first resumed boundary, suppress service while preserving
    /// requests installed by autostart. The next jammed guard acknowledges them before fetching.
    /// </summary>
    private Mos6502.CycleExecution.HardwareInterrupt SelectStagedHardwareInterrupt()
    {
        SampleStagedInterrupts();
        var execution = _cycleExecution!;
        var state = _stagedInterruptClocks;
        if (execution.IsJammed)
        {
            _stagedInterruptClocks = state with
            {
                IrqPending = state.DeferNativeJamInterrupts && state.IrqPending,
                PendingNmiClock = state.DeferNativeJamInterrupts ? state.PendingNmiClock : null,
                NativeJamInterruptMask = state.DeferNativeJamInterrupts ? state.NativeJamInterruptMask : (byte)0,
                DeferNativeJamInterrupts = false,
                NativeDmaPending = state.DeferNativeDma,
                DeferNativeDma = false
            };
            return Mos6502.CycleExecution.HardwareInterrupt.None;
        }

        var irqAsserted = _irqLine?.IsAsserted == true;
        var irqRetained = state.IrqPending &&
            (irqAsserted || state.IrqReleaseClock is long release && _cycle - 1 - release < 3);
        var (masked, enables, delays) = execution.IrqBoundaryFlags;
        var needed = delays ? 3u : 2u;
        var selected = Mos6502.CycleExecution.HardwareInterrupt.None;
        if (execution.LastOpcode != 0 && state.PendingNmiClock.HasValue && state.NmiDelay >= needed)
        {
            selected = Mos6502.CycleExecution.HardwareInterrupt.Nmi;
            state = state with { PendingNmiClock = null };
        }
        else if ((irqAsserted || irqRetained) && state.IrqDelay >= needed &&
                 (!masked || execution.LastOpcodeDisablesIrq))
        {
            if (enables)
                irqRetained = true;
            else
            {
                selected = Mos6502.CycleExecution.HardwareInterrupt.Irq;
                irqRetained = false;
            }
        }
        _stagedInterruptClocks = state with
        {
            IrqPending = irqAsserted && irqRetained,
            NativeDmaPending = state.NativeDmaPending && (state.DeferNativeDma || selected != Mos6502.CycleExecution.HardwareInterrupt.None),
            DeferNativeDma = false
        };
        return selected;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02 and FR-MOS6510-OP-SEI-IMP-001 ac-hold.
    /// VICE credits a stopped read once before it resumes. SEI suppresses
    /// IRQ correction during its hold and leaves NMI correction eligible.
    /// 2026-11-28, FR-MOS6510-INTERRUPT-001 ac-r9-masked-wait-clock.
    /// Use the reset IRQ clock of zero before any source asserts.
    /// </summary>
    private void ResumeStagedRead()
    {
        if (!_stagedInterruptClocks.HeldRead)
            return;

        SampleStagedInterrupts();
        var sourceClock = _cycle - 1;
        var state = _stagedInterruptClocks;
        _stagedInterruptClocks = state with
        {
            HeldRead = false,
            IrqDelay = state.IrqDelay == 0 && state.IrqAssertClock.GetValueOrDefault() < sourceClock &&
                !_cycleExecution!.SuppressHeldIrqCredit ? 1u : state.IrqDelay,
            NmiDelay = state.NmiDelay == 0 && state.PendingNmiClock < sourceClock ? 1u : state.NmiDelay
        };
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02 and TR-CYCLE-001 ac-02.
    /// Apply the end-of-access count to actual CPU clocks. During a hold,
    /// retain the pending access and continue collecting the line changes.
    /// 2026-11-28, FR-MOS6510-INTERRUPT-001 ac-r9-masked-wait-clock.
    /// Count before the first IRQ assertion using the reset clock of zero.
    /// </summary>
    private void CloseStagedInterruptClock(bool held)
    {
        SampleStagedInterrupts();
        var state = _stagedInterruptClocks;
        if (held)
        {
            _stagedInterruptClocks = state with { HeldRead = true };
            return;
        }
        var sourceClock = _cycle - 1;
        _stagedInterruptClocks = state with
        {
            IrqDelay = state.IrqAssertClock.GetValueOrDefault() <= sourceClock ? unchecked(state.IrqDelay + 1) : state.IrqDelay,
            NmiDelay = state.PendingNmiClock <= sourceClock ? unchecked(state.NmiDelay + 1) : state.NmiDelay
        };
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06.
    /// Read the clocked line state at the end of the most recent gate.
    /// </summary>
    internal StagedInterruptClocks CaptureStagedInterruptClocks() => _stagedInterruptClocks;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-04.
    /// Drain source changes before BRK chooses a vector and before the bus may hold it.
    /// </summary>
    private (long Clock, long? PendingNmiClock) ReadStagedNmiTiming()
    {
        SampleStagedInterrupts();
        return (_cycle - 1, _stagedInterruptClocks.PendingNmiClock);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-02/ac-04.
    /// Clear the admitted NMI request without changing its physical line.
    /// </summary>
    private void AcknowledgeStagedNmi() =>
        _stagedInterruptClocks = _stagedInterruptClocks with { PendingNmiClock = null };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06. Accept
    /// stamped transitions from the line. An unstamped source falls back
    /// to the current source clock. Keep pulses and preserve the first
    /// pending NMI across additional edges or a release.
    /// </summary>
    private void SampleStagedInterrupts()
    {
        var sourceClock = _cycle - 1;
        var state = _stagedInterruptClocks;
        if (_irqLine is InterruptLine irq)
        {
            if (irq.ConsumeRisingEdge(out var assertClock))
                state = state with { IrqAssertClock = assertClock ?? sourceClock, IrqReleaseClock = null, IrqDelay = 0, IrqPending = true };
            if (irq.ConsumeFallingEdge(out var releaseClock))
                state = state with { IrqReleaseClock = releaseClock ?? sourceClock };
        }
        else if (_irqLine is not null)
        {
            var wasAsserted = state.IrqAssertClock.HasValue && !state.IrqReleaseClock.HasValue;
            if (_irqLine.IsAsserted && !wasAsserted)
                state = state with { IrqAssertClock = sourceClock, IrqReleaseClock = null, IrqDelay = 0, IrqPending = true };
            else if (!_irqLine.IsAsserted && wasAsserted)
                state = state with { IrqReleaseClock = sourceClock };
        }

        if (_nmiLine is InterruptLine nmi)
        {
            if (nmi.ConsumeRisingEdge(out var nmiClock) && !state.PendingNmiClock.HasValue)
                state = state with { PendingNmiClock = nmiClock ?? sourceClock, NmiDelay = 0 };
        }
        else if (_nmiLine is not null)
        {
            var asserted = _nmiLine.IsAsserted;
            if (asserted && !_nmiWasAsserted && !state.PendingNmiClock.HasValue)
                state = state with { PendingNmiClock = sourceClock, NmiDelay = 0 };
            _nmiWasAsserted = asserted;
        }
        _stagedInterruptClocks = state;
    }
}
