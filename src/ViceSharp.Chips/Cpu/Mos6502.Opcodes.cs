namespace ViceSharp.Chips.Cpu;

partial class Mos6502
{
    // Absolute,X read-modify-write opcodes (ASL/ROL/LSR/ROR/DEC/INC $nnnn,X:
    // 0x1E/0x3E/0x5E/0x7E/0xDE/0xFE) take 7 cycles: opcode, lo, hi, dummy read
    // at the un-fixed page, real read, RMW dummy write of the old value, write
    // (VICE 6510dtvcore.c INT_ABS_I_RMW; TR-LOCKSTEP-VSF-001).
    private static readonly byte[] OpCycleCounts = new byte[256]
    {
        /* 00 */ 7, 6, 2, 8, 3, 3, 5, 5, 3, 2, 2, 2, 4, 4, 6, 6,
        /* 10 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7,
        /* 20 */ 6, 6, 2, 8, 3, 3, 5, 5, 4, 2, 2, 2, 4, 4, 6, 6,
        /* 30 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7,
        /* 40 */ 6, 6, 2, 8, 3, 3, 5, 5, 3, 2, 2, 2, 3, 4, 6, 6,
        /* 50 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7,
        /* 60 */ 6, 6, 2, 8, 3, 3, 5, 5, 4, 2, 2, 2, 5, 4, 6, 6,
        /* 70 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7,
        /* 80 */ 2, 6, 2, 6, 3, 3, 3, 3, 2, 2, 2, 2, 4, 4, 4, 4,
        /* 90 */ 2, 6, 2, 6, 4, 4, 4, 4, 2, 5, 2, 5, 5, 5, 5, 5,
        /* A0 */ 2, 6, 2, 6, 3, 3, 3, 3, 2, 2, 2, 2, 4, 4, 4, 4,
        /* B0 */ 2, 5, 2, 5, 4, 4, 4, 4, 2, 4, 2, 4, 4, 4, 4, 4,
        /* C0 */ 2, 6, 2, 8, 3, 3, 5, 5, 2, 2, 2, 2, 4, 4, 6, 6,
        /* D0 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7,
        /* E0 */ 2, 6, 2, 8, 3, 3, 5, 5, 2, 2, 2, 2, 4, 4, 6, 6,
        /* F0 */ 2, 5, 2, 8, 4, 4, 6, 6, 2, 4, 2, 7, 4, 4, 7, 7
    };

    private byte Fetch()
    {
        return _bus.Read(PC++);
    }

    private ushort FetchWord()
    {
        byte lo = Fetch();
        byte hi = Fetch();
        return (ushort)(lo | (hi << 8));
    }

    /// <summary>
    /// Executes a complete opcode through the instruction-at-a-time path.
    /// 2026-11-23, FR-MOS6510-ISA-001 ac-01 and D6/R18: preserve the opcode
    /// address across fetch for VICE's branch displacement base.
    /// 2026-11-27, FR-MOS6510-OP-JSR-ABS-001 ac-execute-instruction-late-high.
    /// The direct JSR path preserves the mapped operand and stack ordering of pinned VICE.
    /// </summary>
    /// <returns>The opcode's base cycle count.</returns>
    public int ExecuteInstruction()
    {
        var instructionAddress = PC;
        byte opcode = Fetch();
        byte cycles = OpCycleCounts[opcode];

        _instructionPC = instructionAddress;
        ExecuteOpcode(opcode);

        return cycles;
    }

    private partial int GetCycleCount(byte opcode) => OpCycleCounts[opcode];

    private partial AddressingMode GetAddressingMode(byte opcode)
    {
        // Addressing mode lookup table implementation
        return (opcode & 0x03) switch
        {
            0 => (opcode & 0x18) switch
            {
                0x00 => AddressingMode.Immediate,
                0x08 => AddressingMode.ZeroPage,
                0x10 => AddressingMode.Absolute,
                0x18 => AddressingMode.Indirect,
                _ => AddressingMode.Implied
            },
            1 => (opcode & 0x10) switch
            {
                0x00 => AddressingMode.ZeroPageX,
                0x10 => AddressingMode.AbsoluteX,
                _ => AddressingMode.Implied
            },
            2 => (opcode & 0x10) switch
            {
                0x00 => AddressingMode.ZeroPageY,
                0x10 => AddressingMode.AbsoluteY,
                _ => AddressingMode.Implied
            },
            _ => AddressingMode.Implied
        };
    }

