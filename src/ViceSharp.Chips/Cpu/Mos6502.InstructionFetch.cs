using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Cpu;

partial class Mos6502
{
    /// <summary>
    /// Fetch state for the shared per-cycle 6502 engine. The opcode address
    /// stays fixed during fetch so the instruction body can apply its own
    /// PC advance or jump after the final fetch clock.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. Follow the pinned
    /// x64sc FETCH_OPCODE load and CLK_INC order, including the second
    /// read on implied instructions and the opcode-controlled third read.
    /// </summary>
    internal struct InstructionFetch(ushort instructionAddress)
    {
        private enum Slot : byte
        {
            Opcode,
            FirstOperand,
            SecondOperand,
            Complete
        }

        private Slot _next;
        private bool _readModeSelected;
        private bool _packed;
        private uint _packedBytes;

        internal byte Opcode { get; private set; }
        /// <summary>2026-11-26, TR-PUBSUB-CPU-001. Address of the original opcode fetch for completion observers.</summary>
        internal readonly ushort InstructionAddress => instructionAddress;
        internal byte Low { get; private set; }
        internal byte High { get; private set; }
        internal readonly bool Ready => _next == Slot.Complete;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02.
        /// The boundary for interrupt admission precedes the opcode read.
        /// </summary>
        internal readonly bool IsOpcodePending => _next == Slot.Opcode;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-LXA-IMM-001
        /// ac-rdy. Identifies the hold window after the opcode and before its first operand.
        /// </summary>
        internal readonly bool IsFirstOperandPending => _next == Slot.FirstOperand;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Choose the translated
        /// branch once, before the first opcode grant or hold consumes a clock.
        /// </summary>
        internal void SelectReadMode(IBus bus)
        {
            if (_readModeSelected)
                return;
            _packed = bus.CanCapturePackedInstruction(instructionAddress);
            _readModeSelected = true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute.
        /// Override a completed fetch using the saved JAM byte or the
        /// packed opcode and operand bytes returned by the ROM trap handler.
        /// </summary>
        internal void ReplaceCompletedOpcode(uint packed)
        {
            Opcode = (byte)(packed & 0xFF);
            Low = (byte)((packed >> 8) & 0xFF);
            High = (byte)((packed >> 16) & 0xFF);
        }

        /// <summary>
        /// Advance one granted fetch slot. The caller waits through held clocks.
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Capture the direct packet
        /// on the opcode grant and use its bytes over the remaining fetch clocks.
        /// 2026-11-26, TEST-VICE-001 ac-04. Observe the actual byte
        /// returned by the bus as an ordinary instruction read.
        /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
        /// Select the machine's instruction view for each byte in this fetch.
        /// </summary>
        /// <exception cref="InvalidOperationException">The fetch has completed.</exception>
        internal void Step(IBus bus, Action<BusCycleTransfer>? observe = null)
        {
            if (Ready)
                throw new InvalidOperationException("Instruction fetch already completed.");

            byte value;
            if (_packed)
            {
                if (_next == Slot.Opcode)
                    _packedBytes = bus.CapturePackedInstruction(instructionAddress);
                value = (byte)(_packedBytes >> (8 * (int)_next));
            }
            else
            {
                var address = unchecked((ushort)(instructionAddress + (int)_next));
                value = bus.ReadInstruction(instructionAddress, address);
                observe?.Invoke(new(BusCycleAccess.Read, address, value));
            }
            switch (_next)
            {
                case Slot.Opcode:
                    Opcode = value;
                    _next = Slot.FirstOperand;
                    break;
                case Slot.FirstOperand:
                    Low = value;
                    _next = ReadsThirdByte(Opcode) ? Slot.SecondOperand : Slot.Complete;
                    break;
                case Slot.SecondOperand:
                    High = value;
                    _next = Slot.Complete;
                    break;
            }
        }

        /// <summary>
        /// 6510dtvcore.c fetch_tab: all rows include $C-$F, and odd rows also include $9 and $B.
        /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-clock-order. Reuse the live fetch width during JAM.
        /// </summary>
        internal static bool ReadsThirdByte(byte opcode)
        {
            var column = opcode & 0x0F;
            return column >= 0x0C || ((opcode & 0x10) != 0 && column is 0x09 or 0x0B);
        }
    }
}
