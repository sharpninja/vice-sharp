namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    private enum NopMode : byte { None, Implied, Immediate, ZeroPage, ZeroPageX, Absolute, AbsoluteX }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-NOP-IMP-001 and the 27 NMOS NOP aliases.
    /// Select ac-shared-fetch-path and the VIC-20 or 1541 NOP body from
    /// pinned VICE 6510dtvcore.c and 6510core.c.
    /// </summary>
    private static NopMode NopModeFor(byte opcode) => opcode switch
    {
        0x1A or 0x3A or 0x5A or 0x7A or 0xDA or 0xEA or 0xFA => NopMode.Implied,
        0x80 or 0x82 or 0x89 or 0xC2 or 0xE2 => NopMode.Immediate,
        0x04 or 0x44 or 0x64 => NopMode.ZeroPage,
        0x14 or 0x34 or 0x54 or 0x74 or 0xD4 or 0xF4 => NopMode.ZeroPageX,
        0x0C => NopMode.Absolute,
        0x1C or 0x3C or 0x5C or 0x7C or 0xDC or 0xFC => NopMode.AbsoluteX,
        _ => NopMode.None
    };

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-NOP-ZP04-001 ac-vic20-nop-body and
    /// ac-1541-nop-body. Keep the 1541's empty zero-page body clock, and
    /// share the indexed addressing clocks with the mapped LDA path.
    /// 2026-12-18, FR-MOS6502-OP-NOP-IMP-001 ac-shared-fetch-path.
    /// Reuse the implied instruction's second fetch.
    /// </summary>
    private void AdvanceInstructionCoreNop(NopMode mode, int remaining)
    {
        switch (mode)
        {
            case NopMode.Implied:
                FinishInstructionCoreImpliedFetch();
                break;
            case NopMode.Immediate:
                ReadInstructionCoreOperand();
                break;
            case NopMode.ZeroPage:
                if (remaining == 2)
                    _effectiveAddress = ReadInstructionCoreOperand();
                else if (!_useDriveInstructionCoreTiming)
                    _bus.ReadDummy(_effectiveAddress);
                break;
            case NopMode.ZeroPageX:
                AdvanceInstructionCoreZeroPageIndexed(remaining, X, discard: true);
                break;
            case NopMode.Absolute:
                AdvanceInstructionCoreAbsolute(remaining, 0, discard: true, finalDummy: !_useDriveInstructionCoreTiming);
                break;
            case NopMode.AbsoluteX:
                AdvanceInstructionCoreAbsolute(remaining, X, discard: true, finalDummy: true);
                break;
        }
    }
}
