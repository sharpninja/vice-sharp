namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    private enum ReadAlu : byte { None, Logic, CompareA, CompareX, CompareY, Bit, Arithmetic, UndocumentedImmediate }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-ORA-INDX-001, FR-MOS6502-OP-AND-INDX-001,
    /// FR-MOS6502-OP-EOR-INDX-001, FR-MOS6502-OP-CMP-INDX-001,
    /// FR-MOS6502-OP-CPX-IMM-001, FR-MOS6502-OP-CPY-IMM-001 and
    /// FR-MOS6502-OP-BIT-ZP-001 ac-shared-fetch-path.
    /// Decode the grouped NMOS reads and the standalone compare/BIT forms.
    /// 2026-12-18, FR-MOS6502-OP-ADC-IMM-001, FR-MOS6502-OP-SBC-IMMEB-001
    /// and FR-MOS6502-OP-ARR-IMM-001 ac-shared-fetch-path. Decode the
    /// arithmetic reads, including the two standalone immediate encodings.
    /// 2026-12-19, FR-MOS6502-OP-ANE-IMM-001 and FR-MOS6502-OP-LXA-IMM-001
    /// ac-shared-fetch-path. Decode the six compound immediate operations.
    /// </summary>
    private static (LoadMode Mode, ReadAlu Operation) InstructionCoreAluFor(byte opcode)
    {
        switch (opcode)
        {
            case 0xE0: return (LoadMode.Immediate, ReadAlu.CompareX);
            case 0xE4: return (LoadMode.ZeroPage, ReadAlu.CompareX);
            case 0xEC: return (LoadMode.Absolute, ReadAlu.CompareX);
            case 0xC0: return (LoadMode.Immediate, ReadAlu.CompareY);
            case 0xC4: return (LoadMode.ZeroPage, ReadAlu.CompareY);
            case 0xCC: return (LoadMode.Absolute, ReadAlu.CompareY);
            case 0x24: return (LoadMode.ZeroPage, ReadAlu.Bit);
            case 0x2C: return (LoadMode.Absolute, ReadAlu.Bit);
            case 0x6B or 0xEB: return (LoadMode.Immediate, ReadAlu.Arithmetic);
            case 0x0B or 0x2B or 0x4B or 0x8B or 0xAB or 0xCB:
                return (LoadMode.Immediate, ReadAlu.UndocumentedImmediate);
        }

        var operation = (opcode >> 5) switch
        {
            0 or 1 or 2 => ReadAlu.Logic,
            3 or 7 => ReadAlu.Arithmetic,
            6 => ReadAlu.CompareA,
            _ => ReadAlu.None
        };
        if (operation == ReadAlu.None)
            return default;

        var mode = (opcode & 0x1F) switch
        {
            0x01 => LoadMode.IndirectX,
            0x05 => LoadMode.ZeroPage,
            0x09 => LoadMode.Immediate,
            0x0D => LoadMode.Absolute,
            0x11 => LoadMode.IndirectY,
            0x15 => LoadMode.ZeroPageX,
            0x19 => LoadMode.AbsoluteY,
            0x1D => LoadMode.AbsoluteX,
            _ => LoadMode.None
        };
        return mode == LoadMode.None ? default : (mode, operation);
    }

    /// <summary>
    /// 2026-12-18, logic and compare ac-register-clock-order. Reuse the
    /// accumulator, compare and BIT operations with the scheduled operand.
    /// 2026-12-18, FR-MOS6502-OP-ADC-IMM-001 ac-register-clock-order.
    /// Use the same arithmetic on both boards and apply the SO effect on the drive.
    /// 2026-12-19, FR-MOS6502-OP-SBX-IMM-001 ac-immediate-clock-order.
    /// Apply the latched undocumented operand after its fetch clock.
    /// </summary>
    private void ApplyInstructionCoreAlu(ReadAlu operation)
    {
        switch (operation)
        {
            case ReadAlu.Logic:
                ApplyAccumulatorLogic(_opcode, A, _fetched);
                break;
            case ReadAlu.CompareA:
                CompareValue(A, _fetched);
                break;
            case ReadAlu.CompareX:
                CompareValue(X, _fetched);
                break;
            case ReadAlu.CompareY:
                CompareValue(Y, _fetched);
                break;
            case ReadAlu.Bit:
                if (_useDriveInstructionCoreTiming)
                    ApplyDriveBitValue(_fetched);
                else
                    TestBits(_fetched);
                break;
            case ReadAlu.Arithmetic:
                if (_useDriveInstructionCoreTiming)
                    ApplyDriveArithmetic(_fetched);
                else
                    ApplyInstructionCoreArithmetic(_fetched);
                break;
            case ReadAlu.UndocumentedImmediate:
                ApplyLatchedUndocumentedImmediate(_opcode, _fetched);
                break;
        }
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ANC-IMM0B-001, FR-MOS6502-OP-ANC-IMM2B-001,
    /// FR-MOS6502-OP-ASR-IMM-001, FR-MOS6502-OP-ANE-IMM-001, FR-MOS6502-OP-LXA-IMM-001
    /// and FR-MOS6502-OP-SBX-IMM-001 ac-immediate-result. Apply the shared
    /// latched ALU operation. Only the staged 6510 path can report a held operand fetch.
    /// </summary>
    private void ApplyLatchedUndocumentedImmediate(byte opcode, byte value, bool heldOperand = false)
    {
        switch (opcode)
        {
            case 0x0B or 0x2B:
                A &= value;
                P = (byte)((P & 0xFE) | (A >> 7));
                UpdateNZ(A);
                break;
            case 0x4B:
                A = LSR((byte)(A & value));
                break;
            case 0x6B:
                ApplyArr(value);
                break;
            case 0x8B:
                A = (byte)((A | (heldOperand ? 0xEE : 0xEF)) & X & value);
                UpdateNZ(A);
                break;
            case 0xAB:
                A = X = (byte)((A | 0xEE) & value);
                UpdateNZ(A);
                break;
            case 0xCB:
                var difference = (A & X) - value;
                X = unchecked((byte)difference);
                P = (byte)((P & 0xFE) | (difference >= 0 ? 1 : 0));
                UpdateNZ(X);
                break;
        }
    }
}
