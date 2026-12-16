namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mapped-alu-so.
    /// Select the maximum remaining clocks of the fourteen memory ADC and SBC forms.
    /// The indexed paths release the unused page-crossing clock when possible.
    /// </summary>
    private static int DriveMappedArithmeticClocks(byte opcode)
    {
        if ((opcode & 0x60) != 0x60)
            return 0;

        return (opcode & 0x1f) switch
        {
            0x05 => 2,
            0x0d or 0x15 => 3,
            0x19 or 0x1d => 4,
            0x01 or 0x11 => 5,
            _ => 0
        };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mapped-alu-so.
    /// Preserve the physical load order and grouped source clocks of the pinned drive macros.
    /// </summary>
    private void AdvanceDriveMappedArithmetic()
    {
        int remaining = _cycle--;
        if (remaining == DriveMappedArithmeticClocks(_opcode))
        {
            _effectiveAddress = Read(_pc++);
            return;
        }

        switch (_opcode & 0x1f)
        {
            case 0x05:
                ApplyDriveArithmetic(Read(_effectiveAddress));
                break;
            case 0x15:
                if (remaining == 2)
                {
                    Read(_effectiveAddress);
                    _fetched = Read(unchecked((byte)(_effectiveAddress + X)));
                }
                else
                    ApplyDriveArithmetic(_fetched);
                break;
            case 0x0d:
                if (remaining == 2)
                    _effectiveAddress |= (ushort)(Read(_pc++) << 8);
                else
                    ApplyDriveArithmetic(Read(_effectiveAddress));
                break;
            case 0x19:
                AdvanceDriveIndexedArithmetic(remaining, Y);
                break;
            case 0x1d:
                AdvanceDriveIndexedArithmetic(remaining, X);
                break;
            case 0x01 when remaining == 1:
                Read(_effectiveAddress);
                byte indexPointer = unchecked((byte)(_effectiveAddress + X));
                ApplyDriveArithmetic(Read(ReadDriveZeroPagePointer(indexPointer)));
                break;
            case 0x11 when remaining == 2:
                _effectiveAddress = ReadDriveZeroPagePointer((byte)_effectiveAddress);
                if (!DriveArithmeticCrossesPage(_effectiveAddress, Y))
                {
                    _cycle = 0;
                    ApplyDriveArithmetic(Read(unchecked((ushort)(_effectiveAddress + Y))));
                }
                break;
            case 0x11 when remaining == 1:
                ReadDriveIndexedDummy(_effectiveAddress, Y);
                ApplyDriveArithmetic(Read(unchecked((ushort)(_effectiveAddress + Y))));
                break;
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mapped-alu-so.
    /// Fetch the high byte, optionally read the old page, and then take the final data.
    /// </summary>
    private void AdvanceDriveIndexedArithmetic(int remaining, byte index)
    {
        switch (remaining)
        {
            case 3:
                _effectiveAddress |= (ushort)(Read(_pc++) << 8);
                if (!DriveArithmeticCrossesPage(_effectiveAddress, index))
                    _cycle = 1;
                break;
            case 2:
                ReadDriveIndexedDummy(_effectiveAddress, index);
                break;
            case 1:
                ApplyDriveArithmetic(Read(unchecked((ushort)(_effectiveAddress + index))));
                break;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Read low then high with zero-page wrapping.</summary>
    private ushort ReadDriveZeroPagePointer(byte pointer)
    {
        byte low = Read(pointer);
        byte high = Read(unchecked((byte)(pointer + 1)));
        return (ushort)(low | (high << 8));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Check the address calculation's low-byte carry.</summary>
    private static bool DriveArithmeticCrossesPage(ushort address, byte index) => (address & 0xff) + index > 0xff;

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Drive the old high byte during the dummy access.</summary>
    private void ReadDriveIndexedDummy(ushort address, byte index) =>
        Read((ushort)((address & 0xff00) | ((address + index) & 0xff)));

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so.
    /// Decode the fourteen compound arithmetic opcodes and their fixed clock budgets after fetch.
    /// </summary>
    private static int DriveCompoundArithmeticClocks(byte opcode)
    {
        if ((opcode & 0x60) != 0x60)
            return 0;

        return (opcode & 0x1f) switch
        {
            0x07 => 4,
            0x0f or 0x17 => 5,
            0x1b or 0x1f => 6,
            0x03 or 0x13 => 7,
            _ => 0
        };
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so.
    /// Follow VICE's read order and queue each write for its clock's completion.
    /// </summary>
    private void AdvanceDriveCompoundArithmetic()
    {
        int remaining = _cycle--;
        if (remaining == DriveCompoundArithmeticClocks(_opcode))
        {
            _effectiveAddress = Read(_pc++);
            return;
        }
        if (remaining <= 2)
        {
            _driveBusCompletionPending = true;
            return;
        }
        if (remaining == 3)
        {
            _fetched = Read(_effectiveAddress);
            return;
        }

        switch (_opcode & 0x1f)
        {
            case 0x17:
                Read(_effectiveAddress);
                _effectiveAddress = unchecked((byte)(_effectiveAddress + X));
                break;
            case 0x0f:
                _effectiveAddress |= (ushort)(Read(_pc++) << 8);
                break;
            case 0x1b or 0x1f:
                if (remaining == 5)
                    _effectiveAddress |= (ushort)(Read(_pc++) << 8);
                else
                    AdvanceDriveCompoundIndex((_opcode & 0x1f) == 0x1b ? Y : X);
                break;
            case 0x03 when remaining == 6:
                Read(_effectiveAddress);
                _effectiveAddress = unchecked((byte)(_effectiveAddress + X));
                break;
            case 0x03 when remaining == 5:
            case 0x13 when remaining == 6:
                _effectiveAddress = ReadDriveZeroPagePointer((byte)_effectiveAddress);
                break;
            case 0x13 when remaining == 4:
                AdvanceDriveCompoundIndex(Y);
                break;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-rmw-alu-so. Read the old page even when the indexed address stays there.</summary>
    private void AdvanceDriveCompoundIndex(byte index)
    {
        ReadDriveIndexedDummy(_effectiveAddress, index);
        _effectiveAddress = unchecked((ushort)(_effectiveAddress + index));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so.
    /// Write the old data before arithmetic and SO, then write the new data after the last clock.
    /// </summary>
    private void CompleteDriveCompoundWrite()
    {
        _bus.Write(_effectiveAddress, _fetched);
        if (_cycle == 1)
        {
            _fetched = (_opcode & 0x80) == 0 ? ROR(_fetched) : unchecked((byte)(_fetched + 1));
            ApplyDriveArithmetic(_fetched);
            _visiblePC = _pc;
        }
    }
}