    private partial bool ExecuteAddressing(AddressingMode mode)
    {
        bool pageCrossed = false;

        switch (mode)
        {
            case AddressingMode.Immediate:
                _effectiveAddress = PC++;
                break;
            case AddressingMode.ZeroPage:
                _effectiveAddress = Fetch();
                break;
            case AddressingMode.ZeroPageX:
                _effectiveAddress = (byte)(Fetch() + X);
                break;
            case AddressingMode.ZeroPageY:
                _effectiveAddress = (byte)(Fetch() + Y);
                break;
            case AddressingMode.Absolute:
                _effectiveAddress = FetchWord();
                break;
            case AddressingMode.AbsoluteX:
                ushort baseAddr = FetchWord();
                _effectiveAddress = (ushort)(baseAddr + X);
                pageCrossed = (baseAddr & 0xFF00) != (_effectiveAddress & 0xFF00);
                break;
            case AddressingMode.AbsoluteY:
                baseAddr = FetchWord();
                _effectiveAddress = (ushort)(baseAddr + Y);
                pageCrossed = (baseAddr & 0xFF00) != (_effectiveAddress & 0xFF00);
                break;
            case AddressingMode.IndirectX:
                byte zpAddr = (byte)(Fetch() + X);
                _effectiveAddress = (ushort)(_bus.Read(zpAddr) | (_bus.Read((byte)(zpAddr + 1)) << 8));
                break;
            case AddressingMode.IndirectY:
                zpAddr = Fetch();
                baseAddr = (ushort)(_bus.Read(zpAddr) | (_bus.Read((byte)(zpAddr + 1)) << 8));
                _effectiveAddress = (ushort)(baseAddr + Y);
                pageCrossed = (baseAddr & 0xFF00) != (_effectiveAddress & 0xFF00);
                break;
            case AddressingMode.Relative:
                sbyte offset = (sbyte)Fetch();
                _effectiveAddress = (ushort)(PC + offset);
                break;
        }

        _fetched = _bus.Read(_effectiveAddress);
        return pageCrossed;
    }

    private partial bool IsPageBoundaryCycleRequired(byte opcode)
    {
        // Opcodes that require extra cycle on page boundary
        return (opcode & 0x0F) is 0x19 or 0x1D or 0x1E or 0x39 or 0x3D or 0x3E or 0x59 or 0x5D or 0x5E or 0x79 or 0x7D or 0x7E or 0xB1 or 0xB9 or 0xBD or 0xD1 or 0xD9 or 0xDD or 0xF1 or 0xF9 or 0xFD;
    }

