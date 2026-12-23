using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core;

public sealed partial class SystemClock
{
    private bool? _vic20JamReset;
    private bool _vic20StartupResetPending;

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Capture this board's RAM power context with its clock.</summary>
    internal Vic20SystemRam? Vic20PowerRam { get; set; }

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. VICE's VIC-20 CPU reset clock.</summary>
    internal const int Vic20ResetClock = 6;

    /// <summary>2026-12-19, ac-jam-host-action and ac-vic20-startup-reset-order. Bind VIC-20 board reset.</summary>
    internal Action<bool>? ResetVic20Board { get; set; }

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. Latch the deferred startup reset.</summary>
    internal void QueueVic20StartupReset() => _vic20StartupResetPending = true;

    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-startup-reset-order.
    /// Let the first opcode finish before servicing the power-cycle request
    /// made within the first reset. Its power-up has already run at clock six.
    /// </summary>
    private void ApplyVic20StartupReset()
    {
        if (!_vic20StartupResetPending || _cycle <= Vic20ResetClock || _cpu?.IsInstructionBoundary != true)
            return;

        _vic20StartupResetPending = false;
        var reset = ResetVic20Board ?? throw new InvalidOperationException("VIC-20 startup requires a board reset binding.");
        reset(false);
    }

    /// <summary>2026-12-19, ac-jam-host-action. Process the reset after the departing clock, before any successor fetch.</summary>
    private bool ApplyVic20JamReset()
    {
        if (_vic20JamReset is not { } powerUp)
            return false;

        _vic20JamReset = null;
        var reset = ResetVic20Board ?? throw new InvalidOperationException("The VIC-20 JAM reset requires a board binding.");
        reset(powerUp);
        return true;
    }

    private ReleasedVicIrq? _restoredVicIrq;
    /// <summary>2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi. First pending VIC-20 NMI source timestamp.</summary>
    private ulong? _vicNmiAssertionClock;

    /// <summary>2026-11-28, ac-vic20-native-maincpu-released-irq. Retain the pending latch separately from the physical line.</summary>
    internal readonly record struct ReleasedVicIrq(ulong Assertion, ulong Deadline, bool LastOpcodeDisabledIrq);

    /// <summary>2026-11-28, ac-vic20-native-maincpu-released-irq. Restore the first opcode-boundary IRQ opportunity.</summary>
    internal void AdoptReleasedVicIrq(ulong assertion, ulong deadline, uint lastOpcodeInfo) =>
        _restoredVicIrq = new(assertion, deadline, (lastOpcodeInfo & 0x200) != 0);

    /// <summary>2026-11-28, ac-vic20-native-maincpu-pending-nmi. Retain the raised edge even after VIA1 releases the pin.</summary>
    internal void AdoptPendingVicNmi(ulong assertion) => _vicNmiAssertionClock = assertion;

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-clock-order. Expose the drive fetch clock until its callback returns.</summary>
    private byte ReadRewoundDriveFetch(IBus bus, ushort instructionPc, ushort address, int offset)
    {
        var previous = _driveFetchClockOffset;
        _driveFetchClockOffset += offset;
        try
        {
            return bus.ReadInstruction(instructionPc, address);
        }
        finally
        {
            _driveFetchClockOffset = previous;
        }
    }

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts. Clear pending CPU interrupts without changing peripheral pins.</summary>
    private void DiscardSharedJamInterrupts()
    {
        _vicNmiAssertionClock = null;
        _restoredVicIrq = null;
        _nmiPending = false;
        _irqDelayCycles = 0;
        if (_nmiLine is InterruptLine line)
            line.ConsumeRisingEdge(out _);
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Consume the physical edge including a pulse already released, without
    /// replacing an earlier pending source timestamp.
    /// </summary>
    private void LatchLiveVic20Nmi(IInterruptLine line)
    {
        var asserted = line.IsAsserted;
        if (line is InterruptLine timed)
        {
            if (timed.ConsumeRisingEdge(out var assertion))
                _vicNmiAssertionClock ??= assertion is >= 0 ? (ulong)assertion.Value : CpuBusSourceClock;
        }
        else if (asserted && !_nmiWasAsserted)
        {
            _vicNmiAssertionClock ??= CpuBusSourceClock;
        }
        _nmiWasAsserted = asserted;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-vector-arbitration.
    /// 2026-12-22, TR-SYSTEM-CORE-001 ac-vic20-irq-nmi-vector-redirection.
    /// An NMI aged two source clocks can replace the IRQ or BRK vector without
    /// replacing its stack frame. A younger edge stays pending for opcode admission.
    /// </summary>
    private bool TryAcknowledgeVic20VectorNmi()
    {
        if (_nmiLine is { } line)
            LatchLiveVic20Nmi(line);

        var now = CpuBusSourceClock;
        if (_vicNmiAssertionClock is not { } assertion || now < assertion || now - assertion < InterruptDelayCycles)
            return false;

        _vicNmiAssertionClock = null;
        _nmiPending = false;
        return true;
    }

    /// <summary>
    /// 2026-11-28, ac-vic20-native-maincpu-pending-nmi and ac-vic20-native-maincpu-released-irq.
    /// Evaluate at fetch with the saved prior opcode and the source bus clock.
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi. Check live
    /// and restored NMI with the same source-age and prior-opcode rules.
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-live-via-timer1-interrupt.
    /// Admit a live VIA2 IRQ at fetch using its source timestamp, as xvic does.
    /// </summary>
    private void AdmitVic20InterruptAtFetch(Mos6502 cpu)
    {
        if (!_executingPhi2 || !cpu.IsInstructionBoundary)
            return;

        ulong now = CpuBusSourceClock;
        ulong delay = cpu.LastOpcodeDelaysInterrupt ? 3UL : 2UL;
        var savedIrq = _restoredVicIrq;
        _restoredVicIrq = null; // With the physical line released, stock serves at most one boundary.
        if (_vicNmiAssertionClock is { } nmi && !cpu.LastOpcodeWasBrk && now >= nmi && now - nmi >= delay)
        {
            _vicNmiAssertionClock = null;
            _nmiPending = false;
            cpu.StartVic20Interrupt(nmi: true);
            return;
        }

        if (_irqLine?.IsAsserted == true)
        {
            if (_irqAssertCycle == long.MaxValue || now < (ulong)_irqAssertCycle
                || now - (ulong)_irqAssertCycle < delay || cpu.LastOpcodeEnablesIrq || !cpu.CanQueueIrq)
                return;

            cpu.StartVic20Interrupt(nmi: false);
            return;
        }

        if (savedIrq is not { } saved)
            return;
        if (now >= saved.Deadline || now < saved.Assertion
            || now - saved.Assertion < delay || cpu.LastOpcodeEnablesIrq
            || ((cpu.P & 4) != 0 && !saved.LastOpcodeDisabledIrq))
            return;

        cpu.StartVic20Interrupt(nmi: false);
    }
}
