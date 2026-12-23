namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ACC-001 and FR-MOS6502-OP-INC-ABSX-001
    /// ac-shared-fetch-path. Decode the documented RMW clock budgets, including the fetch.
    /// 2026-12-19, FR-MOS6502-OP-SLO-INDX-001 ac-shared-fetch-path.
    /// Include the six compound families and their two indirect paths.
    /// </summary>
    private static int InstructionCoreModifyClocks(byte opcode)
    {
        var family = opcode & 0xE0;
        if (family is 0x80 or 0xA0)
            return 0;

        return (opcode & 0x1F) switch
        {
            0x0A when family < 0x80 => 2,
            0x06 or 0x07 => 5,
            0x0E or 0x0F or 0x16 or 0x17 => 6,
            0x1B or 0x1E or 0x1F => 7,
            0x03 or 0x13 => 8,
            _ => 0
        };
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZPX-001 and FR-MOS6502-OP-INC-ABSX-001
    /// ac-modify-clock-order. Schedule the shared mapped address, provisional
    /// and data reads. VICE writes within the clock on VIC-20 and after it on 1541.
    /// 2026-12-19, FR-MOS6502-OP-ISB-INDY-001 ac-modify-clock-order.
    /// Reuse the documented write slots after the compound address reads.
    /// </summary>
    private void AdvanceInstructionCoreModify(int remaining, int clocks)
    {
        if (clocks == 2)
        {
            FinishInstructionCoreImpliedFetch();
            return;
        }

        var mode = _opcode & 0x1F;
        var absolute = mode is 0x0E or 0x0F or 0x1B or 0x1E or 0x1F;
        if (remaining == clocks - 1)
        {
            _effectiveAddress = ReadInstructionCoreOperand(last: !absolute);
            return;
        }
        if (absolute && remaining == clocks - 2)
        {
            _effectiveAddress |= (ushort)(ReadInstructionCoreOperand(high: true) << 8);
            return;
        }

        switch (remaining)
        {
            case >= 4:
                AdvanceInstructionCoreModifyAddress(mode, remaining);
                break;
            case 3:
                _fetched = Read(_effectiveAddress);
                break;
            case 2:
                if (!_useDriveInstructionCoreTiming)
                    _bus.WriteDummy(_effectiveAddress, _fetched);
                break;
            case 1:
                if (!_useDriveInstructionCoreTiming)
                    _bus.Write(_effectiveAddress, (byte)_stagedReturnAddress);
                break;
        }
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-SLO-INDX-001 and FR-MOS6502-OP-ISB-INDY-001
    /// ac-modify-clock-order. Group the pointer callbacks on 1541 and stagger
    /// them on VIC-20, then perform the required provisional read when indexed.
    /// </summary>
    private void AdvanceInstructionCoreModifyAddress(int mode, int remaining)
    {
        switch (remaining)
        {
            case 6 when mode == 0x13:
                ReadInstructionCoreModifyPointerLow();
                return;
            case 5 when mode == 0x03:
                ReadInstructionCoreModifyPointerLow();
                return;
            case 5 when mode == 0x13:
            case 4 when mode == 0x03:
                if (!_useDriveInstructionCoreTiming)
                    ReadInstructionCoreStorePointerHigh();
                return;
            case 5:
                return;
        }

        if (remaining == 6 || mode is 0x16 or 0x17)
        {
            _bus.ReadDummy(_effectiveAddress);
            _effectiveAddress = (byte)(_effectiveAddress + X);
            return;
        }

        var index = mode is 0x13 or 0x1B ? Y : X;
        _bus.ReadDummy(InstructionCoreStoreProvisional(index));
        _effectiveAddress = (ushort)(_effectiveAddress + index);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-SLO-INDX-001 ac-modify-clock-order.
    /// Latch the pointer low byte, and read high on the same clock for the drive.
    /// </summary>
    private void ReadInstructionCoreModifyPointerLow()
    {
        _fetched = Read(_effectiveAddress);
        if (_useDriveInstructionCoreTiming)
            ReadInstructionCoreStorePointerHigh();
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZP-001 ac-modify-clock-order.
    /// Identify the closing read or dummy-write clock where the flags and result become live.
    /// </summary>
    private bool HasIntermediateSharedModifyCompletion() =>
        _cycle == InstructionCoreReadPhase + (_useDriveInstructionCoreTiming ? 1 : 2)
        && InstructionCoreModifyClocks(_opcode) > 2;

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZP-001 ac-modify-clock-order.
    /// Preserve the original byte for the dummy write and retain the computed
    /// result in the saved operand latch once the instruction fetch is over.
    /// </summary>
    private void CompleteIntermediateSharedModify()
    {
        if (_useDriveInstructionCoreTiming)
            _bus.WriteDummy(_effectiveAddress, _fetched);
        _stagedReturnAddress = ApplyInstructionCoreModify(_fetched);
        _visiblePC = _pc;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ACC-001 and FR-MOS6502-OP-INC-ABSX-001
    /// ac-modify-clock-order. Retire accumulator modifications or finish the drive's final write.
    /// </summary>
    private void CompleteInstructionCoreModify(int clocks)
    {
        if (clocks == 2)
            A = ApplyInstructionCoreModify(A);
        else if (_useDriveInstructionCoreTiming)
            _bus.Write(_effectiveAddress, (byte)_stagedReturnAddress);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ACC-001 and FR-MOS6502-OP-INC-ZP-001
    /// ac-modify-flags. Share the existing shifts and rotate primitives and set N/Z on INC and DEC.
    /// </summary>
    private byte ApplyInstructionCoreModify(byte value)
    {
        if ((_opcode & 1) != 0)
            return ApplyInstructionCoreCompoundModify(value);

        switch (_opcode & 0xE0)
        {
            case 0x00: return ApplyAsl(value);
            case 0x20: return ApplyRol(value);
            case 0x40: return ApplyLsr(value);
            case 0x60: return ApplyRor(value);
        }

        var result = (byte)(value + ((_opcode & 0x20) != 0 ? 1 : -1));
        UpdateNZ(result);
        return result;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-SLO-ZP-001, FR-MOS6502-OP-RLA-ZP-001,
    /// FR-MOS6502-OP-SRE-ZP-001, FR-MOS6502-OP-RRA-ZP-001,
    /// FR-MOS6502-OP-DCP-ZP-001 and FR-MOS6502-OP-ISB-ZP-001 ac-modify-flags.
    /// Apply the memory operation followed by the existing logic, compare
    /// or arithmetic operation. RRA's outgoing rotate carry feeds ADC.
    /// </summary>
    private byte ApplyInstructionCoreCompoundModify(byte value)
    {
        var family = _opcode & 0xE0;
        var result = family switch
        {
            0x00 => ApplyAsl(value),
            0x20 => ApplyRol(value),
            0x40 => ApplyLsr(value),
            0x60 => ApplyRor(value),
            0xC0 => (byte)(value - 1),
            _ => (byte)(value + 1)
        };

        switch (family)
        {
            case 0x60 or 0xE0:
                if (_useDriveInstructionCoreTiming)
                    ApplyDriveArithmetic(result);
                else
                    ApplyInstructionCoreArithmetic(result);
                break;
            case 0xC0:
                CompareValue(A, result);
                break;
            default:
                ApplyAccumulatorLogic(_opcode, A, result);
                break;
        }

        return result;
    }
}
