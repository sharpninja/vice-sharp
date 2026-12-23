namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    // The operand latch already travels with the shared countdown in execution
    // images. Values 0 and 1 retain the mapped/packed operand-fetch distinction.
    private const byte BranchFallThroughRead = 2;
    private const byte BranchProvisionalRead = 3;

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-shared-fetch-path and
    /// ac-branch-closing-clocks. Read the signed offset and issue the ordered
    /// fall-through and provisional dummy callbacks without publishing JUMP early.
    /// </summary>
    private void AdvanceSharedInstructionBranch()
    {
        switch (_fetched)
        {
            case BranchFallThroughRead:
                _bus.ReadDummy(_pc);
                break;
            case BranchProvisionalRead:
                _bus.ReadDummy((ushort)((_pc & 0xFF00) | (_effectiveAddress & 0xFF)));
                break;
            default:
                var displacement = (sbyte)ReadInstructionCoreOperand();
                _effectiveAddress = (ushort)(_pc + displacement);
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-BVC-REL-001 ac-1541-overflow-input and
    /// FR-MOS6502-OP-BNE-REL-001 ac-irq-delay-boundary. Evaluate the predicate
    /// after FETCH, then publish the delay and JUMP after the final dummy clock.
    /// </summary>
    /// <returns>Whether more branch clocks are required.</returns>
    private bool CompleteSharedInstructionBranch()
    {
        switch (_fetched)
        {
            case BranchFallThroughRead:
                if (((_pc ^ _effectiveAddress) & 0xFF00) != 0)
                {
                    _fetched = BranchProvisionalRead;
                    _cycle = InstructionCoreReadPhase + 1;
                    return true;
                }
                _lastOpcodeDelaysInterrupt = true;
                break;
            case BranchProvisionalRead:
                break;
            default:
                if (_useDriveInstructionCoreTiming && _opcode is 0x50 or 0x70)
                    SampleDriveOverflowInput?.Invoke();
                if (!IsBranchTaken(_opcode))
                    return false;

                _visiblePC = _pc;
                _fetched = BranchFallThroughRead;
                _cycle = InstructionCoreReadPhase + 1;
                return true;
        }

        _fetched = 0;
        _pc = _effectiveAddress;
        NotifySharedInstructionJump(_pc);
        return false;
    }
}
