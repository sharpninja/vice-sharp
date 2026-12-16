namespace ViceSharp.Chips.Cpu;

partial class Mos6502
{
    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// The registered clock adapter whose in-flight state belongs to the CPU image.
    /// </summary>
    internal CycleExecution? ActiveCycleExecution { get; private set; }

    internal sealed partial class CycleExecution
    {
        /// <summary>
        /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
        /// Value copy of the CPU pipeline after the last completed gate.
        /// Registers, the bus, device configuration and clock position are owned by the caller.
        /// </summary>
        internal readonly record struct ReplayState
        {
            internal InstructionFetch Fetch { get; init; }
            internal BodyPhase Body { get; init; }
            internal byte JsrOperandHigh { get; init; }
            internal ushort Address { get; init; }
            internal OperandOperation OperandOperation { get; init; }
            internal OperandRegister OperandRegister { get; init; }
            internal byte OperandValue { get; init; }
            internal byte ModifiedValue { get; init; }
            internal byte OperandLength { get; init; }
            internal byte Pointer { get; init; }
            internal byte IndirectIndex { get; init; }
            internal ushort IndirectBase { get; init; }
            internal bool IndirectPreIndexed { get; init; }
            internal byte NoopLength { get; init; }
            internal byte? JammedOpcode { get; init; }
            internal byte LastUnjammedOpcode { get; init; }
            internal bool RomTrapResolved { get; init; }
            internal bool HeldSensitiveCycle { get; init; }
            internal ushort InterruptVector { get; init; }
            internal HardwareInterrupt HardwareInterrupt { get; init; }
            internal bool OpcodeBoundaryPrepared { get; init; }
            internal bool StackPullPrepared { get; init; }
            internal byte LastOpcode { get; init; }
            internal bool LastOpcodeDisablesIrq { get; init; }
            internal bool LastOpcodeDelaysInterrupt { get; init; }
            internal bool LastOpcodeEnablesIrq { get; init; }
            internal long ExecutedCycles { get; init; }
            internal bool ConsumedViceClock { get; init; }
            internal int ViceClocks { get; init; }
        }

        /// <summary>
        /// 2026-11-26, FR-SNP-003. Associate the clocked staged adapter with its CPU.
        /// </summary>
        internal void AttachToCpu()
        {
            if (cpu.ActiveCycleExecution is not null)
                throw new InvalidOperationException("The CPU already has a registered cycle engine.");
            cpu.ActiveCycleExecution = this;
        }

        /// <summary>
        /// 2026-11-26, FR-SNP-003. Remove the association when the clock detaches this adapter.
        /// </summary>
        internal void DetachFromCpu() => cpu.ActiveCycleExecution = null;

        /// <summary>
        /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
        /// Copy the pipeline without advancing the clock or invoking any device.
        /// </summary>
        internal ReplayState CaptureReplayState() => new()
        {
            Fetch = _fetch,
            Body = _body,
            JsrOperandHigh = _jsrOperandHigh,
            Address = _address,
            OperandOperation = _operandOperation,
            OperandRegister = _operandRegister,
            OperandValue = _operandValue,
            ModifiedValue = _modifiedValue,
            OperandLength = _operandLength,
            Pointer = _pointer,
            IndirectIndex = _indirectIndex,
            IndirectBase = _indirectBase,
            IndirectPreIndexed = _indirectPreIndexed,
            NoopLength = _noopLength,
            JammedOpcode = _jammedOpcode,
            LastUnjammedOpcode = _lastUnjammedOpcode,
            RomTrapResolved = _romTrapResolved,
            HeldSensitiveCycle = _heldSensitiveCycle,
            InterruptVector = _interruptVector,
            HardwareInterrupt = _hardwareInterrupt,
            OpcodeBoundaryPrepared = _opcodeBoundaryPrepared,
            StackPullPrepared = _stackPullPrepared,
            LastOpcode = LastOpcode,
            LastOpcodeDisablesIrq = LastOpcodeDisablesIrq,
            LastOpcodeDelaysInterrupt = cpu._lastOpcodeDelaysInterrupt,
            LastOpcodeEnablesIrq = cpu._lastOpcodeEnablesIrq,
            ExecutedCycles = cpu._executedCycles,
            ConsumedViceClock = cpu.ConsumedViceClockThisTick,
            ViceClocks = cpu.ViceClocksThisTick
        };

        /// <summary>
        /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
        /// Resume the saved phase using this machine's own attached bus and devices.
        /// </summary>
        internal void RestoreReplayState(ReplayState state)
        {
            _fetch = state.Fetch;
            _body = state.Body;
            _jsrOperandHigh = state.JsrOperandHigh;
            _address = state.Address;
            _operandOperation = state.OperandOperation;
            _operandRegister = state.OperandRegister;
            _operandValue = state.OperandValue;
            _modifiedValue = state.ModifiedValue;
            _operandLength = state.OperandLength;
            _pointer = state.Pointer;
            _indirectIndex = state.IndirectIndex;
            _indirectBase = state.IndirectBase;
            _indirectPreIndexed = state.IndirectPreIndexed;
            _noopLength = state.NoopLength;
            _jammedOpcode = state.JammedOpcode;
            _lastUnjammedOpcode = state.LastUnjammedOpcode;
            _romTrapResolved = state.RomTrapResolved;
            _heldSensitiveCycle = state.HeldSensitiveCycle;
            _interruptVector = state.InterruptVector;
            _hardwareInterrupt = state.HardwareInterrupt;
            _opcodeBoundaryPrepared = state.OpcodeBoundaryPrepared;
            _stackPullPrepared = state.StackPullPrepared;
            LastOpcode = state.LastOpcode;
            LastOpcodeDisablesIrq = state.LastOpcodeDisablesIrq;
            cpu._lastOpcodeDelaysInterrupt = state.LastOpcodeDelaysInterrupt;
            cpu._lastOpcodeEnablesIrq = state.LastOpcodeEnablesIrq;
            cpu._executedCycles = state.ExecutedCycles;
            cpu.ConsumedViceClockThisTick = state.ConsumedViceClock;
            cpu.ViceClocksThisTick = state.ViceClocks;
        }

        /// <summary>
        /// 2026-11-26, FR-SNP-003 ac-03. A register-only image starts its own opcode fetch.
        /// </summary>
        internal void RestartFromRestoredRegisters()
        {
            JumpTo(cpu.PC, forceRefresh: true);
            ClearExecution();
            ClearOpcodeInfo();
        }

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq.
        /// Reinstate VICE instruction-boundary admission after the register restart.
        /// Pinned 6510core.h defines the opcode and three interrupt marker bits.
        /// </summary>
        /// <param name="opcodeInfo">The saved MAINCPU last_opcode_info word.</param>
        internal void RestoreNativeOpcodeInfo(uint opcodeInfo)
        {
            LastOpcode = unchecked((byte)opcodeInfo);
            cpu._lastOpcodeDelaysInterrupt = (opcodeInfo & (1U << 8)) != 0;
            LastOpcodeDisablesIrq = (opcodeInfo & (1U << 9)) != 0;
            cpu._lastOpcodeEnablesIrq = (opcodeInfo & (1U << 10)) != 0;
        }

        /// <summary>
        /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam. Restore the
        /// serialized latch using the receiver's retained lastop. Pinned
        /// 6510dtvcore.c keeps that byte in static storage across a reset or register import.
        /// </summary>
        internal void RestoreNativeJamLatch(bool jammed) =>
            _jammedOpcode = jammed ? _lastUnjammedOpcode : null;
    }
}
