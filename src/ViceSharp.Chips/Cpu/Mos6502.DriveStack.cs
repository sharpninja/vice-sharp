namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence.
    /// Return the drive stack instruction budget after the opcode read.
    /// </summary>
    private static int DriveStackClocks(byte opcode) => opcode switch
    {
        0x08 or 0x48 => 2,
        0x28 or 0x68 => 3,
        0x20 or 0x40 or 0x60 => 5,
        _ => 0
    };

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence.
    /// Preserve the grouped VICE stack accesses and stage any transfers that occur after a clock.
    /// 2026-11-27, ac-c64-native-c1541-status-so. Sample SO before PHP and retain it during PLP.
    /// </summary>
    private void AdvanceDriveStack()
    {
        int remaining = _cycle--;
        if (remaining == DriveStackClocks(_opcode))
        {
            byte parameter = Read(_pc);
            if (_opcode == 0x20)
            {
                _fetched = parameter;
                _pc++;
            }
            return;
        }

        switch (_opcode)
        {
            case 0x08:
                SampleDriveOverflowInput?.Invoke();
                QueueDriveStackAccess();
                break;
            case 0x28 when remaining == 2:
                ReadStackDummy();
                _fetched = Pop();
                break;
            case 0x28 when remaining == 1:
                _lastOpcodeEnablesIrq = (P & 0x04) != 0 && (_fetched & 0x04) == 0;
                P = (byte)(_fetched | 0x20);
                break;
            case 0x48 or 0x68 or 0x40 when remaining == 1:
                QueueDriveStackAccess();
                break;
            case 0x60 when remaining == 1:
                ReadStackDummy();
                _pc = PopWord();
                Read(_pc);
                _pc++;
                _visiblePC = _pc;
                break;
            case 0x20 when remaining == 4:
                ReadStackDummy();
                break;
            case 0x20 when remaining == 2:
                QueueDriveStackAccess();
                break;
            case 0x20 when remaining == 1:
                ushort returnPc = unchecked((ushort)(_pc + 1));
                _pc = _effectiveAddress;
                _visiblePC = _pc;
                PublishControlTransfer(_currentInstructionPc, _pc, returnPc, 0x20);
                break;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Prevent an early boundary before a queued access.</summary>
    private void QueueDriveStackAccess()
    {
        _cycle = 1;
        _driveBusCompletionPending = true;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence.
    /// Execute the grouped transfers at their elapsed clocks, including the late JSR operand reread.
    /// </summary>
    private void CompleteDriveStackAccess()
    {
        switch (_opcode)
        {
            case 0x08:
                Push((byte)(P | 0x30));
                break;
            case 0x48:
                Push(A);
                break;
            case 0x68:
                ReadStackDummy();
                A = Pop();
                UpdateNZ(A);
                break;
            case 0x40:
                ReadStackDummy();
                P = (byte)(Pop() | 0x20);
                _pc = PopWord();
                break;
            case 0x20:
                _visiblePC = _pc;
                PushWord(_pc);
                _effectiveAddress = ReadJsrTarget(_pc, _fetched);
                return;
        }

        _visiblePC = _pc;
        _cycle = 0;
    }
}
