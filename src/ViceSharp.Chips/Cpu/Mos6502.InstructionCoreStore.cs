namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-STA-ZP-001 and FR-MOS6502-OP-SHA-INDY-001
    /// ac-shared-fetch-path. Decode the store addressing independently of the written register.
    /// </summary>
    private static LoadMode InstructionCoreStoreMode(byte opcode) => opcode switch
    {
        0x84 or 0x85 or 0x86 or 0x87 => LoadMode.ZeroPage,
        0x94 or 0x95 => LoadMode.ZeroPageX,
        0x96 or 0x97 => LoadMode.ZeroPageY,
        0x8C or 0x8D or 0x8E or 0x8F => LoadMode.Absolute,
        0x9C or 0x9D => LoadMode.AbsoluteX,
        0x99 or 0x9B or 0x9E or 0x9F => LoadMode.AbsoluteY,
        0x81 or 0x83 => LoadMode.IndirectX,
        0x91 or 0x93 => LoadMode.IndirectY,
        _ => LoadMode.None
    };

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-INDX-001 ac-store-clock-order. Use the VICE body clock count.</summary>
    private static int InstructionCoreStoreBodyClocks(LoadMode mode) => mode switch
    {
        LoadMode.ZeroPage or LoadMode.Absolute => 1,
        LoadMode.ZeroPageX or LoadMode.ZeroPageY or LoadMode.AbsoluteX or LoadMode.AbsoluteY => 2,
        LoadMode.IndirectX or LoadMode.IndirectY => 4,
        _ => 0
    };

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-ABS-001 ac-shared-fetch-path. The operand includes a high byte for absolute stores.</summary>
    private static bool IsAbsoluteStore(LoadMode mode) =>
        mode is LoadMode.Absolute or LoadMode.AbsoluteX or LoadMode.AbsoluteY;

    /// <summary>2026-12-18, FR-MOS6502-OP-SHA-INDY-001 ac-masked-store-carry. Select the mask and post-write PC behavior.</summary>
    private static bool IsMaskedInstructionCoreStore(byte opcode) =>
        opcode is 0x93 or 0x9B or 0x9C or 0x9E or 0x9F;

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-STA-INDX-001 and FR-MOS6502-OP-STA-ABSY-001
    /// ac-store-clock-order. Share fetch and addressing phases. The VIC-20 writes
    /// before the closing clock. The drive writes after the closing clock.
    /// </summary>
    private void AdvanceInstructionCoreStore(LoadMode mode, int remaining)
    {
        var bodyClocks = InstructionCoreStoreBodyClocks(mode);
        var absolute = IsAbsoluteStore(mode);
        if (remaining > bodyClocks)
        {
            if (absolute && remaining == bodyClocks + 1)
                _effectiveAddress |= (ushort)(ReadInstructionCoreOperand(high: true) << 8);
            else
                _effectiveAddress = ReadInstructionCoreOperand(last: !absolute);
            return;
        }

        if (_useDriveInstructionCoreTiming
            ? _opcode == 0x8D || mode is LoadMode.AbsoluteX or LoadMode.AbsoluteY
            : !IsMaskedInstructionCoreStore(_opcode))
            _visiblePC = _pc;

        switch (mode)
        {
            case LoadMode.ZeroPageX or LoadMode.ZeroPageY:
                if (remaining == 2 && (!_useDriveInstructionCoreTiming || _opcode == 0x97))
                    _bus.ReadDummy(_effectiveAddress);
                break;
            case LoadMode.AbsoluteX or LoadMode.AbsoluteY:
                if (remaining == 2)
                    _bus.ReadDummy(InstructionCoreStoreProvisional(mode == LoadMode.AbsoluteX ? X : Y));
                break;
            case LoadMode.IndirectX:
                AdvanceInstructionCoreIndirectXStore(remaining);
                break;
            case LoadMode.IndirectY:
                AdvanceInstructionCoreIndirectYStore(remaining);
                break;
        }

        if (remaining == 1 && !_useDriveInstructionCoreTiming)
            WriteInstructionCoreStore(mode);
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-INDX-001 ac-store-clock-order. Group all pointer reads on the drive's final clock.</summary>
    private void AdvanceInstructionCoreIndirectXStore(int remaining)
    {
        if (_useDriveInstructionCoreTiming)
        {
            if (remaining != 1)
                return;

            _bus.ReadDummy(_effectiveAddress);
            _effectiveAddress = (byte)(_effectiveAddress + X);
            _fetched = Read(_effectiveAddress);
            ReadInstructionCoreStorePointerHigh();
            if (_opcode == 0x81)
                _visiblePC = _pc;
            return;
        }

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
                ReadInstructionCoreStorePointerHigh();
                break;
        }
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-STA-INDY-001 and FR-MOS6502-OP-SHA-INDY-001
    /// ac-store-clock-order. SHA observes an ordinary provisional read on both boards.
    /// </summary>
    private void AdvanceInstructionCoreIndirectYStore(int remaining)
    {
        switch (remaining)
        {
            case 4:
                _fetched = Read(_effectiveAddress);
                if (_useDriveInstructionCoreTiming)
                    ReadInstructionCoreStorePointerHigh();
                break;
            case 3:
                if (!_useDriveInstructionCoreTiming)
                    ReadInstructionCoreStorePointerHigh();
                break;
            case 2:
                var provisional = InstructionCoreStoreProvisional(Y);
                if (_opcode == 0x93)
                    Read(provisional);
                else
                    _bus.ReadDummy(provisional);
                break;
        }
    }

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-INDY-001 ac-store-address-and-value. The pointer high callback wraps inside page zero.</summary>
    private void ReadInstructionCoreStorePointerHigh() =>
        _effectiveAddress = (ushort)(_fetched | (Read((byte)(_effectiveAddress + 1)) << 8));

    /// <summary>2026-12-18, FR-MOS6502-OP-STA-ABSX-001 ac-store-address-and-value. Hold the base page throughout the provisional read.</summary>
    private ushort InstructionCoreStoreProvisional(byte index) =>
        (ushort)((_effectiveAddress & 0xFF00) | ((_effectiveAddress + index) & 0xFF));

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-SHA-ABSY-001 ac-masked-store-carry.
    /// Substitute the masked source for the high address only on low-byte carry.
    /// </summary>
    private void WriteInstructionCoreStore(LoadMode mode)
    {
        var value = _opcode switch
        {
            0x84 or 0x8C or 0x94 or 0x9C => Y,
            0x86 or 0x8E or 0x96 or 0x9E => X,
            0x83 or 0x87 or 0x8F or 0x97 or 0x93 or 0x9B or 0x9F => (byte)(A & X),
            _ => A
        };
        var index = mode switch
        {
            LoadMode.ZeroPageX or LoadMode.AbsoluteX => X,
            LoadMode.ZeroPageY or LoadMode.AbsoluteY or LoadMode.IndirectY => Y,
            _ => (byte)0
        };
        var target = (ushort)(_effectiveAddress + index);
        if (mode is LoadMode.ZeroPageX or LoadMode.ZeroPageY)
            target = (byte)target;
        if (IsMaskedInstructionCoreStore(_opcode))
        {
            value = (byte)(value & ((_effectiveAddress >> 8) + 1));
            if ((_effectiveAddress & 0xFF) + index > 0xFF)
                target = (ushort)((target & 0xFF) | (value << 8));
        }

        _bus.Write(target, value);
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-SAX-ZPY-001 and FR-MOS6502-OP-SHS-ABSY-001
    /// ac-store-clock-order. Complete the drive write and apply SHS stack state after the write.
    /// </summary>
    private void CompleteInstructionCoreStore(LoadMode mode)
    {
        if (_useDriveInstructionCoreTiming)
        {
            if ((mode is LoadMode.ZeroPageX or LoadMode.ZeroPageY) && _opcode != 0x97)
                _bus.ReadDummy(_effectiveAddress);
            if (IsAbsoluteStore(mode) || mode is LoadMode.IndirectX or LoadMode.IndirectY || _opcode == 0x97)
                _visiblePC = _pc;
            WriteInstructionCoreStore(mode);
        }
        if (_opcode == 0x9B)
            S = (byte)(A & X);
    }
}
