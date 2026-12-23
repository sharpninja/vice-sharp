namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    // The execution image already serializes the countdown and both operand
    // latches. A disjoint range keeps older in-flight images on their old path.
    private const int InstructionCoreReadPhase = 16;
    private const byte PackedFetchLatch = 1;
    private const byte ScalarFetchLatch = 2;
    private bool _sharedTranslatedFetch;

    private enum LoadMode : byte { None, Immediate, ZeroPage, ZeroPageX, ZeroPageY, Absolute, AbsoluteX, AbsoluteY, IndirectX, IndirectY }
    private enum LoadRegisters : byte { A, X, Y, Ax, StackAx }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-LDX-IMM-001, FR-MOS6502-OP-LDY-IMM-001,
    /// FR-MOS6502-OP-LAX-INDX-001, FR-MOS6502-OP-LAS-ABSY-001, and the
    /// other register-load variants. Decode the common addressing path and
    /// the destination selected by pinned VICE.
    /// </summary>
    private static (LoadMode Mode, LoadRegisters Registers) InstructionCoreLoadFor(byte opcode) => opcode switch
    {
        0xA9 => (LoadMode.Immediate, LoadRegisters.A),
        0xA5 => (LoadMode.ZeroPage, LoadRegisters.A),
        0xB5 => (LoadMode.ZeroPageX, LoadRegisters.A),
        0xAD => (LoadMode.Absolute, LoadRegisters.A),
        0xBD => (LoadMode.AbsoluteX, LoadRegisters.A),
        0xB9 => (LoadMode.AbsoluteY, LoadRegisters.A),
        0xA1 => (LoadMode.IndirectX, LoadRegisters.A),
        0xB1 => (LoadMode.IndirectY, LoadRegisters.A),
        0xA2 => (LoadMode.Immediate, LoadRegisters.X),
        0xA6 => (LoadMode.ZeroPage, LoadRegisters.X),
        0xB6 => (LoadMode.ZeroPageY, LoadRegisters.X),
        0xAE => (LoadMode.Absolute, LoadRegisters.X),
        0xBE => (LoadMode.AbsoluteY, LoadRegisters.X),
        0xA0 => (LoadMode.Immediate, LoadRegisters.Y),
        0xA4 => (LoadMode.ZeroPage, LoadRegisters.Y),
        0xB4 => (LoadMode.ZeroPageX, LoadRegisters.Y),
        0xAC => (LoadMode.Absolute, LoadRegisters.Y),
        0xBC => (LoadMode.AbsoluteX, LoadRegisters.Y),
        0xA7 => (LoadMode.ZeroPage, LoadRegisters.Ax),
        0xB7 => (LoadMode.ZeroPageY, LoadRegisters.Ax),
        0xAF => (LoadMode.Absolute, LoadRegisters.Ax),
        0xBF => (LoadMode.AbsoluteY, LoadRegisters.Ax),
        0xA3 => (LoadMode.IndirectX, LoadRegisters.Ax),
        0xB3 => (LoadMode.IndirectY, LoadRegisters.Ax),
        0xBB => (LoadMode.AbsoluteY, LoadRegisters.StackAx),
        _ => default
    };

    /// <summary>
    /// 2026-12-18. FR-MOS6502-OP-LDA-IMM-001, FR-MOS6502-OP-LDA-ZP-001,
    /// FR-MOS6502-OP-LDA-ZPX-001, FR-MOS6502-OP-LDA-ABS-001,
    /// FR-MOS6502-OP-LDA-ABSX-001, FR-MOS6502-OP-LDA-ABSY-001,
    /// FR-MOS6502-OP-LDA-INDX-001, and FR-MOS6502-OP-LDA-INDY-001.
    /// Schedule ac-mapped-fetch before the shared MOS6502 load body.
    /// 2026-12-19, ac-direct-fetch. Retain the scalar fetch selection in the existing operand latch.
    /// </summary>
    private bool BeginInstructionCoreRead(uint? packed, bool scalar = false)
    {
        if (!_useSharedInstructionCoreTiming)
            return false;

        var clocks = InstructionCoreReadClocks(_opcode);
        if (clocks == 0)
            return false;

        _cycle = InstructionCoreReadPhase + clocks - 1;
        _fetched = packed.HasValue ? PackedFetchLatch : scalar ? ScalarFetchLatch : (byte)0;
        if (packed.HasValue)
            _stagedReturnAddress = (ushort)(packed.Value >> 8);
        _suppressBootstrapBoundary = false;
        return true;
    }

    private static LoadMode InstructionCoreReadMode(byte opcode)
    {
        var mode = InstructionCoreLoadFor(opcode).Mode;
        return mode == LoadMode.None ? InstructionCoreAluFor(opcode).Mode : mode;
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-ABS-001 ac-shared-fetch-path.
    /// Admit stores to the shared scheduler with their own write clocks.
    /// FR-MOS6502-OP-BNE-REL-001 ac-shared-fetch-path. Branches begin with two fetch clocks.
    /// FR-MOS6502-OP-JSR-ABS-001 ac-shared-fetch-path. Retain separate shared control clock lengths.
    /// 2026-12-19, FR-MOS6502-OP-INC-ABSX-001 ac-shared-fetch-path. Admit documented RMW.</summary>
    private static int InstructionCoreReadClocks(byte opcode)
    {
        if (IsBranchOpcode(opcode))
            return 2;

        var control = SharedControlClocks(opcode);
        if (control != 0)
            return control;

        var modify = InstructionCoreModifyClocks(opcode);
        if (modify != 0)
            return modify;

        var store = InstructionCoreStoreMode(opcode);
        return store != LoadMode.None
            ? InstructionCoreStoreBodyClocks(store) + (IsAbsoluteStore(store) ? 3 : 2)
            : InstructionCoreReadOnlyClocks(opcode);
    }

    private static int InstructionCoreReadOnlyClocks(byte opcode) => InstructionCoreReadMode(opcode) switch
    {
        LoadMode.Immediate => 2,
        LoadMode.ZeroPage => 3,
        LoadMode.ZeroPageX or LoadMode.ZeroPageY or LoadMode.Absolute or LoadMode.AbsoluteX or LoadMode.AbsoluteY => 4,
        LoadMode.IndirectY => 5,
        LoadMode.IndirectX => 6,
        _ => NopModeFor(opcode) switch
        {
            NopMode.Implied or NopMode.Immediate => 2,
            NopMode.ZeroPage => 3,
            NopMode.ZeroPageX or NopMode.Absolute or NopMode.AbsoluteX => 4,
            _ => IsSharedInstructionCoreImplied(opcode) ? 2 : 0
        }
    };

    /// <summary>
    /// 2026-12-18, LDA ac-direct-fetch and NOP ac-shared-fetch-path.
    /// Capture the translated packet at the opcode clock.
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-shared-fetch-path. Preserve the selected JAM fetch view.
    /// </summary>
    private uint? CaptureInstructionCoreRead(ushort address)
    {
        if (!_sharedTranslatedFetch || !_bus.CanCapturePackedInstruction(address))
            return null;

        var opcode = _bus.Peek(address);
        if (InstructionCoreReadClocks(opcode) == 0 && !IsSharedJamOpcode(opcode))
            return null;

        return _bus.CapturePackedInstruction(address);
    }

    /// <summary>2026-12-19, ac-direct-fetch. Select the scalar path only after a jump or register import opened its window.</summary>
    private bool SelectScalarInstructionRead(ushort address) =>
        _sharedTranslatedFetch && _bus.CanReadScalarInstruction(address);

    /// <summary>
    /// 2026-12-18, LDA ac-direct-fetch/ac-mapped-fetch. Use the captured
    /// operands or issue the mapped read at each fetch clock.
    /// </summary>
    private byte ReadInstructionCoreOperand(bool high = false, bool last = true)
    {
        var address = _pc++;
        var value = _fetched == PackedFetchLatch
            ? (byte)(_stagedReturnAddress >> (high ? 8 : 0))
            : ReadUnpackedInstructionOperand(address);
        if (last)
            _fetched = 0;
        return value;
    }

    /// <summary>2026-12-19, ac-direct-fetch. Fetch each scalar byte at its own clock through the selected direct view.</summary>
    private byte ReadUnpackedInstructionOperand(ushort address) =>
        _fetched == ScalarFetchLatch ? _bus.ReadScalarInstruction(address) : _bus.ReadInstruction(_instructionPC, address);

    /// <summary>
    /// 2026-12-18, the eight LDA FRs ac-mapped-fetch and ac-register-result.
    /// Advance the shared operand latches. Data reads drive the destination
    /// before the closing clock, and retirement publishes flags and PC after it.
    /// 2026-12-18, FR-MOS6502-OP-STA-INDX-001 ac-store-clock-order.
    /// Route stores through the shared fetch and board write schedule.
    /// FR-MOS6502-OP-BNE-REL-001 ac-branch-closing-clocks. Route relative branches.
    /// FR-MOS6502-OP-JSR-ABS-001 ac-control-clock-order. Route stack and control
    /// instructions and retain their intermediate post-clock completion.
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZP-001 ac-modify-clock-order. Separate RMW clocks from read-only ALU work.
    /// </summary>
    private void AdvanceInstructionCoreRead()
    {
        var remaining = _cycle - InstructionCoreReadPhase;
        _cycle--;
        var store = InstructionCoreStoreMode(_opcode);
        var nopMode = NopModeFor(_opcode);
        var modify = InstructionCoreModifyClocks(_opcode);
        if (store != LoadMode.None)
            AdvanceInstructionCoreStore(store, remaining);
        else if (IsBranchOpcode(_opcode))
            AdvanceSharedInstructionBranch();
        else if (SharedControlClocks(_opcode) != 0)
            AdvanceSharedControl(remaining);
        else if (modify != 0)
            AdvanceInstructionCoreModify(remaining, modify);
        else if (nopMode != NopMode.None)
            AdvanceInstructionCoreNop(nopMode, remaining);
        else if (IsSharedInstructionCoreImplied(_opcode))
            FinishInstructionCoreImpliedFetch();
        else
            AdvanceInstructionCoreOperand(remaining);

        _driveBusCompletionPending = _cycle == InstructionCoreReadPhase
            || HasIntermediateSharedControlCompletion() || HasIntermediateSharedModifyCompletion();
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZP-001 ac-modify-clock-order.
    /// Publish shared instruction results at the closing clock boundary,
    /// or extend the active phase when a branch still has a dummy cycle.
    /// </summary>
    private void CompleteSharedInstructionCoreClock()
    {
        var store = InstructionCoreStoreMode(_opcode);
        var modify = InstructionCoreModifyClocks(_opcode);
        if (store != LoadMode.None)
            CompleteInstructionCoreStore(store);
        else if (IsBranchOpcode(_opcode))
        {
            if (CompleteSharedInstructionBranch())
                return;
        }
        else if (SharedControlClocks(_opcode) != 0)
            CompleteSharedControl();
        else if (modify != 0)
            CompleteInstructionCoreModify(modify);
        else if (IsSharedInstructionCoreImplied(_opcode))
            CompleteInstructionCoreImplied();
        else if (NopModeFor(_opcode) == NopMode.None)
            CompleteInstructionCoreOperand();
        _visiblePC = _pc;
        _cycle = 0;
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-CLC-IMP-001 and FR-MOS6502-OP-NOP-IMP-001
    /// ac-shared-fetch-path. Read the next byte during FETCH but consume only
    /// the one-byte implied instruction.
    /// </summary>
    private void FinishInstructionCoreImpliedFetch()
    {
        ReadInstructionCoreOperand();
        _pc = (ushort)(_instructionPC + 1);
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-CLC-IMP-001 ac-shared-fetch-path.
    /// Admit the register and flag instructions to the shared closing-clock path.
    /// </summary>
    private static bool IsSharedInstructionCoreImplied(byte opcode) =>
        IsImpliedRegisterOrFlagOpcode(opcode) && opcode is not (0x0A or 0x2A or 0x4A or 0x6A);

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-CLV-IMP-001 ac-register-clock-order and
    /// FR-MOS6502-OP-SEI-IMP-001 ac-irq-admission. Invoke the 1541 SO effect
    /// before CLV clears V and remember whether SEI changed I.
    /// </summary>
    private void CompleteInstructionCoreImplied()
    {
        if (_opcode == 0xB8 && _useDriveInstructionCoreTiming)
            DiscardDriveOverflowEdge?.Invoke();
        if (_opcode == 0x78)
            _sharedLastOpcodeDisabledIrq = (P & 0x04) == 0;
        ExecuteOpcode(_opcode);
    }

    /// <summary>2026-12-18, ac-register-clock-order. Share load, logic, compare and BIT addressing phases.</summary>
    private void AdvanceInstructionCoreOperand(int remaining)
    {
        var mode = InstructionCoreReadMode(_opcode);
        switch (mode)
        {
            case LoadMode.Immediate:
                _fetched = ReadInstructionCoreOperand();
                break;
            case LoadMode.ZeroPage:
                if (remaining == 2)
                    _effectiveAddress = ReadInstructionCoreOperand();
                else
                    ReadInstructionCoreData(_effectiveAddress);
                break;
            case LoadMode.ZeroPageX:
                AdvanceInstructionCoreZeroPageIndexed(remaining, X);
                break;
            case LoadMode.ZeroPageY:
                AdvanceInstructionCoreZeroPageIndexed(remaining, Y);
                break;
            case LoadMode.IndirectX:
                AdvanceMappedIndirectXLoad(remaining);
                break;
            case LoadMode.IndirectY:
                AdvanceMappedIndirectYLoad(remaining);
                break;
            default:
                var index = mode switch { LoadMode.AbsoluteX => X, LoadMode.AbsoluteY => Y, _ => (byte)0 };
                AdvanceInstructionCoreAbsolute(remaining, index);
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, ac-register-clock-order. VIC-20 LAX changes X during
    /// GET but commits A and N/Z afterward. LAS defers all outputs. The
    /// 1541 LDX/LDY/LAX/LAS commit registers and N/Z before CLK_ADD.
    /// 2026-12-18, FR-MOS6502-OP-ADC-ZP-001 ac-register-clock-order.
    /// Latch the arithmetic operand now and apply the result after CLK_ADD.
    /// </summary>
    private void ReadInstructionCoreData(ushort address)
    {
        _fetched = Read(address);
        var operation = InstructionCoreAluFor(_opcode).Operation;
        if (operation != ReadAlu.None)
        {
            if (_useDriveInstructionCoreTiming && operation is not (ReadAlu.Bit or ReadAlu.Arithmetic))
                ApplyInstructionCoreAlu(operation);
            return;
        }

        var registers = InstructionCoreLoadFor(_opcode).Registers;
        if (_useDriveInstructionCoreTiming && registers != LoadRegisters.A)
        {
            ApplyInstructionCoreLoad(registers, _fetched);
            return;
        }

        switch (registers)
        {
            case LoadRegisters.A:
                A = _fetched;
                break;
            case LoadRegisters.X or LoadRegisters.Ax:
                X = _fetched;
                break;
            case LoadRegisters.Y:
                Y = _fetched;
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, ac-register-clock-order. Commit results that VICE
    /// publishes after FETCH or after the final memory clock.
    /// 2026-12-18, FR-MOS6502-OP-ADC-ZP-001 ac-register-clock-order.
    /// Commit arithmetic at the closing clock on both boards.
    /// </summary>
    private void CompleteInstructionCoreOperand()
    {
        var (aluMode, operation) = InstructionCoreAluFor(_opcode);
        if (operation != ReadAlu.None)
        {
            if (!_useDriveInstructionCoreTiming || aluMode == LoadMode.Immediate ||
                operation is ReadAlu.Bit or ReadAlu.Arithmetic)
                ApplyInstructionCoreAlu(operation);
            return;
        }

        var (mode, registers) = InstructionCoreLoadFor(_opcode);
        if (mode == LoadMode.Immediate)
            ApplyInstructionCoreLoad(registers, _fetched);
        else if (registers == LoadRegisters.A)
            UpdateNZ(_fetched);
        else if (!_useDriveInstructionCoreTiming)
            ApplyInstructionCoreLoad(registers, _fetched);
    }

    private void ApplyInstructionCoreLoad(LoadRegisters registers, byte value)
    {
        switch (registers)
        {
            case LoadRegisters.A:
                A = value;
                break;
            case LoadRegisters.X:
                X = value;
                break;
            case LoadRegisters.Y:
                Y = value;
                break;
            case LoadRegisters.Ax:
                A = X = value;
                break;
            case LoadRegisters.StackAx:
                value &= S;
                A = X = S = value;
                break;
        }
        UpdateNZ(value);
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-LDA-ZPX-001 ac-bus. Both cores read the
    /// unindexed byte first. Drive LOAD_ZERO_X groups the reads before CLK_ADD.
    /// </summary>
    private void AdvanceInstructionCoreZeroPageIndexed(int remaining, byte index, bool discard = false)
    {
        if (remaining == 3)
        {
            _effectiveAddress = ReadInstructionCoreOperand();
            return;
        }

        if (remaining == 2)
            _bus.ReadDummy(_effectiveAddress);

        if (remaining == (_useDriveInstructionCoreTiming ? 2 : 1))
        {
            var address = (byte)(_effectiveAddress + index);
            if (discard)
                _bus.ReadDummy(address);
            else
                ReadInstructionCoreData(address);
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-LDA-ABS-001, ABSX and ABSY ac-bus.
    /// Share the two address fetches and add one dummy read on a page carry.
    /// </summary>
    private void AdvanceInstructionCoreAbsolute(int remaining, byte index, bool discard = false, bool finalDummy = false)
    {
        if (remaining == 3)
        {
            _effectiveAddress = ReadInstructionCoreOperand(last: false);
            return;
        }
        if (remaining == 2)
        {
            _effectiveAddress |= (ushort)(ReadInstructionCoreOperand(high: true) << 8);
            return;
        }

        var target = (ushort)(_effectiveAddress + index);
        var provisional = (ushort)((_effectiveAddress & 0xFF00) | (target & 0xFF));
        if (provisional != target && _fetched == 0)
        {
            _bus.ReadDummy(provisional);
            _cycle = InstructionCoreReadPhase + 1;
            _fetched = 1;
        }
        else if (finalDummy)
            _bus.ReadDummy(target);
        else if (discard)
            Read(target);
        else
            ReadInstructionCoreData(target);
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-LDA-INDX-001 ac-bus. Share pointer byte
    /// order and zero-page wrap, grouping reads only for the drive core.
    /// </summary>
    private void AdvanceMappedIndirectXLoad(int remaining)
    {
        if (remaining == 5)
            _effectiveAddress = ReadInstructionCoreOperand();
        else if (_useDriveInstructionCoreTiming && remaining == 1)
        {
            _bus.ReadDummy(_effectiveAddress);
            _effectiveAddress = (byte)(_effectiveAddress + X);
            _fetched = Read(_effectiveAddress);
            _effectiveAddress = (ushort)(_fetched | (Read((byte)(_effectiveAddress + 1)) << 8));
            ReadInstructionCoreData(_effectiveAddress);
        }
        else if (!_useDriveInstructionCoreTiming)
        {
            switch (remaining)
            {
                case 4:
                    _bus.ReadDummy(_effectiveAddress);
                    _effectiveAddress = (byte)(_effectiveAddress + X);
                    break;
                case 3:
                    _fetched = Read(_effectiveAddress);
                    break;
                case 2:
                    _effectiveAddress = (ushort)(_fetched | (Read((byte)(_effectiveAddress + 1)) << 8));
                    break;
                case 1:
                    ReadInstructionCoreData(_effectiveAddress);
                    break;
            }
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-LDA-INDY-001 ac-bus. Read the same
    /// pointer and effective addresses while retaining the drive clock grouping.
    /// </summary>
    private void AdvanceMappedIndirectYLoad(int remaining)
    {
        if (remaining == 4)
        {
            _effectiveAddress = ReadInstructionCoreOperand();
            return;
        }
        if (!_useDriveInstructionCoreTiming && remaining == 3)
        {
            _fetched = Read(_effectiveAddress);
            return;
        }
        if (!_useDriveInstructionCoreTiming && remaining == 2)
        {
            _effectiveAddress = (ushort)(_fetched | (Read((byte)(_effectiveAddress + 1)) << 8));
            _fetched = 0;
            return;
        }
        if (remaining != 1)
            return;

        if (_useDriveInstructionCoreTiming && _fetched == 0)
        {
            var low = Read(_effectiveAddress);
            _effectiveAddress = (ushort)(low | (Read((byte)(_effectiveAddress + 1)) << 8));
        }
        var target = (ushort)(_effectiveAddress + Y);
        var provisional = (ushort)((_effectiveAddress & 0xFF00) | (target & 0xFF));
        if (provisional != target)
        {
            if (_fetched == 0)
            {
                _fetched = 1;
                _cycle = InstructionCoreReadPhase + 1;
                if (!_useDriveInstructionCoreTiming)
                    _bus.ReadDummy(provisional);
                return;
            }
            if (_useDriveInstructionCoreTiming)
                _bus.ReadDummy(provisional);
        }
        ReadInstructionCoreData(target);
    }
}
