using ViceSharp.Chips.Cpu;

namespace ViceSharp.Core;

public sealed partial class SystemClock
{
    private ReleasedVicIrq? _restoredVicIrq;
    private ulong? _restoredVicNmiClock;

    /// <summary>2026-11-28, ac-vic20-native-maincpu-released-irq. Retain the pending latch separately from the physical line.</summary>
    internal readonly record struct ReleasedVicIrq(ulong Assertion, ulong Deadline, bool LastOpcodeDisabledIrq);

    /// <summary>2026-11-28, ac-vic20-native-maincpu-released-irq. Restore the first opcode-boundary IRQ opportunity.</summary>
    internal void AdoptReleasedVicIrq(ulong assertion, ulong deadline, uint lastOpcodeInfo) =>
        _restoredVicIrq = new(assertion, deadline, (lastOpcodeInfo & 0x200) != 0);

    /// <summary>2026-11-28, ac-vic20-native-maincpu-pending-nmi. Retain the raised edge even after VIA1 releases the pin.</summary>
    internal void AdoptPendingVicNmi(ulong assertion) => _restoredVicNmiClock = assertion;

    /// <summary>
    /// 2026-11-28, ac-vic20-native-maincpu-pending-nmi and ac-vic20-native-maincpu-released-irq.
    /// Evaluate at fetch with the saved prior opcode and the source bus clock.
    /// </summary>
    private bool TryAdmitRestoredVicInterrupt(Mos6502 cpu)
    {
        if ((_restoredVicIrq is null && _restoredVicNmiClock is null) || !_executingPhi2 || !cpu.IsInstructionBoundary)
            return false;

        ulong now = CpuBusSourceClock;
        ulong delay = cpu.LastOpcodeDelaysInterrupt ? 3UL : 2UL;
        var savedIrq = _restoredVicIrq;
        _restoredVicIrq = null; // With the physical line released, stock serves at most one boundary.
        if (_restoredVicNmiClock is { } nmi && !cpu.LastOpcodeWasBrk && now >= nmi && now - nmi >= delay)
        {
            _restoredVicNmiClock = null;
            _nmiPending = false;
            cpu.StartRestoredVicInterrupt(nmi: true);
            return true;
        }

        if (savedIrq is not { } saved)
            return false;
        if (_irqLine?.IsAsserted == true || now >= saved.Deadline || now < saved.Assertion
            || now - saved.Assertion < delay || cpu.LastOpcodeEnablesIrq
            || ((cpu.P & 4) != 0 && !saved.LastOpcodeDisabledIrq))
            return false;

        cpu.StartRestoredVicInterrupt(nmi: false);
        return true;
    }
}