    /// <remarks>2026-12-12, FR-MOS6510-ISA-001: The full byte/alias decoder is the source-audit boundary for pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 6510core.c instruction macros. JSR stack-alias and late-high reads, register updates and mapped side effects stay in one opcode dispatch; style-only case partitioning obscures this contract.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "2026-12-12, FR-MOS6510-ISA-001: The full byte/alias decoder is the source-audit boundary for pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 6510core.c instruction macros. JSR stack-alias and late-high reads, register updates and mapped side effects stay in one opcode dispatch; style-only case partitioning obscures this contract.")]
    private partial void ExecuteOpcode(byte opcode)
    {
        byte value;
        switch (opcode)
        {
            // LDA - Load Accumulator
            case 0xA9: A = _bus.Read(Immediate()); UpdateNZ(A); break;
            case 0xA5: A = _bus.Read(ZeroPage()); UpdateNZ(A); break;
            case 0xB5: A = _bus.Read(ZeroPageX()); UpdateNZ(A); break;
            case 0xAD: A = _bus.Read(Absolute()); UpdateNZ(A); break;
            case 0xBD: A = _bus.Read(AbsoluteX()); UpdateNZ(A); break;
            case 0xB9: A = _bus.Read(AbsoluteY()); UpdateNZ(A); break;
            case 0xA1: A = _bus.Read(IndirectX()); UpdateNZ(A); break;
            case 0xB1: A = _bus.Read(IndirectY()); UpdateNZ(A); break;

            // LDX - Load X Register
            case 0xA2: X = _bus.Read(Immediate()); UpdateNZ(X); break;
            case 0xA6: X = _bus.Read(ZeroPage()); UpdateNZ(X); break;
            case 0xB6: X = _bus.Read(ZeroPageY()); UpdateNZ(X); break;
            case 0xAE: X = _bus.Read(Absolute()); UpdateNZ(X); break;
            case 0xBE: X = _bus.Read(AbsoluteY()); UpdateNZ(X); break;

            // LDY - Load Y Register
            case 0xA0: Y = _bus.Read(Immediate()); UpdateNZ(Y); break;
            case 0xA4: Y = _bus.Read(ZeroPage()); UpdateNZ(Y); break;
            case 0xB4: Y = _bus.Read(ZeroPageX()); UpdateNZ(Y); break;
            case 0xAC: Y = _bus.Read(Absolute()); UpdateNZ(Y); break;
            case 0xBC: Y = _bus.Read(AbsoluteX()); UpdateNZ(Y); break;

            // NOP - No Operation
            case 0xEA: break;

            // BRK - Force Interrupt
            // PC was already advanced past the opcode byte during fetch
            // (now PC = BRK+1). BRK also consumes the following signature
            // byte even though it is not read, so the stacked return
            // address is PC+1 (i.e. BRK+2). The pushed status byte has
            // the B flag (bit 4) set to distinguish BRK from a hardware
            // IRQ/NMI; the live P register gets the I flag set so the
            // handler runs with IRQs masked.
            case 0x00:
                PushWord((ushort)(PC + 1));
                Push((byte)(P | 0x10)); // Push P with B flag set (software interrupt)
                P |= 0x04; // Set Interrupt Disable flag
                PC = _bus.Read(0xFFFE);
                PC |= (ushort)(_bus.Read(0xFFFF) << 8);
                NotifySharedInstructionJump(PC);
                break;

            // RTI - Return from Interrupt
            case 0x40:
                P = Pop();
                PC = PopWord();
                NotifySharedInstructionJump(PC);
                break;

            // RTS - Return from Subroutine
            case 0x60:
                PC = PopWord();
                PC++;
                NotifySharedInstructionJump(PC);
                break;

            // JMP - Jump
            case 0x4C:
            {
                var source = (ushort)(PC - 1);
                var target = Absolute();
                PC = target;
                PublishControlTransfer(source, target, 0, opcode);
                break;
            }
            case 0x6C:
            {
                var source = (ushort)(PC - 1);
                var target = Indirect();
                PC = target;
                PublishControlTransfer(source, target, 0, opcode);
                break;
            }

            // JSR - Jump to Subroutine
            case 0x20:
            {
                ushort jsrSource = unchecked((ushort)(PC - 1));
                byte targetLow = Fetch();
                ushort highAddress = PC;
                ReadStackDummy();
                PushWord(highAddress);
                ushort target = ReadJsrTarget(highAddress, targetLow);
                PC = target;
                PublishControlTransfer(jsrSource, target, unchecked((ushort)(highAddress + 1)), opcode);
                break;
            }

            // STA - Store Accumulator
            case 0x85: _bus.Write(ZeroPage(), A); break;
            case 0x95: _bus.Write(ZeroPageX(), A); break;
            case 0x8D: _bus.Write(Absolute(), A); break;
            case 0x9D: _bus.Write(AbsoluteX(), A); break;
            case 0x99: _bus.Write(AbsoluteY(), A); break;
            case 0x81: _bus.Write(IndirectX(), A); break;
            case 0x91: _bus.Write(IndirectY(), A); break;

            // STX - Store X Register
            case 0x86: _bus.Write(ZeroPage(), X); break;
            case 0x96: _bus.Write(ZeroPageY(), X); break;
            case 0x8E:
                var stxAddress = Absolute();
                _bus.Write(stxAddress, X);
                DelayNextFetchAfterMappedIoWrite(stxAddress);
                break;

            // STY - Store Y Register
            case 0x84: _bus.Write(ZeroPage(), Y); break;
            case 0x94: _bus.Write(ZeroPageX(), Y); break;
            case 0x8C: _bus.Write(Absolute(), Y); break;

            // TAX - Transfer Accumulator to X
            case 0xAA: X = A; UpdateNZ(X); break;

            // TAY - Transfer Accumulator to Y
            case 0xA8: Y = A; UpdateNZ(Y); break;

            // TXA - Transfer X to Accumulator
            case 0x8A: A = X; UpdateNZ(A); break;

            // TYA - Transfer Y to Accumulator
            case 0x98: A = Y; UpdateNZ(A); break;

            // TXS - Transfer X to Stack Pointer
            case 0x9A: S = X; break;

            // TSX - Transfer Stack Pointer to X
            case 0xBA: X = S; UpdateNZ(X); break;

            // INX - Increment X Register
            case 0xE8: X++; UpdateNZ(X); break;

            // INY - Increment Y Register
            case 0xC8: Y++; UpdateNZ(Y); break;

            // DEX - Decrement X Register
            case 0xCA: X--; UpdateNZ(X); break;

            // DEY - Decrement Y Register
            case 0x88: Y--; UpdateNZ(Y); break;

            // CLC - Clear Carry Flag
            case 0x18: P &= 0xFE; break;

            // SEC - Set Carry Flag
            case 0x38: P |= 0x01; break;

            // CLI - Clear Interrupt Disable. VICE OPCODE_ENABLES_IRQ when I
            // was set, then LOCAL_SET_INTERRUPT(0).
            case 0x58:
                if ((P & 0x04) != 0)
                    _lastOpcodeEnablesIrq = true;
                P &= 0xFB;
                break;

            // SEI - Set Interrupt Disable
            case 0x78: P |= 0x04; break;

            // CLV - Clear Overflow Flag
            case 0xB8: P &= 0xBF; break;

            // SED - Set Decimal Flag
            case 0xF8: P |= 0x08; break;

            // CLD - Clear Decimal Flag
            case 0xD8: P &= 0xF7; break;

            // PHA - Push Accumulator
            case 0x48: Push(A); break;

            // PHP - Push Processor Status
            case 0x08: Push((byte)(P | 0x10)); break;

            // PLA - Pull Accumulator
            case 0x68: A = Pop(); UpdateNZ(A); break;

            // PLP - Pull Processor Status
            // VICE LOCAL_SET_STATUS keeps P_BREAK from the stack; LOCAL_STATUS ORs U.
            case 0x28: P = (byte)(Pop() | 0x20); break;

            // BIT - Bit Test
            case 0x24: TestBits(_bus.Read(ZeroPage())); break;
            case 0x2C: TestBits(_bus.Read(Absolute())); break;

            // NOP undocumented variants
            case 0x1A:
            case 0x3A:
            case 0x5A:
            case 0x7A:
            case 0xDA:
            case 0xFA:
                break;

            // INC - Increment Memory
            case 0xE6:
                _effectiveAddress = ZeroPage();
                value = _bus.Read(_effectiveAddress);
                value++;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xF6:
                _effectiveAddress = ZeroPageX();
                value = _bus.Read(_effectiveAddress);
                value++;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xEE:
                _effectiveAddress = Absolute();
                value = _bus.Read(_effectiveAddress);
                value++;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xFE:
                _effectiveAddress = AbsoluteX();
                value = _bus.Read(_effectiveAddress);
                value++;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;

            // DEC - Decrement Memory
            case 0xC6:
                _effectiveAddress = ZeroPage();
                value = _bus.Read(_effectiveAddress);
                value--;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xD6:
                _effectiveAddress = ZeroPageX();
                value = _bus.Read(_effectiveAddress);
                value--;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xCE:
                _effectiveAddress = Absolute();
                value = _bus.Read(_effectiveAddress);
                value--;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;
            case 0xDE:
                _effectiveAddress = AbsoluteX();
                value = _bus.Read(_effectiveAddress);
                value--;
                _bus.Write(_effectiveAddress, value);
                UpdateNZ(value);
                break;

            // CMP - Compare Accumulator
            case 0xC9: Compare(A, Immediate()); break;
            case 0xC5: Compare(A, ZeroPage()); break;
            case 0xD5: Compare(A, ZeroPageX()); break;
            case 0xCD: Compare(A, Absolute()); break;
            case 0xDD: Compare(A, AbsoluteX()); break;
            case 0xD9: Compare(A, AbsoluteY()); break;
            case 0xC1: Compare(A, IndirectX()); break;
            case 0xD1: Compare(A, IndirectY()); break;

            // CPX - Compare X Register
            case 0xE0: Compare(X, Immediate()); break;
            case 0xE4: Compare(X, ZeroPage()); break;
            case 0xEC: Compare(X, Absolute()); break;

            // CPY - Compare Y Register
            case 0xC0: Compare(Y, Immediate()); break;
            case 0xC4: Compare(Y, ZeroPage()); break;
            case 0xCC: Compare(Y, Absolute()); break;

            // Branch Instructions
            case 0x10: BranchRelative((P & 0x80) == 0); break; // BPL
            case 0x30: BranchRelative((P & 0x80) != 0); break; // BMI
            case 0x50: BranchRelative((P & 0x40) == 0); break; // BVC
            case 0x70: BranchRelative((P & 0x40) != 0); break; // BVS
            case 0x90: BranchRelative((P & 0x01) == 0); break; // BCC
            case 0xB0: BranchRelative((P & 0x01) != 0); break; // BCS
            case 0xD0: BranchRelative((P & 0x02) == 0); break; // BNE
            case 0xF0: BranchRelative((P & 0x02) != 0); break; // BEQ

            // Logical AND
            case 0x29: ApplyAccumulatorLogic(opcode, A, _bus.Read(Immediate())); break;
            case 0x25: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPage())); break;
            case 0x35: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPageX())); break;
            case 0x2D: ApplyAccumulatorLogic(opcode, A, _bus.Read(Absolute())); break;
            case 0x3D: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteX())); break;
            case 0x39: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteY())); break;
            case 0x21: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectX())); break;
            case 0x31: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectY())); break;

            // Logical OR
            case 0x09: ApplyAccumulatorLogic(opcode, A, _bus.Read(Immediate())); break;
            case 0x05: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPage())); break;
            case 0x15: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPageX())); break;
            case 0x0D: ApplyAccumulatorLogic(opcode, A, _bus.Read(Absolute())); break;
            case 0x1D: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteX())); break;
            case 0x19: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteY())); break;
            case 0x01: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectX())); break;
            case 0x11: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectY())); break;

            // Logical Exclusive OR
            case 0x49: ApplyAccumulatorLogic(opcode, A, _bus.Read(Immediate())); break;
            case 0x45: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPage())); break;
            case 0x55: ApplyAccumulatorLogic(opcode, A, _bus.Read(ZeroPageX())); break;
            case 0x4D: ApplyAccumulatorLogic(opcode, A, _bus.Read(Absolute())); break;
            case 0x5D: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteX())); break;
            case 0x59: ApplyAccumulatorLogic(opcode, A, _bus.Read(AbsoluteY())); break;
            case 0x41: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectX())); break;
            case 0x51: ApplyAccumulatorLogic(opcode, A, _bus.Read(IndirectY())); break;

            // Arithmetic Shift Left
            case 0x0A: A = ASL(A); break;
            case 0x06:
                _effectiveAddress = ZeroPage();
                _bus.Write(_effectiveAddress, ASL(_bus.Read(_effectiveAddress)));
                break;
            case 0x16:
                _effectiveAddress = ZeroPageX();
                _bus.Write(_effectiveAddress, ASL(_bus.Read(_effectiveAddress)));
                break;
            case 0x0E:
                _effectiveAddress = Absolute();
                _bus.Write(_effectiveAddress, ASL(_bus.Read(_effectiveAddress)));
                break;
            case 0x1E:
                _effectiveAddress = AbsoluteX();
                _bus.Write(_effectiveAddress, ASL(_bus.Read(_effectiveAddress)));
                break;

            // Logical Shift Right
            case 0x4A: A = LSR(A); break;
            case 0x46:
                _effectiveAddress = ZeroPage();
                _bus.Write(_effectiveAddress, LSR(_bus.Read(_effectiveAddress)));
                break;
            case 0x56:
                _effectiveAddress = ZeroPageX();
                _bus.Write(_effectiveAddress, LSR(_bus.Read(_effectiveAddress)));
                break;
            case 0x4E:
                _effectiveAddress = Absolute();
                _bus.Write(_effectiveAddress, LSR(_bus.Read(_effectiveAddress)));
                break;
            case 0x5E:
                _effectiveAddress = AbsoluteX();
                _bus.Write(_effectiveAddress, LSR(_bus.Read(_effectiveAddress)));
                break;

            // Rotate Left
            case 0x2A: A = ROL(A); break;
            case 0x26:
                _effectiveAddress = ZeroPage();
                _bus.Write(_effectiveAddress, ROL(_bus.Read(_effectiveAddress)));
                break;
            case 0x36:
                _effectiveAddress = ZeroPageX();
                _bus.Write(_effectiveAddress, ROL(_bus.Read(_effectiveAddress)));
                break;
            case 0x2E:
                _effectiveAddress = Absolute();
                _bus.Write(_effectiveAddress, ROL(_bus.Read(_effectiveAddress)));
                break;
            case 0x3E:
                _effectiveAddress = AbsoluteX();
                _bus.Write(_effectiveAddress, ROL(_bus.Read(_effectiveAddress)));
                break;

            // Rotate Right
            case 0x6A: A = ROR(A); break;
            case 0x66:
                _effectiveAddress = ZeroPage();
                _bus.Write(_effectiveAddress, ROR(_bus.Read(_effectiveAddress)));
                break;
            case 0x76:
                _effectiveAddress = ZeroPageX();
                _bus.Write(_effectiveAddress, ROR(_bus.Read(_effectiveAddress)));
                break;
            case 0x6E:
                _effectiveAddress = Absolute();
                _bus.Write(_effectiveAddress, ROR(_bus.Read(_effectiveAddress)));
                break;
            case 0x7E:
                _effectiveAddress = AbsoluteX();
                _bus.Write(_effectiveAddress, ROR(_bus.Read(_effectiveAddress)));
                break;

            // ADC - Add with Carry
            case 0x69: ADC(_bus.Read(Immediate())); break;
            case 0x65: ADC(_bus.Read(ZeroPage())); break;
            case 0x75: ADC(_bus.Read(ZeroPageX())); break;
            case 0x6D: ADC(_bus.Read(Absolute())); break;
            case 0x7D: ADC(_bus.Read(AbsoluteX())); break;
            case 0x79: ADC(_bus.Read(AbsoluteY())); break;
            case 0x61: ADC(_bus.Read(IndirectX())); break;
            case 0x71: ADC(_bus.Read(IndirectY())); break;

            // SBC - Subtract with Carry
            case 0xE9: SBC(_bus.Read(Immediate())); break;
            case 0xE5: SBC(_bus.Read(ZeroPage())); break;
            case 0xF5: SBC(_bus.Read(ZeroPageX())); break;
            case 0xED: SBC(_bus.Read(Absolute())); break;
            case 0xFD: SBC(_bus.Read(AbsoluteX())); break;
            case 0xF9: SBC(_bus.Read(AbsoluteY())); break;
            case 0xE1: SBC(_bus.Read(IndirectX())); break;
            case 0xF1: SBC(_bus.Read(IndirectY())); break;

            // KIL (CPU freeze)
            case 0x02: case 0x12: case 0x22: case 0x32: case 0x42: case 0x52: case 0x62: case 0x72:
            case 0x92: case 0xB2: case 0xD2: case 0xF2: break;

            // LAX (load A and X)
            case 0xAB: A = X = _bus.Read(Immediate()); UpdateNZ(A); break;
            case 0xA7: A = X = _bus.Read(ZeroPage()); UpdateNZ(A); break;
            case 0xB7: A = X = _bus.Read(ZeroPageY()); UpdateNZ(A); break;
            case 0xAF: A = X = _bus.Read(Absolute()); UpdateNZ(A); break;
            case 0xBF: A = X = _bus.Read(AbsoluteY()); UpdateNZ(A); break;
            case 0xA3: A = X = _bus.Read(IndirectX()); UpdateNZ(A); break;
            case 0xB3: A = X = _bus.Read(IndirectY()); UpdateNZ(A); break;

            // SAX (store A AND X)
            case 0x87: _bus.Write(ZeroPage(), (byte)(A & X)); break;
            case 0x97: _bus.Write(ZeroPageY(), (byte)(A & X)); break;
            case 0x8F: _bus.Write(Absolute(), (byte)(A & X)); break;
            case 0x83: _bus.Write(IndirectX(), (byte)(A & X)); break;

            default:
                // Unimplemented opcode - read to consume cycle
                break;
        }
    }

    private void UpdateNZ(byte value)
    {
        P = (byte)(P & ~(0x02 | 0x80));
        if (value == 0) P |= 0x02;
        if ((value & 0x80) != 0) P |= 0x80;
    }

    private void SetFlag(byte mask)
    {
        P |= mask;
    }

    private void ClearFlag(byte mask)
    {
        P = (byte)(P & ~mask);
    }

    private void Push(byte value)
    {
        _bus.Write((ushort)(0x0100 + S--), value);
    }

    /// <summary>
    /// 2026-11-27, FR-MOS6510-OP-JSR-ABS-001 ac-execute-instruction-late-high
    /// and TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence.
    /// Issue a mapped read at the current page-one stack address without advancing S.
    /// </summary>
    private void ReadStackDummy() => Read((ushort)(0x0100 | S));

    private byte Pop()
    {
        return _bus.Read((ushort)(0x0100 + ++S));
    }

    private void PushWord(ushort value)
    {
        Push((byte)(value >> 8));
        Push((byte)value);
    }

    private ushort PopWord()
    {
        byte lo = Pop();
        byte hi = Pop();
        return (ushort)(lo | (hi << 8));
    }

    private void Compare(byte register, ushort address)
    {
        CompareValue(register, _bus.Read(address));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 and TR-CYCLE-001 ac-04. Apply VICE CP
    /// flags to the value already read at the operand's scheduled clock.
    /// </summary>
    private void CompareValue(byte register, byte value)
    {
        ushort result = (ushort)(register - value);

        if (register >= value)
            P |= 0x01;
        else
            P &= 0xFE;

        UpdateNZ((byte)result);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BIT-ZP-001 and FR-MOS6510-OP-BIT-ABS-001 ac-bit-flags.
    /// Take N and V from the observed byte and Z from the masked A value.
    /// </summary>
    private void TestBits(byte value)
    {
        P = (byte)((P & 0x3D) | (value & 0xC0) | ((A & value) == 0 ? 2 : 0));
    }

    private void BranchRelative(bool shouldBranch)
    {
        // VICE BRANCH: INC_PC(2) then dest = reg_pc + (signed char)p1.
        // Do not use Fetch()/PC++: the PC setter also overwrites
        // _instructionPC, and a second operand read from an already
        // incremented _pc yields opcode+3 (Wolf64 2044617 $FF64 vs $FF63).
        sbyte offset = (sbyte)_bus.Read((ushort)(_instructionPC + 1));
        _pc = shouldBranch
            ? (ushort)((_instructionPC + 2) + offset)
            : (ushort)(_instructionPC + 2);
        if (shouldBranch)
            NotifySharedInstructionJump(_pc);
        _visiblePC = _pc;
    }

    private byte ASL(byte value)
    {
        if ((value & 0x80) != 0)
            P |= 0x01;
        else
            P &= 0xFE;

        value <<= 1;
        UpdateNZ(value);
        return value;
    }

    private byte LSR(byte value)
    {
        if ((value & 0x01) != 0)
            P |= 0x01;
        else
            P &= 0xFE;

        value >>= 1;
        UpdateNZ(value);
        return value;
    }

    private byte ROL(byte value)
    {
        byte carry = (byte)(P & 0x01);

        if ((value & 0x80) != 0)
            P |= 0x01;
        else
            P &= 0xFE;

        value = (byte)((value << 1) | carry);
        UpdateNZ(value);
        return value;
    }

    private byte ROR(byte value)
    {
        byte carry = (byte)((P & 0x01) << 7);

        if ((value & 0x01) != 0)
            P |= 0x01;
        else
            P &= 0xFE;

        value = (byte)((value >> 1) | carry);
        UpdateNZ(value);
        return value;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ARR-IMM-001 ac-rotate/ac-binary/ac-decimal.
    /// N/Z use the raw rotate. Decimal correction uses the masked
    /// byte and changes only the result and decimal carry.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-immediate-so.
    /// Share ARR arithmetic between the staged C64 and drive CPU.
    /// </summary>
    private void ApplyArr(byte value)
    {
        var masked = A & value;
        var rotated = (masked | ((P & 1) << 8)) >> 1;
        var result = rotated;
        bool carry;
        bool overflow;
        if ((P & 0x08) == 0)
        {
            carry = (rotated & 0x40) != 0;
            overflow = ((rotated ^ (rotated << 1)) & 0x40) != 0;
        }
        else
        {
            overflow = ((rotated ^ masked) & 0x40) != 0;
            if ((masked & 0x0F) + (masked & 1) > 5)
                result = (result & 0xF0) | ((result + 6) & 0x0F);
            carry = (masked & 0xF0) + (masked & 0x10) > 0x50;
            if (carry)
                result = (result & 0x0F) | ((result + 0x60) & 0xF0);
        }
        P = (byte)((P & 0x3C) | (rotated & 0x80) | (rotated == 0 ? 2 : 0) |
            (overflow ? 0x40 : 0) | (carry ? 1 : 0));
        A = (byte)result;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03. Follow pinned VICE NMOS ADC.
    /// Decimal Z comes from the binary sum. Decimal N and V come from
    /// the intermediate sum before high correction. The adjusted result sets C.
    /// </summary>
    private void ADC(byte value)
    {
        var carry = P & 0x01;
        var binary = A + value + carry;
        var intermediate = binary;
        var result = binary;
        if ((P & 0x08) != 0)
        {
            var low = (A & 0x0F) + (value & 0x0F) + carry;
            if (low > 9)
                low += 6;
            intermediate = (A & 0xF0) + (value & 0xF0) + (low & 0x0F);
            if (low > 0x0F)
                intermediate += 0x10;
            result = intermediate;
            if ((result & 0x1F0) > 0x90)
                result += 0x60;
        }

        var overflow = ((A ^ intermediate) & (value ^ intermediate) & 0x80) != 0;
        P = (byte)((P & 0x3C) | (intermediate & 0x80) | (overflow ? 0x40 : 0) |
            ((binary & 0xFF) == 0 ? 2 : 0) | (result > 0xFF ? 1 : 0));
        A = unchecked((byte)result);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03. Follow pinned VICE NMOS SBC.
    /// C/N/V/Z always use the binary difference. Decimal mode corrects
    /// the accumulator only, including inputs with invalid BCD digits.
    /// </summary>
    private void SBC(byte value)
    {
        var borrow = (P & 0x01) ^ 0x01;
        var binary = A - value - borrow;
        var result = binary;
        if ((P & 0x08) != 0)
        {
            var low = (A & 0x0F) - (value & 0x0F) - borrow;
            var high = (A & 0xF0) - (value & 0xF0);
            if ((low & 0x10) != 0)
            {
                low -= 6;
                high -= 0x10;
            }
            result = high | (low & 0x0F);
            if ((result & 0x100) != 0)
                result -= 0x60;
        }

        var overflow = ((A ^ binary) & (A ^ value) & 0x80) != 0;
        P = (byte)((P & 0x3C) | (binary & 0x80) | (overflow ? 0x40 : 0) |
            ((binary & 0xFF) == 0 ? 2 : 0) | (binary >= 0 ? 1 : 0));
        A = unchecked((byte)result);
    }

    /// <summary>FR-MOS6510-ISA-001/ac-01. Apply the resolved operand to A and update N and Z.</summary>
    private void ApplyAccumulatorLogic(byte opcode, byte accumulator, byte value)
    {
        A = (opcode >> 5) switch
        {
            0 => (byte)(accumulator | value),
            1 => (byte)(accumulator & value),
            2 => (byte)(accumulator ^ value),
            _ => throw new InvalidOperationException("Invalid accumulator logic opcode.")
        };
        UpdateNZ(A);
    }
}
