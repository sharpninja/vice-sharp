namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JSR-ABS-001 and FR-MOS6502-OP-PHA-IMP-001
    /// ac-shared-fetch-path. Include the initial fetch clocks in the shared control budget.
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-clock-order. Schedule seven clocks for BRK.
    /// </summary>
    private static int SharedControlClocks(byte opcode) => opcode switch
    {
        0x00 => 7,
        0x08 or 0x48 or 0x4C => 3,
        0x28 or 0x68 => 4,
        0x6C => 5,
        0x20 or 0x40 or 0x60 => 6,
        _ => 0
    };

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JMP-ABS-001 and FR-MOS6502-OP-JSR-ABS-001
    /// ac-control-clock-order. Fetch operands on the source clock before any stack effects.
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-clock-order. Fetch BRK's padding byte, then build its frame.
    /// </summary>
    private void AdvanceSharedControl(int remaining)
    {
        if (remaining == SharedControlClocks(_opcode) - 1)
        {
            var fullAddress = _opcode is 0x4C or 0x6C;
            var secondByte = ReadInstructionCoreOperand(last: !fullAddress);
            if (fullAddress)
                _effectiveAddress = secondByte;
            else if (_opcode == 0x20)
                _fetched = secondByte;
            return;
        }

        switch (_opcode)
        {
            case 0x00:
                AdvanceSharedBrk(remaining);
                break;
            case 0x4C or 0x6C:
                AdvanceSharedJump(remaining);
                break;
            case 0x20:
                AdvanceSharedCall(remaining);
                break;
            case 0x40 or 0x60:
                AdvanceSharedReturn(remaining);
                break;
            case 0x08 or 0x48:
                if (!_useDriveInstructionCoreTiming)
                    PushSharedStackRegister();
                else if (_opcode == 0x08)
                    SampleDriveOverflowInput?.Invoke();
                break;
            case 0x28 or 0x68:
                AdvanceSharedStackPull(remaining);
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JMP-IND-001 ac-control-clock-order.
    /// Use the pointer's original page for the high read, including an offset of FF.
    /// </summary>
    private void AdvanceSharedJump(int remaining)
    {
        if (remaining == SharedControlClocks(_opcode) - 2)
            _effectiveAddress |= (ushort)(ReadInstructionCoreOperand(high: true) << 8);
        else if (remaining == 2)
            _fetched = Read(_effectiveAddress);
        else
        {
            var highAddress = (ushort)((_effectiveAddress & 0xFF00) | ((_effectiveAddress + 1) & 0xFF));
            _effectiveAddress = (ushort)(_fetched | (Read(highAddress) << 8));
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JSR-ABS-001 ac-control-clock-order.
    /// Observe the original stack byte and read the high operand only after both pushes.
    /// </summary>
    private void AdvanceSharedCall(int remaining)
    {
        if (remaining == 4)
        {
            ReadSharedStackDummy();
            return;
        }

        if (remaining == 3)
            _visiblePC = _pc;
        if (_useDriveInstructionCoreTiming)
            return;

        switch (remaining)
        {
            case 3:
                Push((byte)(_pc >> 8));
                break;
            case 2:
                Push((byte)_pc);
                break;
            case 1:
                _effectiveAddress = ReadJsrTarget(_pc, _fetched);
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-RTS-IMP-001 and FR-MOS6502-OP-RTI-IMP-001
    /// ac-control-clock-order. Preserve the drive's grouped pulls and the VIC-20's
    /// individual stack clocks, including the RTS read before its increment.
    /// </summary>
    private void AdvanceSharedReturn(int remaining)
    {
        if (_useDriveInstructionCoreTiming)
        {
            if (_opcode == 0x60 && remaining == 1)
            {
                ReadSharedStackDummy();
                _effectiveAddress = PopWord();
                _visiblePC = _effectiveAddress;
                NotifySharedInstructionJump(_effectiveAddress);
                Read(_effectiveAddress);
            }
            return;
        }

        switch (remaining)
        {
            case 4:
                ReadSharedStackDummy();
                break;
            case 3:
                if (_opcode == 0x40)
                    _fetched = Pop();
                else
                    _effectiveAddress = Pop();
                break;
            case 2:
                if (_opcode == 0x40)
                    _effectiveAddress = Pop();
                else
                    _effectiveAddress |= (ushort)(Pop() << 8);
                break;
            case 1:
                if (_opcode == 0x40)
                    _effectiveAddress |= (ushort)(Pop() << 8);
                else
                    Read(_effectiveAddress);
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-PLP-IMP-001 and FR-MOS6502-OP-PLA-IMP-001
    /// ac-control-clock-order. Pull at the board's source clock without publishing
    /// status until its specified closing boundary.
    /// </summary>
    private void AdvanceSharedStackPull(int remaining)
    {
        if (remaining == 2)
        {
            if (!_useDriveInstructionCoreTiming || _opcode == 0x28)
                ReadSharedStackDummy();
            if (_useDriveInstructionCoreTiming && _opcode == 0x28)
            {
                _fetched = Pop();
                RecordSharedPlpIrqTransition();
            }
        }
        else if (!_useDriveInstructionCoreTiming)
        {
            if (_opcode == 0x68)
                A = Pop();
            else
                _fetched = Pop();
        }
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-PHP-IMP-001 ac-control-clock-order. Push an exported status byte or the accumulator.</summary>
    private void PushSharedStackRegister() => Push(_opcode == 0x08 ? (byte)(P | 0x30) : A);

    /// <summary>2026-12-18, FR-MOS6502-OP-RTS-IMP-001 ac-control-clock-order. The stack probe uses a dummy callback.</summary>
    private void ReadSharedStackDummy() => _bus.ReadDummy((ushort)(0x0100 | S));

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-PLP-IMP-001 ac-control-clock-order.
    /// Record the IRQ timing effect only when the pulled I bit differs.
    /// </summary>
    private void RecordSharedPlpIrqTransition()
    {
        var wasMasked = (P & 0x04) != 0;
        var willBeMasked = (_fetched & 0x04) != 0;
        _lastOpcodeEnablesIrq = wasMasked && !willBeMasked;
        _sharedLastOpcodeDisabledIrq = !wasMasked && willBeMasked;
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JSR-ABS-001 and FR-MOS6502-OP-RTI-IMP-001
    /// ac-control-clock-order. Complete the intermediate clock before the final bus operation.
    /// </summary>
    private bool HasIntermediateSharedControlCompletion() =>
        _useDriveInstructionCoreTiming
            ? _opcode == 0x20 && _cycle == InstructionCoreReadPhase + 1
            : _opcode == 0x40 && _cycle == InstructionCoreReadPhase + 2;

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-JSR-ABS-001 and FR-MOS6502-OP-RTI-IMP-001
    /// ac-control-clock-order. The drive's paired writes and the VIC-20 RTI
    /// status update occur after their corresponding clocks.
    /// </summary>
    private void CompleteIntermediateSharedControl()
    {
        if (_opcode == 0x20)
        {
            PushWord(_pc);
            _effectiveAddress = ReadJsrTarget(_pc, _fetched);
        }
        else
        {
            P = (byte)(_fetched | 0x20);
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-RTS-IMP-001 and FR-MOS6502-OP-PLA-IMP-001
    /// ac-control-clock-order. Retire the call, jump or stack operation at the final clock boundary.
    /// </summary>
    private void CompleteSharedControl()
    {
        switch (_opcode)
        {
            case 0x00:
                if (!_useDriveInstructionCoreTiming)
                    PublishSharedBrkVector();
                return;
            case 0x20:
                _pc = _effectiveAddress;
                PublishControlTransfer(_instructionPC, _pc, (ushort)(_instructionPC + 3), 0x20);
                return;
            case 0x4C or 0x6C:
                _pc = _effectiveAddress;
                NotifySharedInstructionJump(_pc);
                return;
            case 0x60:
                _pc = (ushort)(_effectiveAddress + 1);
                if (!_useDriveInstructionCoreTiming)
                    NotifySharedInstructionJump(_pc);
                return;
            case 0x40:
                if (_useDriveInstructionCoreTiming)
                {
                    ReadSharedStackDummy();
                    P = (byte)(Pop() | 0x20);
                    _effectiveAddress = PopWord();
                }
                _pc = _effectiveAddress;
                NotifySharedInstructionJump(_pc);
                return;
            case 0x08 or 0x48:
                if (_useDriveInstructionCoreTiming)
                    PushSharedStackRegister();
                break;
            case 0x68:
                if (_useDriveInstructionCoreTiming)
                {
                    ReadSharedStackDummy();
                    A = Pop();
                }
                UpdateNZ(A);
                break;
            case 0x28:
                if (!_useDriveInstructionCoreTiming)
                    RecordSharedPlpIrqTransition();
                P = (byte)(_fetched | 0x20);
                break;
        }

        _pc = (ushort)(_instructionPC + 1);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-vector-arbitration.
    /// 2026-12-22, TR-SYSTEM-CORE-001 ac-vic20-irq-nmi-vector-redirection.
    /// Sample and acknowledge an eligible VIC-20 NMI before IRQ or BRK vector reads.
    /// </summary>
    internal Func<bool>? TryAcknowledgeVectorNmi { get; set; }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-stack-and-status and ac-brk-clock-order.
    /// Use the same frame on both boards, retaining the 1541's paired writes and reads.
    /// </summary>
    private void AdvanceSharedBrk(int remaining)
    {
        switch (remaining)
        {
            case 5:
                _visiblePC = _pc;
                P |= 0x10;
                if (_useDriveInstructionCoreTiming)
                    PushWord(_pc);
                else
                    Push((byte)(_pc >> 8));
                break;
            case 4:
                if (!_useDriveInstructionCoreTiming)
                    Push((byte)_pc);
                break;
            case 3:
                Push((byte)(P | 0x20));
                break;
            case 2:
                ReadSharedBrkVector();
                break;
            case 1:
                if (!_useDriveInstructionCoreTiming)
                    _effectiveAddress = (ushort)(_fetched | (Read((ushort)(_effectiveAddress + 1)) << 8));
                break;
        }
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-vector-arbitration.
    /// Sample NMI once after the status push and mask IRQ before reading the chosen vector.
    /// </summary>
    private void ReadSharedBrkVector()
    {
        _effectiveAddress = TryAcknowledgeVectorNmi?.Invoke() == true ? (ushort)0xFFFA : (ushort)0xFFFE;
        P |= 0x04;
        _fetched = Read(_effectiveAddress);
        if (_useDriveInstructionCoreTiming)
        {
            _effectiveAddress = (ushort)(_fetched | (Read((ushort)(_effectiveAddress + 1)) << 8));
            PublishSharedBrkVector();
        }
    }

    /// <summary>2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-clock-order. Publish the vector and open its instruction window.</summary>
    private void PublishSharedBrkVector()
    {
        _pc = _visiblePC = _effectiveAddress;
        NotifySharedInstructionJump(_pc);
    }
}
