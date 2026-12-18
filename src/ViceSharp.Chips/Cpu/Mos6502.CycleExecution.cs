using System.Runtime.InteropServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Cpu;

partial class Mos6502
{
    /// <summary>
    /// Optional memory-map predicate supplied by the owning machine to the staged CPU.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Check the effective mapping after fetching a possible ROM trap opcode.
    /// </summary>
    internal Func<ushort, bool>? RomTrapAdmission { get; set; }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Registry dispatch supplied by the owning machine for its ROM trap opcode.
    /// </summary>
    internal Func<Mos6502, uint>? RomTrapHandler { get; set; }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. Distinguish dummy reads and
    /// old-value writes from the ordinary CPU bus transfers.
    /// </summary>
    internal enum BusCycleAccess : byte { Read, Write, DummyRead, DummyWrite }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. A completed CPU bus transfer
    /// with its kind supplied by the execution phase that issued it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct BusCycleTransfer(BusCycleAccess Access, ushort Address, byte Data);

    /// <summary>
    /// Early instruction dispatch for the per-cycle engine migration.
    /// The candidate uses the CPU's registers and its normal bus. It lets
    /// the clock capture the closing operand gate before running the body.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. Follow the
    /// pinned LD, SEI, CLD, TXS and ST/SET_ZERO register and transfer order.
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Schedule the JSR stack
    /// transfers and its delayed high operand with the current-cycle hold.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. Match
    /// the untaken, same-page and crossing relative branch bus sequences.
    /// 2026-11-26, FR-MOS6510-ISA-001 and TR-CYCLE-001 ac-04. Issue the
    /// absolute operands, page correction and subroutine-return reads
    /// on their own clocks, preserving the order of register updates.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02/ac-04 and
    /// TR-CYCLE-001 ac-04. Schedule the pinned NOOP dummy paths,
    /// X/Y register-only updates, and direct and indirect JMP.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Issue the ORA, AND and EOR GET paths, then apply the accumulator
    /// and N/Z changes after the last operand gate.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Apply implied register transfers after the second fetch, with
    /// N/Z updated except for TXS.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Share zero-page and indirect read schedules with LD and CP.
    /// Preserve the load destination and compare flag update timing.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TR-CYCLE-001 ac-02/ac-04.
    /// Apply ST before SET_* addressing cycles. Keep indexed store dummy
    /// reads and final writes distinct, including zero index and wrap.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03 and TR-CYCLE-001 ac-04.
    /// Commit the shared NMOS ADC or SBC result after the final operand gate.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-02/ac-04.
    /// Keep the NMOS old-value dummy write and result write on separate
    /// clocks after the shift, rotate or memory increment/decrement read.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02/ac-03 and TR-CYCLE-001 ac-04.
    /// Run the undocumented combined ALU before the old-byte write.
    /// Indirect Y and absolute Y RMW use the unconditional dummy read.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Apply the single-flag opcodes after the second fetch. BIT updates
    /// N, V and Z after the closing memory operand gate.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-04 and TR-CYCLE-001 ac-02/ac-04.
    /// Schedule stack writes, peeks and pulls on their individual clocks.
    /// Apply RTI status before the address pulls.
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02/ac-03 and TR-CYCLE-001 ac-04.
    /// Bind stable undocumented load, store, and immediate behavior.
    /// LAX exposes X on the data gate while LAS updates after its read.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 and TR-CYCLE-001 ac-04.
    /// Retain the jam opcode across live refetches. Opcode 02 can instead
    /// use a mapped trap outcome without fetching the replacement again.
    /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001, FR-MOS6510-OP-LXA-IMM-001,
    /// FR-MOS6510-OP-SHA-INDY-001, FR-MOS6510-OP-SHA-ABSY-001,
    /// FR-MOS6510-OP-SHS-ABSY-001, FR-MOS6510-OP-SHX-ABSY-001 and
    /// FR-MOS6510-OP-SHY-ABSX-001 ac-rdy. Record ownership loss only on
    /// the operand or provisional read marked by pinned VICE.
    /// 2026-11-26, FR-MOS6510-OP-BPL-REL-001 and FR-MOS6510-OP-BNE-REL-001
    /// ac-hold/ac-delay. Commit the branch PC before its scheduled reads
    /// and keep the same-page delay marker through a held successor fetch.
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-frame/ac-vector and
    /// FR-MOS6510-OP-CLI-IMP-001/FR-MOS6510-OP-SEI-IMP-001 ac-marker.
    /// Schedule the BRK stack and vector accesses and preserve the
    /// interrupt-flag opcode transitions through held reads.
    /// </summary>
    internal sealed partial class CycleExecution(Mos6502 cpu, Action<BusCycleTransfer>? observe = null)
        : IClockedDevice, ICpuCycleStealTarget
    {
        private Action<BusCycleTransfer>? _transferObserver = observe;

        /// <summary>2026-11-26, TEST-VICE-001 ac-04. Observe completed CPU transfers on the running board.</summary>
        internal Action<BusCycleTransfer>? TransferObserver
        {
            get => _transferObserver;
            set => _transferObserver = value;
        }

        internal enum BodyPhase : byte
        {
            None,
            JsrPushHigh,
            JsrPushLow,
            JsrReadHigh,
            JsrJump,
            StackAdvancePc,
            StackPull,
            StackCommitPull,
            RtiPullLow,
            RtiPullHigh,
            RtiResume,
            InterruptDummyFirst,
            InterruptDummySecond,
            InterruptPushHigh,
            InterruptPushLow,
            InterruptPushStatus,
            InterruptVectorSelect,
            InterruptVectorLow,
            InterruptVectorHigh,
            InterruptJump,
            BranchFallthrough,
            BranchCrossPage,
            BranchJump,
            OperandRead,
            OperandWrite,
            ModifyWriteOld,
            ModifyWriteNew,
            // 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
            // Keep the result clock even when a mapped dummy write suppressed the transfer.
            ModifySkipResultWrite,
            CompleteOperand,
            IndirectReadLow,
            IndirectReadHigh,
            IndirectCorrectPage,
            MaskedIndirectProvisional,
            MaskedStoreWrite,
            MaskedStoreCommit,
            NoopRead,
            CompleteNoop,
            IndirectJumpHigh,
            IndirectJumpTarget,
            RtsPullLow,
            RtsPullHigh,
            RtsReadReturnAddress,
            RtsResume,
            // 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold.
            // PC is committed and the first store addressing read still needs a grant.
            StoreAddressPending
        }

        internal enum OperandOperation : byte { Load, LoadAx, LoadStackAx, Compare, Store, Logic, Arithmetic, Modify, BitTest, MaskedStore }
        internal enum OperandRegister : byte { A, X, Y, Ax }

        /// <summary>TR-CYCLE-001/ac-04. Addressing modes used by unmasked stores.</summary>
        private enum StoreMode : byte { None, ZeroPage, ZeroPageX, ZeroPageY, Absolute, AbsoluteX, AbsoluteY, IndirectX, IndirectY }

        private InstructionFetch _fetch = new(cpu.PC);
        private BodyPhase _body;
        private byte _jsrOperandHigh;
        private ushort _address;
        private OperandOperation _operandOperation;
        private OperandRegister _operandRegister;
        private byte _operandValue;
        private byte _modifiedValue;
        private byte _operandLength;
        private byte _pointer;
        private byte _indirectIndex;
        private ushort _indirectBase;
        private bool _indirectPreIndexed;
        private byte _noopLength;
        private byte? _jammedOpcode;
        private byte _lastUnjammedOpcode;
        private bool _romTrapResolved;
        private bool _heldSensitiveCycle;
        private ushort _interruptVector;
        private HardwareInterrupt _hardwareInterrupt;
        private bool _opcodeBoundaryPrepared;
        private bool _stackPullPrepared;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-05.
        /// The clock admits one hardware request at an opcode boundary.
        /// </summary>
        internal enum HardwareInterrupt : byte { None, Irq, Nmi }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02.
        /// Sample combined lines and opcode state before the first attempted read.
        /// </summary>
        internal Func<HardwareInterrupt>? SelectHardwareInterrupt { get; set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02.
        /// Snapshot the mask and transition flags after the instruction commits.
        /// </summary>
        internal (bool Masked, bool Enables, bool Delays) IrqBoundaryFlags =>
            ((cpu.P & 0x04) != 0, cpu.LastOpcodeEnablesIrq, cpu.LastOpcodeDelaysInterrupt);

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-jam-latch.
        /// The CPU is still fetching and idling at a jam until reset.
        /// </summary>
        internal bool IsJammed => _jammedOpcode.HasValue;

        /// <summary>
        /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam. A saved
        /// latch can force a receiving opcode that still executes a body.
        /// </summary>
        private bool DispatchesJamOpcode => _jammedOpcode is byte opcode && IsJamOpcode(opcode);

        /// <summary>
        /// 2026-11-26, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
        /// The prior operation is closed and the next opcode read has yet to begin.
        /// </summary>
        internal bool IsInstructionBoundary => _body == BodyPhase.None && _fetch.IsOpcodePending;

        /// <summary>
        /// 2026-11-27, TR-LIB-001 ac-step-after-vic-dma-hold. Finish one staged
        /// instruction through the supplied machine clock. A bus hold before
        /// opcode fetch leaves the CPU at its starting boundary.
        /// </summary>
        internal void StepInstruction(Action advanceClock)
        {
            if (TryCompleteInstructionForStep())
                return;

            bool started = !IsInstructionBoundary;
            long initialExecutedCycles = cpu.ExecutedCycles;
            do
            {
                advanceClock();
                started |= cpu.ExecutedCycles != initialExecutedCycles;
            }
            while ((!started || !IsInstructionBoundary) && !DispatchesJamOpcode && !TryCompleteInstructionForStep());
        }

        /// <summary>
        /// 2026-11-26, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
        /// Finish register-only work for a host single-step without beginning
        /// the successor's bus cycle. A pending physical access remains clocked.
        /// </summary>
        internal bool TryCompleteInstructionForStep()
        {
            if (_body != BodyPhase.None)
                return CompletePendingBody();
            if (!_fetch.Ready)
                return false;
            if (!ResolveRomTrap())
            {
                if (DispatchesJamOpcode)
                    return false;
                if (!TryCommitFetchedInstruction() && ((_fetch.Opcode & 0x1F) != 0x10 || PrepareBranch()))
                    return false;
            }
            ScheduleFetch();
            return true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action and its siblings.
        /// Host actions returned by the mapped machine policy on the first JAM.
        /// </summary>
        internal enum JamHostAction { Continue, Monitor, ResetCpu, PowerCycle }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action and its siblings.
        /// Select the host action at the fetch boundary. A monitor may edit registers
        /// before returning. The clock owns the board reset and power cycle.
        /// </summary>
        internal Func<Mos6502, JamHostAction>? SelectJamHostAction { get; set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
        /// The machine supplies its current ROM-map trap permission.
        /// </summary>
        internal Func<ushort, bool>? IsRomTrapAllowed { get; set; } = cpu.RomTrapAdmission;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-handled/ac-trap-substitute.
        /// Return all bits set for no matching trap, zero for a handled
        /// trap with state imported, or the three packed original bytes.
        /// </summary>
        internal Func<Mos6502, uint>? HandleRomTrap { get; set; } = cpu.RomTrapHandler;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector. Supply the
        /// current CPU source clock and the pending NMI's source-clock stamp.
        /// </summary>
        internal Func<(long Clock, long? PendingNmiClock)>? ReadNmiTiming { get; set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector.
        /// Acknowledge the pending NMI when its vector replaces the BRK vector.
        /// </summary>
        internal Action? AcknowledgeNmi { get; set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
        /// ac-hold. Record the last completed opcode fetch for VICE's hold rules.
        /// </summary>
        internal byte LastOpcode { get; private set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SEI-IMP-001 ac-marker. A clear-to-set
        /// I transition still permits an eligible interrupt at this boundary.
        /// </summary>
        internal bool LastOpcodeDisablesIrq { get; private set; }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SEI-IMP-001 ac-hold. SEI suppresses
        /// the stolen-clock IRQ correction while leaving NMI correction alone.
        /// </summary>
        internal bool SuppressHeldIrqCredit => LastOpcode == 0x78;

        public DeviceId Id => cpu.Id;
        public string Name => cpu.Name;
        public uint ClockDivisor => cpu.ClockDivisor;
        public ClockPhase Phase => cpu.Phase;

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Reads can wait for
        /// bus ownership. A ready stack or memory write can finish.
        /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-write. The masked store
        /// keeps ownership of its final write clock.
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-hold. The frame pushes
        /// complete while the vector and handler reads can be held.
        /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
        /// Classify a prepared trap replacement according to its actual first access.
        /// </summary>
        public bool CanStealCurrentCycle => _body switch
        {
            BodyPhase.JsrPushHigh or BodyPhase.JsrPushLow or BodyPhase.OperandWrite or
                BodyPhase.ModifyWriteOld or BodyPhase.ModifyWriteNew or BodyPhase.ModifySkipResultWrite or BodyPhase.MaskedStoreWrite or
                BodyPhase.InterruptPushHigh or BodyPhase.InterruptPushLow or BodyPhase.InterruptPushStatus => false,
            BodyPhase.None => !_fetch.Ready || ((!IsJammed || _romTrapResolved) && !IsJamOpcode(_fetch.Opcode) &&
                _fetch.Opcode is not (0x00 or 0x08 or 0x48 or 0x84 or 0x85 or 0x86 or 0x87 or 0x8C or 0x8D or 0x8E or 0x8F)),
            _ => true
        };

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-02. An active DMA interval also
        /// holds the pending JSR high operand without consuming a CPU clock.
        /// </summary>
        public bool CanForceStealCurrentCycle => CanStealCurrentCycle;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-SHA-INDY-001 ac-rdy.
        /// Observe a hold even when the pending CPU read consumes no clock.
        /// </summary>
        public bool NotifyOnStolenCycle => true;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001, FR-MOS6510-OP-LXA-IMM-001
        /// and FR-MOS6510-OP-SHA-INDY-001 ac-rdy/ac-successor. Set the latch
        /// on the VICE-marked read and apply completed instruction state
        /// before a hold on the successor fetch.
        /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay. Prepare
        /// the branch fallthrough or commit its destination before the hold.
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector and
        /// FR-MOS6510-OP-CLI-IMP-001 ac-hold. Prepare the vector, target or
        /// I transition before its held read and apply the raw CLI hold signal.
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-05. Commit
        /// completed register work and sample interrupt admission once.
        /// 2026-11-26, FR-MOS6510-OP-RTI-IMP-001 ac-restore-status/ac-hold.
        /// Prepare SP and any restored status before a stack read can wait.
        /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold and
        /// FR-MOS6510-OP-SAX-INDX-001 ac-store. Commit the ordinary store PC
        /// before its first held address read, including on snapshot replay.
        /// </summary>
        public void OnStolenCycle()
        {
            if (_body == BodyPhase.InterruptVectorSelect)
                SelectInterruptVector();
            else if (_body is BodyPhase.StackPull or BodyPhase.RtiPullLow or BodyPhase.RtiPullHigh or
                BodyPhase.RtsPullLow or BodyPhase.RtsPullHigh)
                PrepareStackPull();
            else if (!CompletePendingBody() && _body == BodyPhase.None && _fetch.Ready)
            {
                if (!PrepareStoreOnHold() &&
                    (TryCommitFetchedInstruction() || ((_fetch.Opcode & 0x1F) == 0x10 && !PrepareBranch())))
                    ScheduleFetch();
            }

            if (_body == BodyPhase.None)
                PrepareOpcodeBoundary();
            if (_body == BodyPhase.MaskedIndirectProvisional ||
                (_body == BodyPhase.None &&
                    ((_fetch.IsFirstOperandPending && _fetch.Opcode is 0x8B or 0xAB) ||
                     (_fetch.Ready && _fetch.Opcode is 0x9B or 0x9C or 0x9E or 0x9F))))
            {
                _heldSensitiveCycle = true;
            }
            if (LastOpcode == 0x58)
                cpu._lastOpcodeEnablesIrq = true;
        }

        /// <summary>
        /// Reset the CPU and restart at the resulting vector.
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 ac-rdy. Discard the previous fetch hold.
        /// </summary>
        public void Reset()
        {
            cpu.Reset();
            JumpTo(cpu.PC, forceRefresh: true);
            ClearExecution();
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action/ac-reset-and-interrupts.
        /// Finish native startup or reset after board reset. Both vector reads happen
        /// at the reset clock, before interrupt disable and the new PC take effect.
        /// </summary>
        internal void ReadResetVector()
        {
            var low = Read(0xFFFC, BusCycleAccess.Read);
            var high = Read(0xFFFD, BusCycleAccess.Read);
            cpu.P |= 0x04;
            JumpTo((ushort)(low | high << 8), forceRefresh: true);
            cpu.ResetInFlightState();
            cpu._bootstrapCycles = 0;
            cpu._executedCycles = 0;
            cpu.ConsumedViceClockThisTick = false;
            cpu.ViceClocksThisTick = 0;
            ClearExecution();
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
        /// Start a clean fetch after restoring the reset vector.
        /// </summary>
        private void ClearExecution()
        {
            ScheduleFetch(publishCompletion: false);
            _jammedOpcode = null;
            _heldSensitiveCycle = false;
            _hardwareInterrupt = HardwareInterrupt.None;
            _stackPullPrepared = false;
            LastOpcode = 0;
            LastOpcodeDisablesIrq = false;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action/ac-trap-admission.
        /// Resolve a fetched $02 before the next bus grant, including without a host
        /// prompt policy. Only the first ordinary JAM selects a host action.
        /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
        /// </summary>
        internal JamHostAction PrepareJamHostAction()
        {
            if (_body != BodyPhase.None || !_fetch.Ready || (!IsJammed && !IsJamOpcode(_fetch.Opcode)))
                return JamHostAction.Continue;

            if (ResolveRomTrap())
            {
                ScheduleFetch();
                return JamHostAction.Continue;
            }
            if (IsJammed || !IsJamOpcode(_fetch.Opcode) || SelectJamHostAction is not { } select)
                return JamHostAction.Continue;

            _jammedOpcode = _fetch.Opcode;
            var action = select(cpu);
            if (action == JamHostAction.Monitor)
            {
                JumpTo(cpu.PC, forceRefresh: true);
                ScheduleFetch();
            }
            return action;
        }

        /// <summary>
        /// Run pending register work and advance the current bus phase by one clock.
        /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
        /// An RMW result suppressed by a bus modifier still consumes its clock.
        /// </summary>
        public void Tick()
        {
            if (_body != BodyPhase.None)
            {
                StepBody();
            }
            else if (_fetch.Ready)
            {
                var usedClock = Dispatch();
                if (_body == BodyPhase.None)
                    ScheduleFetch();
                if (!usedClock)
                    StepFetch();
            }
            else
            {
                StepFetch();
            }

            cpu._executedCycles++;
            cpu.ConsumedViceClockThisTick = true;
            cpu.ViceClocksThisTick = 1;
        }

        // Return true when the instruction body itself uses this clock.
        /// <remarks>2026-12-12, TR-CYCLE-001: One granted CPU body clock selects exactly one pinned 6510core.c address/operation path for the 256-byte inventory, including saved JAM, ROM-trap substitutes and the first physical access. This is the complete timing decoder, not an ordinary long helper.</remarks>
        [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "2026-12-12, TR-CYCLE-001: One granted CPU body clock selects exactly one pinned 6510core.c address/operation path for the 256-byte inventory, including saved JAM, ROM-trap substitutes and the first physical access. This is the complete timing decoder, not an ordinary long helper.")]
        private bool Dispatch()
        {
            if (ResolveRomTrap())
                return false;

            if (TryCommitFetchedInstruction())
                return false;

            if (_fetch.Opcode is >= 0x81 and <= 0x9D && BeginOrdinaryStore())
                return true;

            switch (_fetch.Opcode)
            {
                case 0x00:
                    BeginSoftwareInterrupt();
                    return true;
                case 0x02 or 0x12 or 0x22 or 0x32 or 0x42 or 0x52 or 0x62 or 0x72 or 0x92 or 0xB2 or 0xD2 or 0xF2:
                    _jammedOpcode = _fetch.Opcode;
                    return true;
                case 0x03 or 0x23 or 0x43 or 0x63 or 0xC3 or 0xE3:
                    return BeginIndirect(OperandOperation.Modify, OperandRegister.A, preIndex: true);
                case 0x07 or 0x27 or 0x47 or 0x67 or 0xC7 or 0xE7:
                    return BeginZeroPage(OperandOperation.Modify, OperandRegister.A);
                case 0x0F or 0x2F or 0x4F or 0x6F or 0xCF or 0xEF:
                    return BeginAbsolute(OperandOperation.Modify, OperandRegister.A);
                case 0x13 or 0x33 or 0x53 or 0x73 or 0xD3 or 0xF3:
                    return BeginIndirect(OperandOperation.Modify, OperandRegister.A, preIndex: false);
                case 0x17 or 0x37 or 0x57 or 0x77 or 0xD7 or 0xF7:
                    return BeginZeroPage(OperandOperation.Modify, OperandRegister.A, cpu.X);
                case 0x1B or 0x3B or 0x5B or 0x7B or 0xDB or 0xFB:
                    return BeginAbsolute(OperandOperation.Modify, OperandRegister.A, cpu.Y);
                case 0x1F or 0x3F or 0x5F or 0x7F or 0xDF or 0xFF:
                    return BeginAbsolute(OperandOperation.Modify, OperandRegister.A, cpu.X);
                case 0x06 or 0x26 or 0x46 or 0x66 or 0xC6 or 0xE6:
                    return BeginZeroPage(OperandOperation.Modify, OperandRegister.A);
                case 0x16 or 0x36 or 0x56 or 0x76 or 0xD6 or 0xF6:
                    return BeginZeroPage(OperandOperation.Modify, OperandRegister.A, cpu.X);
                case 0x0E or 0x2E or 0x4E or 0x6E or 0xCE or 0xEE:
                    return BeginAbsolute(OperandOperation.Modify, OperandRegister.A);
                case 0x1E or 0x3E or 0x5E or 0x7E or 0xDE or 0xFE:
                    return BeginAbsolute(OperandOperation.Modify, OperandRegister.A, cpu.X);
                case 0x01 or 0x05 or 0x0D or 0x11 or 0x15 or 0x19 or 0x1D or
                     0x21 or 0x25 or 0x2D or 0x31 or 0x35 or 0x39 or 0x3D or
                     0x41 or 0x45 or 0x4D or 0x51 or 0x55 or 0x59 or 0x5D:
                    return BeginAccumulatorRead(OperandOperation.Logic);
                case 0x61 or 0x65 or 0x6D or 0x71 or 0x75 or 0x79 or 0x7D or
                     0xE1 or 0xE5 or 0xED or 0xF1 or 0xF5 or 0xF9 or 0xFD:
                    return BeginAccumulatorRead(OperandOperation.Arithmetic);
                case 0x24: return BeginZeroPage(OperandOperation.BitTest, OperandRegister.A);
                case 0x2C: return BeginAbsolute(OperandOperation.BitTest, OperandRegister.A);
                case 0x04 or 0x44 or 0x64:
                    return BeginNoopRead(_fetch.Low, 2);
                case 0x14 or 0x34 or 0x54 or 0x74 or 0xD4 or 0xF4:
                    return BeginNoopRead(unchecked((byte)(_fetch.Low + cpu.X)), 2, _fetch.Low);
                case 0x0C:
                    return BeginNoopRead(AbsoluteAddress, 3);
                case 0x1C or 0x3C or 0x5C or 0x7C or 0xDC or 0xFC:
                    var target = unchecked((ushort)(AbsoluteAddress + cpu.X));
                    return BeginNoopRead(target, 3, CrossesPage(AbsoluteAddress, target)
                        ? UncorrectedAddress(AbsoluteAddress, target) : null);
                case 0x6C: // JMP (abs)
                    _address = AbsoluteAddress;
                    _operandValue = Read(_address, BusCycleAccess.Read);
                    _body = BodyPhase.IndirectJumpHigh;
                    return true;
                case 0x93: return BeginIndirect(OperandOperation.MaskedStore, OperandRegister.Ax, preIndex: false);
                case 0x9B or 0x9C or 0x9E or 0x9F:
                    BeginMaskedAbsolute();
                    return true;
                case 0xA1: return BeginIndirect(OperandOperation.Load, OperandRegister.A, preIndex: true);
                case 0xA3: return BeginIndirect(OperandOperation.LoadAx, OperandRegister.X, preIndex: true);
                case 0xA4: return BeginZeroPage(OperandOperation.Load, OperandRegister.Y);
                case 0xA5: return BeginZeroPage(OperandOperation.Load, OperandRegister.A);
                case 0xA6: return BeginZeroPage(OperandOperation.Load, OperandRegister.X);
                case 0xA7: return BeginZeroPage(OperandOperation.LoadAx, OperandRegister.X);
                case 0xAC: return BeginAbsolute(OperandOperation.Load, OperandRegister.Y);
                case 0xAD: return BeginAbsolute(OperandOperation.Load, OperandRegister.A);
                case 0xAE: return BeginAbsolute(OperandOperation.Load, OperandRegister.X);
                case 0xAF: return BeginAbsolute(OperandOperation.LoadAx, OperandRegister.X);
                case 0xB1: return BeginIndirect(OperandOperation.Load, OperandRegister.A, preIndex: false);
                case 0xB3: return BeginIndirect(OperandOperation.LoadAx, OperandRegister.X, preIndex: false);
                case 0xB4: return BeginZeroPage(OperandOperation.Load, OperandRegister.Y, cpu.X);
                case 0xB5: return BeginZeroPage(OperandOperation.Load, OperandRegister.A, cpu.X);
                case 0xB6: return BeginZeroPage(OperandOperation.Load, OperandRegister.X, cpu.Y);
                case 0xB7: return BeginZeroPage(OperandOperation.LoadAx, OperandRegister.X, cpu.Y);
                case 0xB9: return BeginAbsolute(OperandOperation.Load, OperandRegister.A, cpu.Y);
                case 0xBB: return BeginAbsolute(OperandOperation.LoadStackAx, OperandRegister.A, cpu.Y);
                case 0xBC: return BeginAbsolute(OperandOperation.Load, OperandRegister.Y, cpu.X);
                case 0xBD: return BeginAbsolute(OperandOperation.Load, OperandRegister.A, cpu.X);
                case 0xBE: return BeginAbsolute(OperandOperation.Load, OperandRegister.X, cpu.Y);
                case 0xBF: return BeginAbsolute(OperandOperation.LoadAx, OperandRegister.X, cpu.Y);
                case 0xC1: return BeginIndirect(OperandOperation.Compare, OperandRegister.A, preIndex: true);
                case 0xC4: return BeginZeroPage(OperandOperation.Compare, OperandRegister.Y);
                case 0xC5: return BeginZeroPage(OperandOperation.Compare, OperandRegister.A);
                case 0xCC: return BeginAbsolute(OperandOperation.Compare, OperandRegister.Y);
                case 0xCD: return BeginAbsolute(OperandOperation.Compare, OperandRegister.A);
                case 0xD1: return BeginIndirect(OperandOperation.Compare, OperandRegister.A, preIndex: false);
                case 0xD5: return BeginZeroPage(OperandOperation.Compare, OperandRegister.A, cpu.X);
                case 0xD9: return BeginAbsolute(OperandOperation.Compare, OperandRegister.A, cpu.Y);
                case 0xDD: return BeginAbsolute(OperandOperation.Compare, OperandRegister.A, cpu.X);
                case 0xE4: return BeginZeroPage(OperandOperation.Compare, OperandRegister.X);
                case 0xEC: return BeginAbsolute(OperandOperation.Compare, OperandRegister.X);
                case 0x08 or 0x48: // PHP, PHA
                    Push(_fetch.Opcode == 0x08 ? (byte)(cpu.P | 0x30) : cpu.A);
                    _body = BodyPhase.StackAdvancePc;
                    return true;
                case 0x28 or 0x40 or 0x68: // PLP, RTI, PLA
                    return BeginStackPeek(BodyPhase.StackPull);
                case 0x20: // JSR abs
                    return BeginStackPeek(BodyPhase.JsrPushHigh);
                case 0x60: // RTS
                    return BeginStackPeek(BodyPhase.RtsPullLow);
                case 0x10 or 0x30 or 0x50 or 0x70 or 0x90 or 0xB0 or 0xD0 or 0xF0:
                    if (!PrepareBranch())
                        break;
                    ReadBranchFallthrough();
                    return true;
                default:
                    throw new NotSupportedException($"The staged cycle engine cannot dispatch opcode ${_fetch.Opcode:X2}.");
            }

            return false;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
        /// Apply all body work that consumes no bus clock before interrupt
        /// admission and before any hold on the successor read.
        /// </summary>
        /// <remarks>2026-12-12, FR-MOS6510-INTERRUPT-001: This complete zero-clock opcode commit dispatch precedes interrupt admission and successor-read arbitration. The pinned-source CLI/SEI/PLP status publication contract and all aliases are intentionally retained as one ordered boundary.</remarks>
        [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "2026-12-12, FR-MOS6510-INTERRUPT-001: This complete zero-clock opcode commit dispatch precedes interrupt admission and successor-read arbitration. The pinned-source CLI/SEI/PLP status publication contract and all aliases are intentionally retained as one ordered boundary.")]
        private bool TryCommitFetchedInstruction()
        {
            switch (_fetch.Opcode)
            {
                case 0x0B or 0x2B or 0x4B or 0x6B or 0xCB:
                    ApplyUndocumentedImmediate(_fetch.Low);
                    AdvancePc(2);
                    break;
                case 0x0A or 0x2A or 0x4A or 0x6A:
                    cpu.A = ApplyReadModifyWrite(cpu.A);
                    AdvancePc(1);
                    break;
                case 0x09 or 0x29 or 0x49:
                    ApplyLogic(_fetch.Low);
                    AdvancePc(2);
                    break;
                case 0x69 or 0xE9 or 0xEB:
                    ApplyArithmetic(_fetch.Low);
                    AdvancePc(2);
                    break;
                case 0xA0 or 0xA2 or 0xA9:
                    SetRegister(_fetch.Opcode switch
                    {
                        0xA0 => OperandRegister.Y,
                        0xA2 => OperandRegister.X,
                        _ => OperandRegister.A
                    }, _fetch.Low);
                    cpu.UpdateNZ(_fetch.Low);
                    AdvancePc(2);
                    break;
                case 0xC0 or 0xC9 or 0xE0:
                    var compared = _fetch.Opcode switch
                    {
                        0xC0 => cpu.Y,
                        0xE0 => cpu.X,
                        _ => cpu.A
                    };
                    cpu.CompareValue(compared, _fetch.Low);
                    AdvancePc(2);
                    break;
                case 0x58 or 0x78:
                    CompleteIrqFlagOpcode();
                    break;
                case 0x18 or 0x38 or 0xB8 or 0xD8 or 0xF8:
                case 0x88 or 0xCA or 0xC8 or 0xE8:
                case 0x8A or 0x98 or 0x9A or 0xA8 or 0xAA or 0xBA:
                    cpu.ExecuteOpcode(_fetch.Opcode);
                    AdvancePc(1);
                    break;
                case 0x1A or 0x3A or 0x5A or 0x7A or 0xDA or 0xEA or 0xFA:
                    AdvancePc(1);
                    break;
                case 0x80 or 0x82 or 0x89 or 0xC2 or 0xE2:
                    AdvancePc(2);
                    break;
                case 0x4C:
                    CompleteJump(AbsoluteAddress);
                    break;
                case 0x8B or 0xAB:
                    CompleteHeldImmediate();
                    break;
                default:
                    return false;
            }
            return true;
        }

        // The low-nibble-2 lane is JAM except for LDX immediate and three NOPs.
        private static bool IsJamOpcode(byte opcode) =>
            (opcode & 0x0F) == 2 && opcode is not (0x82 or 0xA2 or 0xC2 or 0xE2);

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission/ac-trap-handled/ac-trap-substitute.
        /// Select a saved JAM and resolve a fetched trap once, before BA or at dispatch.
        /// True means the handler supplied a resume PC and consumed the instruction.
        /// </summary>
        private bool ResolveRomTrap()
        {
            if (_romTrapResolved)
                return false;
            if (_jammedOpcode is byte jammed)
            {
                _fetch.ReplaceCompletedOpcode(jammed);
                // A saved latch can force an ordinary opcode. Mark the
                // replacement so bus ownership reflects its actual first access.
                if (!IsJamOpcode(jammed))
                {
                    _romTrapResolved = true;
                    return false;
                }
            }
            if (_fetch.Opcode != 0x02)
                return false;

            _romTrapResolved = true;
            while (_fetch.Opcode == 0x02 && IsRomTrapAllowed?.Invoke(cpu.PC) == true)
            {
                var trap = HandleRomTrap?.Invoke(cpu) ?? uint.MaxValue;
                if (trap == uint.MaxValue)
                    break;
                JumpTo(cpu.PC, forceRefresh: true);
                if (trap == 0)
                    return true;
                _fetch.ReplaceCompletedOpcode(trap);
            }
            return false;
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Carry out the current
        /// instruction bus phase. Targets and deferred flags take effect
        /// after the final body transfer and before the next opcode access.
        /// </summary>
        /// <remarks>2026-12-12, TR-CYCLE-001: The BodyPhase switch is the single-clock ordered bus observer boundary: dummy/read/write kind, JSR late high operand, RMW suppression, interrupt stack/vector and branch correction must be auditable together against pinned VICE CLK_INC phases.</remarks>
        [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "2026-12-12, TR-CYCLE-001: The BodyPhase switch is the single-clock ordered bus observer boundary: dummy/read/write kind, JSR late high operand, RMW suppression, interrupt stack/vector and branch correction must be auditable together against pinned VICE CLK_INC phases.")]
        private void StepBody()
        {
            if (CompletePendingBody())
            {
                StepFetch();
                return;
            }

            switch (_body)
            {
                case BodyPhase.JsrPushHigh:
                    AdvancePc(2);
                    Push((byte)(cpu.PC >> 8));
                    _body = BodyPhase.JsrPushLow;
                    break;
                case BodyPhase.JsrPushLow:
                    Push((byte)cpu.PC);
                    _body = BodyPhase.JsrReadHigh;
                    break;
                case BodyPhase.JsrReadHigh:
                    _jsrOperandHigh = Read(cpu.PC, BusCycleAccess.Read);
                    _body = BodyPhase.JsrJump;
                    break;
                case BodyPhase.StackPull:
                    _operandValue = PullStack();
                    if (_fetch.Opcode == 0x68)
                        cpu.A = _operandValue;
                    _body = _fetch.Opcode == 0x40 ? BodyPhase.RtiPullLow : BodyPhase.StackCommitPull;
                    break;
                case BodyPhase.RtiPullLow:
                    _address = PullStack();
                    _body = BodyPhase.RtiPullHigh;
                    break;
                case BodyPhase.RtiPullHigh:
                    _address |= (ushort)(PullStack() << 8);
                    _body = BodyPhase.RtiResume;
                    break;
                case BodyPhase.InterruptDummyFirst:
                    Read(cpu.PC, BusCycleAccess.DummyRead);
                    _body = BodyPhase.InterruptDummySecond;
                    break;
                case BodyPhase.InterruptDummySecond:
                    Read(cpu.PC, BusCycleAccess.DummyRead);
                    _body = BodyPhase.InterruptPushHigh;
                    break;
                case BodyPhase.InterruptPushHigh:
                    cpu.P &= 0xEF;
                    Push((byte)(cpu.PC >> 8));
                    _body = BodyPhase.InterruptPushLow;
                    break;
                case BodyPhase.InterruptPushLow:
                    Push((byte)cpu.PC);
                    _body = BodyPhase.InterruptPushStatus;
                    break;
                case BodyPhase.InterruptPushStatus:
                    Push((byte)(cpu.P | 0x20));
                    _body = BodyPhase.InterruptVectorSelect;
                    break;
                case BodyPhase.InterruptVectorSelect:
                    SelectInterruptVector();
                    ReadInterruptVectorLow();
                    break;
                case BodyPhase.InterruptVectorLow:
                    ReadInterruptVectorLow();
                    break;
                case BodyPhase.InterruptVectorHigh:
                    _address |= (ushort)(Read((ushort)(_interruptVector + 1), BusCycleAccess.Read) << 8);
                    _body = BodyPhase.InterruptJump;
                    break;
                case BodyPhase.BranchFallthrough:
                    ReadBranchFallthrough();
                    break;
                case BodyPhase.BranchCrossPage:
                    Read((ushort)((cpu.PC & 0xFF00) | (_address & 0xFF)), BusCycleAccess.DummyRead);
                    _body = BodyPhase.BranchJump;
                    break;
                case BodyPhase.StoreAddressPending:
                    Dispatch();
                    break;
                case BodyPhase.OperandRead:
                    ReadOperand();
                    break;
                case BodyPhase.OperandWrite:
                    FinishBodyWrite(ReadRegister(_operandRegister));
                    break;
                case BodyPhase.ModifyWriteOld:
                    _modifiedValue = ApplyReadModifyWrite(_operandValue);
                    AdvancePc(_operandLength);
                    _body = Write(_address, _operandValue, BusCycleAccess.DummyWrite) == CpuWriteEffect.SuppressRmwResult
                        ? BodyPhase.ModifySkipResultWrite
                        : BodyPhase.ModifyWriteNew;
                    break;
                case BodyPhase.ModifyWriteNew:
                    FinishBodyWrite(_modifiedValue);
                    break;
                case BodyPhase.ModifySkipResultWrite:
                    ScheduleFetch();
                    break;
                case BodyPhase.IndirectReadLow:
                    ReadIndirectLow();
                    break;
                case BodyPhase.IndirectReadHigh:
                    ReadIndirectHigh();
                    break;
                case BodyPhase.IndirectCorrectPage:
                    Read(UncorrectedAddress(_indirectBase, _address), BusCycleAccess.DummyRead);
                    _body = OperandBodyPhase;
                    break;
                case BodyPhase.MaskedIndirectProvisional:
                    ReadMaskedProvisional(BusCycleAccess.Read);
                    break;
                case BodyPhase.MaskedStoreWrite:
                    WriteMaskedValue();
                    break;
                case BodyPhase.NoopRead:
                    ReadNoopOperand();
                    break;
                case BodyPhase.IndirectJumpHigh:
                    var highAddress = (ushort)((_address & 0xFF00) | ((_address + 1) & 0x00FF));
                    _address = (ushort)(_operandValue | (Read(highAddress, BusCycleAccess.Read) << 8));
                    _body = BodyPhase.IndirectJumpTarget;
                    break;
                case BodyPhase.RtsPullLow:
                    _address = PullStack();
                    _body = BodyPhase.RtsPullHigh;
                    break;
                case BodyPhase.RtsPullHigh:
                    _address |= (ushort)(PullStack() << 8);
                    _body = BodyPhase.RtsReadReturnAddress;
                    break;
                case BodyPhase.RtsReadReturnAddress:
                    Read(_address, BusCycleAccess.Read);
                    _body = BodyPhase.RtsResume;
                    break;
            }
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-05 and TR-CYCLE-001 ac-04.
        /// Apply completed body work before the opcode interrupt sample and
        /// before arbitration on the scheduled fetch.
        /// 2026-11-26, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
        /// Record the change in I when PLP commits its restored status.
        /// </summary>
        private bool CompletePendingBody()
        {
            switch (_body)
            {
                case BodyPhase.JsrJump:
                    var source = unchecked((ushort)(cpu.PC - 2));
                    var returnPc = unchecked((ushort)(cpu.PC + 1));
                    JumpTo((ushort)(_fetch.Low | (_jsrOperandHigh << 8)));
                    cpu.PublishControlTransfer(source, cpu.PC, returnPc, 0x20);
                    break;
                case BodyPhase.StackAdvancePc:
                    AdvancePc(1);
                    break;
                case BodyPhase.StackCommitPull:
                    if (_fetch.Opcode == 0x68)
                        cpu.UpdateNZ(cpu.A);
                    else
                        CommitPulledStatus();
                    AdvancePc(1);
                    break;
                case BodyPhase.RtiResume:
                    JumpTo(_address);
                    break;
                case BodyPhase.InterruptJump:
                    CompleteInterruptFrame();
                    return true;
                case BodyPhase.BranchJump:
                    CompleteBranch();
                    break;
                case BodyPhase.CompleteOperand:
                    CompleteOperand();
                    break;
                case BodyPhase.MaskedStoreCommit:
                    CompleteMaskedStoreState();
                    break;
                case BodyPhase.CompleteNoop:
                    AdvancePc(_noopLength);
                    break;
                case BodyPhase.IndirectJumpTarget:
                    CompleteJump(_address);
                    break;
                case BodyPhase.RtsResume:
                    JumpTo(unchecked((ushort)(_address + 1)));
                    break;
                default:
                    return false;
            }
            ScheduleFetch();
            return true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
        /// Compare the incoming I bit with the pulled bit before replacing P.
        /// </summary>
        private void CommitPulledStatus()
        {
            var wasMasked = (cpu.P & 4) != 0;
            var nowMasked = (_operandValue & 4) != 0;
            cpu._lastOpcodeEnablesIrq = wasMasked && !nowMasked;
            LastOpcodeDisablesIrq = !wasMasked && nowMasked;
            cpu.P = (byte)(_operandValue | 0x20);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
        /// 2026-11-26, FR-MOS6510-OP-BPL-REL-001 ac-condition/ac-target/ac-hold.
        /// Advance to the fallthrough before testing the flag. A taken
        /// branch computes the target before arbitration on the dummy read.
        /// </summary>
        private bool PrepareBranch()
        {
            AdvancePc(2);
            if (!cpu.IsBranchTaken(_fetch.Opcode))
                return false;

            _address = unchecked((ushort)(cpu.PC + (sbyte)_fetch.Low));
            _body = BodyPhase.BranchFallthrough;
            return true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BPL-REL-001 ac-target/ac-page.
        /// Read the fallthrough and schedule the old page correction on a crossing.
        /// </summary>
        private void ReadBranchFallthrough()
        {
            Read(cpu.PC, BusCycleAccess.DummyRead);
            _body = CrossesPage(cpu.PC, _address) ? BodyPhase.BranchCrossPage : BodyPhase.BranchJump;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-delay/ac-successor.
        /// Set the same-page interrupt marker before changing to the target PC.
        /// </summary>
        private void CompleteBranch()
        {
            cpu._lastOpcodeDelaysInterrupt = !CrossesPage(cpu.PC, _address);
            JumpTo(_address);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-frame.
        /// Set the BRK return PC and break flag before starting the frame.
        /// </summary>
        private void BeginSoftwareInterrupt()
        {
            _hardwareInterrupt = HardwareInterrupt.None;
            AdvancePc(2);
            cpu.P |= 0x10;
            Push((byte)(cpu.PC >> 8));
            _body = BodyPhase.InterruptPushLow;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector/ac-hold.
        /// Select and acknowledge an eligible NMI before testing bus
        /// ownership on the low vector read. Commit I at this boundary.
        /// </summary>
        private void SelectInterruptVector()
        {
            if (_hardwareInterrupt == HardwareInterrupt.Nmi)
            {
                _interruptVector = 0xFFFA;
                _body = BodyPhase.InterruptVectorLow;
                return;
            }

            _interruptVector = 0xFFFE;
            if (ReadNmiTiming?.Invoke() is { PendingNmiClock: long edge } sample && sample.Clock - edge >= 2)
            {
                _interruptVector = 0xFFFA;
                AcknowledgeNmi?.Invoke();
            }
            cpu.P |= 0x04;
            _body = BodyPhase.InterruptVectorLow;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-02/ac-05.
        /// Ordinary NMI sets I after the final vector access. A hardware
        /// frame enters its handler inside the already sampled opcode boundary.
        /// </summary>
        private void CompleteInterruptFrame()
        {
            cpu.P |= 0x04;
            JumpTo(_address);
            ScheduleFetch();
            if (_hardwareInterrupt != HardwareInterrupt.None)
            {
                ClearOpcodeInfo();
                LastOpcode = 0;
                _opcodeBoundaryPrepared = true;
                _hardwareInterrupt = HardwareInterrupt.None;
            }
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector.
        /// Read the selected low byte and retain the vector for the high read.
        /// </summary>
        private void ReadInterruptVectorLow()
        {
            _address = Read(_interruptVector, BusCycleAccess.Read);
            _body = BodyPhase.InterruptVectorHigh;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
        /// ac-marker/ac-successor. Consume the CLI hold signal or record
        /// an I transition before the next opcode fetch.
        /// </summary>
        private void CompleteIrqFlagOpcode()
        {
            var wasMasked = (cpu.P & 0x04) != 0;
            if (_fetch.Opcode == 0x58)
            {
                cpu._lastOpcodeEnablesIrq = wasMasked && !cpu._lastOpcodeEnablesIrq;
                cpu.P &= 0xFB;
            }
            else
            {
                LastOpcodeDisablesIrq = !wasMasked;
                cpu.P |= 0x04;
            }
            AdvancePc(1);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-02/ac-03 and TR-CYCLE-001 ac-04.
        /// VICE reads the uncorrected page on a crossing indexed read
        /// or any indexed store or RMW. A store advances PC before its
        /// first body access. Reads and RMW advance PC after the data read.
        /// </summary>
        private bool BeginAbsolute(OperandOperation operation, OperandRegister register, byte? index = null)
        {
            var baseAddress = AbsoluteAddress;
            _address = unchecked((ushort)(baseAddress + index.GetValueOrDefault()));
            _operandOperation = operation;
            _operandRegister = register;
            _operandLength = 3;
            var isStore = operation == OperandOperation.Store;
            if (isStore)
                AdvanceOrdinaryStorePc(3);

            if (index.HasValue && (isStore || operation == OperandOperation.Modify || CrossesPage(baseAddress, _address)))
            {
                Read(UncorrectedAddress(baseAddress, _address), BusCycleAccess.DummyRead);
                _body = OperandBodyPhase;
            }
            else if (isStore)
            {
                Write(_address, ReadRegister(register));
            }
            else
            {
                ReadOperand();
            }
            return true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TR-CYCLE-001 ac-04.
        /// Start the addressing body after the pinned instruction fetch.
        /// Zero-page indexing wraps before the ordinary read. Indirect X
        /// pre-indexes the pointer, while indirect Y post-indexes its value.
        /// </summary>
        private bool BeginAccumulatorRead(OperandOperation operation) =>
            (_fetch.Opcode & 0x1F) switch
            {
                0x01 => BeginIndirect(operation, OperandRegister.A, preIndex: true),
                0x05 => BeginZeroPage(operation, OperandRegister.A),
                0x0D => BeginAbsolute(operation, OperandRegister.A),
                0x11 => BeginIndirect(operation, OperandRegister.A, preIndex: false),
                0x15 => BeginZeroPage(operation, OperandRegister.A, cpu.X),
                0x19 => BeginAbsolute(operation, OperandRegister.A, cpu.Y),
                0x1D => BeginAbsolute(operation, OperandRegister.A, cpu.X),
                _ => throw new InvalidOperationException("Invalid accumulator addressing mode.")
            };

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. GET_ZERO and SET_ZERO use
        /// the fetched operand directly. Indexing consumes a dummy read
        /// before the wrapped target access.
        /// </summary>
        private bool BeginZeroPage(OperandOperation operation, OperandRegister register, byte? index = null)
        {
            _operandOperation = operation;
            _operandRegister = register;
            _operandLength = 2;
            _address = unchecked((byte)(_fetch.Low + index.GetValueOrDefault()));
            var isStore = operation == OperandOperation.Store;
            if (isStore)
                AdvanceOrdinaryStorePc(2);
            if (index.HasValue)
            {
                Read(_fetch.Low, BusCycleAccess.DummyRead);
                _body = OperandBodyPhase;
            }
            else if (isStore)
            {
                Write(_address, ReadRegister(register));
            }
            else
            {
                ReadOperand();
            }
            return true;
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. Indirect X first dummy-reads
        /// the unindexed pointer. Indirect Y first reads the pointer low
        /// byte. Conventional stores advance PC before either addressing path.
        /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-pointer/ac-successor.
        /// SHA shares pointer fetches and defers PC until its write has closed.
        /// </summary>
        private bool BeginIndirect(OperandOperation operation, OperandRegister register, bool preIndex)
        {
            _operandOperation = operation;
            _operandRegister = register;
            _operandLength = 2;
            _pointer = _fetch.Low;
            _indirectPreIndexed = preIndex;
            if (operation == OperandOperation.Store)
                AdvanceOrdinaryStorePc(2);
            if (preIndex)
            {
                Read(_pointer, BusCycleAccess.DummyRead);
                _pointer = unchecked((byte)(_pointer + cpu.X));
                _indirectIndex = 0;
                _body = BodyPhase.IndirectReadLow;
            }
            else
            {
                _indirectIndex = cpu.Y;
                ReadIndirectLow();
            }
            return true;
        }

        /// <summary>TR-CYCLE-001/ac-04. Decode the shared addressing and source register for ordinary store dispatch and held reads.</summary>
        private (StoreMode Mode, OperandRegister Register) DecodeOrdinaryStore() => _fetch.Opcode switch
        {
            0x81 => (StoreMode.IndirectX, OperandRegister.A),
            0x83 => (StoreMode.IndirectX, OperandRegister.Ax),
            0x84 => (StoreMode.ZeroPage, OperandRegister.Y),
            0x85 => (StoreMode.ZeroPage, OperandRegister.A),
            0x86 => (StoreMode.ZeroPage, OperandRegister.X),
            0x87 => (StoreMode.ZeroPage, OperandRegister.Ax),
            0x8C => (StoreMode.Absolute, OperandRegister.Y),
            0x8D => (StoreMode.Absolute, OperandRegister.A),
            0x8E => (StoreMode.Absolute, OperandRegister.X),
            0x8F => (StoreMode.Absolute, OperandRegister.Ax),
            0x91 => (StoreMode.IndirectY, OperandRegister.A),
            0x94 => (StoreMode.ZeroPageX, OperandRegister.Y),
            0x95 => (StoreMode.ZeroPageX, OperandRegister.A),
            0x96 => (StoreMode.ZeroPageY, OperandRegister.X),
            0x97 => (StoreMode.ZeroPageY, OperandRegister.Ax),
            0x99 => (StoreMode.AbsoluteY, OperandRegister.A),
            0x9D => (StoreMode.AbsoluteX, OperandRegister.A),
            _ => default
        };

        /// <summary>TR-CYCLE-001/ac-04. Start the decoded store's existing addressing sequence.</summary>
        private bool BeginOrdinaryStore()
        {
            var (mode, register) = DecodeOrdinaryStore();
            const OperandOperation store = OperandOperation.Store;
            return mode switch
            {
                StoreMode.ZeroPage => BeginZeroPage(store, register),
                StoreMode.ZeroPageX => BeginZeroPage(store, register, cpu.X),
                StoreMode.ZeroPageY => BeginZeroPage(store, register, cpu.Y),
                StoreMode.Absolute => BeginAbsolute(store, register),
                StoreMode.AbsoluteX => BeginAbsolute(store, register, cpu.X),
                StoreMode.AbsoluteY => BeginAbsolute(store, register, cpu.Y),
                StoreMode.IndirectX => BeginIndirect(store, register, preIndex: true),
                StoreMode.IndirectY => BeginIndirect(store, register, preIndex: false),
                _ => false
            };
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold,
        /// FR-MOS6510-OP-STA-ABSX-001 ac-pc/ac-bus-hold and
        /// FR-MOS6510-OP-SAX-INDX-001 ac-store. ST advances PC before the
        /// first addressing read, which may be held. Direct stores use a
        /// write as their first body clock and cannot reach this path.
        /// </summary>
        private bool PrepareStoreOnHold()
        {
            var length = DecodeOrdinaryStore().Mode switch
            {
                StoreMode.IndirectX or StoreMode.IndirectY or StoreMode.ZeroPageX or StoreMode.ZeroPageY => 2,
                StoreMode.AbsoluteX or StoreMode.AbsoluteY => 3,
                _ => 0
            };
            if (length == 0)
                return false;
            AdvancePc(length);
            _body = BodyPhase.StoreAddressPending;
            return true;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold.
        /// Advance once as the ordinary store body starts, or consume
        /// the prepared state when its first held read is granted.
        /// </summary>
        private void AdvanceOrdinaryStorePc(int length)
        {
            if (_body == BodyPhase.StoreAddressPending)
                _body = BodyPhase.None;
            else
                AdvancePc(length);
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. The pointer low byte is
        /// captured on a separate clock before the zero-page high byte.
        /// </summary>
        private void ReadIndirectLow()
        {
            _indirectBase = Read(_pointer, BusCycleAccess.Read);
            _body = BodyPhase.IndirectReadHigh;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TR-CYCLE-001 ac-04.
        /// Wrap the high pointer read within zero page. A post-indexed
        /// read consumes a corrective dummy read when it crosses the
        /// page. A post-indexed store or RMW always consumes that dummy read.
        /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-provisional.
        /// SHA uses an ordinary marked read on the provisional address.
        /// </summary>
        private void ReadIndirectHigh()
        {
            var highPointer = unchecked((byte)(_pointer + 1));
            _indirectBase |= (ushort)(Read(highPointer, BusCycleAccess.Read) << 8);
            _address = unchecked((ushort)(_indirectBase + _indirectIndex));
            if (_operandOperation == OperandOperation.MaskedStore)
            {
                _body = BodyPhase.MaskedIndirectProvisional;
                return;
            }
            var mustReadProvisionalAddress = !_indirectPreIndexed &&
                (_operandOperation is OperandOperation.Store or OperandOperation.Modify ||
                    CrossesPage(_indirectBase, _address));
            _body = mustReadProvisionalAddress ? BodyPhase.IndirectCorrectPage : OperandBodyPhase;
        }

        private BodyPhase OperandBodyPhase =>
            _operandOperation == OperandOperation.Store ? BodyPhase.OperandWrite : BodyPhase.OperandRead;

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-LXA-IMM-001
        /// ac-result/ac-successor. Consume the hold marker and apply the ALU after the operand closes.
        /// </summary>
        private void CompleteHeldImmediate()
        {
            var ane = _fetch.Opcode == 0x8B;
            var magic = ane && !_heldSensitiveCycle ? 0xEF : 0xEE;
            var result = (byte)((cpu.A | magic) & _fetch.Low & (ane ? cpu.X : byte.MaxValue));
            cpu.A = result;
            if (!ane)
                cpu.X = result;
            cpu.UpdateNZ(result);
            AdvancePc(2);
            _heldSensitiveCycle = false;
            LastOpcode = 0x80;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SHY-ABSX-001 and FR-MOS6510-OP-SHA-ABSY-001
        /// ac-provisional. Every absolute masked store reads the provisional address.
        /// </summary>
        private void BeginMaskedAbsolute()
        {
            var index = _fetch.Opcode == 0x9C ? cpu.X : cpu.Y;
            _indirectBase = AbsoluteAddress;
            _address = unchecked((ushort)(_indirectBase + index));
            _operandLength = 3;
            ReadMaskedProvisional(BusCycleAccess.DummyRead);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 and FR-MOS6510-OP-SHA-ABSY-001
        /// ac-provisional. Preserve the original address high byte for this read.
        /// </summary>
        private void ReadMaskedProvisional(BusCycleAccess access)
        {
            Read(UncorrectedAddress(_indirectBase, _address), access);
            _body = BodyPhase.MaskedStoreWrite;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 and FR-MOS6510-OP-SHX-ABSY-001
        /// ac-address/ac-write. The masked byte supplies the crossed high address
        /// even when a hold selects the raw register value for the write.
        /// </summary>
        private void WriteMaskedValue()
        {
            var raw = _fetch.Opcode switch
            {
                0x9C => cpu.Y,
                0x9E => cpu.X,
                _ => (byte)(cpu.A & cpu.X)
            };
            var masked = (byte)(raw & ((_indirectBase >> 8) + 1));
            var target = CrossesPage(_indirectBase, _address)
                ? (ushort)((masked << 8) | (_address & 0xFF))
                : _address;
            Write(target, _heldSensitiveCycle ? raw : masked);
            _heldSensitiveCycle = false;
            _body = BodyPhase.MaskedStoreCommit;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-SHS-ABSY-001 ac-successor.
        /// Apply the PC and SHS stack changes after the write closes.
        /// </summary>
        private void CompleteMaskedStoreState()
        {
            AdvancePc(_operandLength);
            if (_fetch.Opcode == 0x9B)
                cpu.S = (byte)(cpu.A & cpu.X);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
        /// Apply the latched AND, ORA or EOR operand without a second
        /// read. The operation changes A, N and Z and preserves C and V.
        /// </summary>
        private void ApplyLogic(byte value) => cpu.ApplyAccumulatorLogic(_fetch.Opcode, cpu.A, value);

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-03 and TR-CYCLE-001 ac-04.
        /// Apply the latched ADC/SBC operand, including the immediate alias.
        /// </summary>
        private void ApplyArithmetic(byte value)
        {
            if (_fetch.Opcode >= 0xE0)
                cpu.SBC(value);
            else
                cpu.ADC(value);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-03 and TR-CYCLE-001 ac-04.
        /// Apply the latched ANC, ASR, ARR or SBX operand without an
        /// extra bus access. SBX leaves A unchanged and ignores C and D.
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-immediate-so. Share ARR arithmetic with the drive CPU.
        /// </summary>
        private void ApplyUndocumentedImmediate(byte value)
        {
            switch (_fetch.Opcode)
            {
                case 0x0B or 0x2B:
                    cpu.A &= value;
                    cpu.P = (byte)((cpu.P & 0xFE) | (cpu.A >> 7));
                    cpu.UpdateNZ(cpu.A);
                    break;
                case 0x4B:
                    cpu.A = cpu.LSR((byte)(cpu.A & value));
                    break;
                case 0x6B:
                    cpu.ApplyArr(value);
                    break;
                case 0xCB:
                    var difference = (cpu.A & cpu.X) - value;
                    cpu.X = unchecked((byte)difference);
                    cpu.P = (byte)((cpu.P & 0xFE) | (difference >= 0 ? 1 : 0));
                    cpu.UpdateNZ(cpu.X);
                    break;
            }
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
        /// Transform the old byte to the value written to memory or A.
        /// The combined opcodes also apply their accumulator or compare
        /// operation before the write clocks begin.
        /// </summary>
        private byte ApplyReadModifyWrite(byte value)
        {
            var operation = _fetch.Opcode & 0xE0;
            var result = operation switch
            {
                0x00 => cpu.ASL(value),
                0x20 => cpu.ROL(value),
                0x40 => cpu.LSR(value),
                0x60 => cpu.ROR(value),
                0xC0 => unchecked((byte)(value - 1)),
                0xE0 => unchecked((byte)(value + 1)),
                _ => throw new InvalidOperationException("Invalid read-modify-write opcode.")
            };
            if ((_fetch.Opcode & 1) != 0)
                ApplyCombinedReadModifyWrite(operation, result);
            else if (operation is 0xC0 or 0xE0)
                cpu.UpdateNZ(result);
            return result;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-03 and TR-CYCLE-001 ac-04.
        /// Use the transformed byte as the operand and preserve it for
        /// the final write. RRA uses the carry that ROR just produced.
        /// ISB preserves the incoming carry until the subtraction.
        /// </summary>
        private void ApplyCombinedReadModifyWrite(int operation, byte result)
        {
            switch (operation)
            {
                case 0x00 or 0x20 or 0x40:
                    ApplyLogic(result);
                    break;
                case 0x60:
                    cpu.ADC(result);
                    break;
                case 0xC0:
                    cpu.CompareValue(cpu.A, result);
                    break;
                case 0xE0:
                    cpu.SBC(result);
                    break;
            }
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TR-CYCLE-001 ac-04.
        /// After any extra index cycle, perform the operand dummy read
        /// VICE NOOP requests. Apply the PC increment after that clock.
        /// </summary>
        private bool BeginNoopRead(ushort address, byte length, ushort? dummyAddress = null)
        {
            _address = address;
            _noopLength = length;
            if (dummyAddress is ushort dummy)
            {
                Read(dummy, BusCycleAccess.DummyRead);
                _body = BodyPhase.NoopRead;
            }
            else
            {
                ReadNoopOperand();
            }
            return true;
        }

        private void ReadNoopOperand()
        {
            Read(_address, BusCycleAccess.DummyRead);
            _body = BodyPhase.CompleteNoop;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-04 and TR-CYCLE-001 ac-04.
        /// Apply the target after the final input clock and publish the
        /// established CPU control-transfer notification.
        /// </summary>
        private void CompleteJump(ushort target)
        {
            var source = cpu.PC;
            JumpTo(target);
            cpu.PublishControlTransfer(source, target, 0, _fetch.Opcode);
        }

        private ushort AbsoluteAddress => (ushort)(_fetch.Low | (_fetch.High << 8));

        private static bool CrossesPage(ushort source, ushort target) => ((source ^ target) & 0xFF00) != 0;

        private static ushort UncorrectedAddress(ushort source, ushort target) =>
            (ushort)((source & 0xFF00) | (target & 0x00FF));

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 and TR-CYCLE-001 ac-04. VICE LD
        /// assigns its destination at LOAD. The flag and PC changes for
        /// LD or CP follow that closing clock. ORA, AND and EOR latch
        /// the input and update the registers after the closing gate.
        /// </summary>
        private void ReadOperand()
        {
            _operandValue = Read(_address, BusCycleAccess.Read);
            if (_operandOperation is OperandOperation.Load or OperandOperation.LoadAx)
                SetRegister(_operandRegister, _operandValue);
            _body = _operandOperation == OperandOperation.Modify ? BodyPhase.ModifyWriteOld : BodyPhase.CompleteOperand;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
        /// Apply register and flag changes due after the final data read,
        /// then advance by the length of the completed instruction.
        /// </summary>
        private void CompleteOperand()
        {
            switch (_operandOperation)
            {
                case OperandOperation.Load:
                    cpu.UpdateNZ(_operandValue);
                    break;
                case OperandOperation.LoadAx:
                    cpu.A = cpu.X;
                    cpu.UpdateNZ(cpu.A);
                    break;
                case OperandOperation.LoadStackAx:
                    cpu.A = cpu.X = cpu.S = (byte)(cpu.S & _operandValue);
                    cpu.UpdateNZ(cpu.A);
                    break;
                case OperandOperation.Compare:
                    cpu.CompareValue(ReadRegister(_operandRegister), _operandValue);
                    break;
                case OperandOperation.Logic:
                    ApplyLogic(_operandValue);
                    break;
                case OperandOperation.Arithmetic:
                    ApplyArithmetic(_operandValue);
                    break;
                case OperandOperation.BitTest:
                    cpu.TestBits(_operandValue);
                    break;
            }
            AdvancePc(_operandLength);
        }

        private byte ReadRegister(OperandRegister register) => register switch
        {
            OperandRegister.A => cpu.A,
            OperandRegister.X => cpu.X,
            OperandRegister.Y => cpu.Y,
            OperandRegister.Ax => (byte)(cpu.A & cpu.X),
            _ => throw new ArgumentOutOfRangeException(nameof(register))
        };

        /// <summary>
        /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
        /// Commit the load destination at the phase selected by its GET macro.
        /// </summary>
        private void SetRegister(OperandRegister register, byte value)
        {
            switch (register)
            {
                case OperandRegister.A: cpu.A = value; break;
                case OperandRegister.X: cpu.X = value; break;
                case OperandRegister.Y: cpu.Y = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(register));
            }
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-delay.
        /// A successful opcode read replaces the previous opcode's interrupt marker.
        /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
        /// ac-marker. Track the newly fetched opcode and clear both old I-transition markers.
        /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam. VICE's
        /// receiving lastop updates only after an unjammed fetch completes.
        /// </summary>
        private void StepFetch()
        {
            PrepareOpcodeBoundary();
            if (_body == BodyPhase.InterruptDummyFirst)
            {
                StepBody();
                return;
            }
            _fetch.Step(cpu._bus, _transferObserver);
            if (_fetch.IsFirstOperandPending)
            {
                ClearOpcodeInfo();
                LastOpcode = _fetch.Opcode;
            }
            if (_fetch.Ready && !IsJammed)
                _lastUnjammedOpcode = _fetch.Opcode;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-05.
        /// Decide the opcode boundary once. Preserve an admitted hardware
        /// sequence or an ordinary opcode read across consecutive holds.
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Preserve the selected
        /// stock fetch branch before any held initial opcode clock is retried.
        /// </summary>
        private void PrepareOpcodeBoundary()
        {
            if (!_fetch.IsOpcodePending)
                return;

            if (!_opcodeBoundaryPrepared)
            {
                _opcodeBoundaryPrepared = true;
                _hardwareInterrupt = SelectHardwareInterrupt?.Invoke() ?? HardwareInterrupt.None;
                if (_hardwareInterrupt != HardwareInterrupt.None)
                    _body = BodyPhase.InterruptDummyFirst;
            }
            if (_body == BodyPhase.None)
                _fetch.SelectReadMode(cpu._bus);
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02.
        /// Replace the previous instruction's IRQ and NMI boundary flags.
        /// </summary>
        private void ClearOpcodeInfo()
        {
            cpu._lastOpcodeDelaysInterrupt = false;
            cpu._lastOpcodeEnablesIrq = false;
            LastOpcodeDisablesIrq = false;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-SHS-ABSY-001
        /// ac-successor. Leave a fresh fetch at the committed PC when the bus is held.
        /// </summary>
        private void ScheduleFetch(bool publishCompletion = true)
        {
            var finished = _fetch;
            var completed = publishCompletion && finished.Ready && !DispatchesJamOpcode;
            _body = BodyPhase.None;
            _fetch = new InstructionFetch(cpu.PC);
            _opcodeBoundaryPrepared = false;
            _romTrapResolved = false;
            if (completed)
                cpu.PublishInstructionCompletion(finished.InstructionAddress, finished.Opcode);
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. Perform the final body write
        /// and leave the next opcode fetch pending on its own clock.
        /// </summary>
        private void FinishBodyWrite(byte value)
        {
            Write(_address, value);
            ScheduleFetch();
        }

        /// <summary>
        /// 2026-11-26, TEST-VICE-001 ac-04. Report the byte returned by
        /// this operation. A dummy read still uses the normal bus.
        /// </summary>
        private byte Read(ushort address, BusCycleAccess access)
        {
            var value = cpu._bus.Read(address);
            _transferObserver?.Invoke(new(access, address, value));
            return value;
        }

        /// <summary>
        /// 2026-11-26, TEST-VICE-001 ac-04. Report the data driven by
        /// a completed store without reading the address again.
        /// FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Return the post-write effect
        /// for the RMW dummy-write phase to consider.
        /// </summary>
        private CpuWriteEffect Write(ushort address, byte value, BusCycleAccess kind = BusCycleAccess.Write)
        {
            var effect = cpu._bus.WriteCpu(address, value);
            _transferObserver?.Invoke(new(kind, address, value));
            return effect;
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
        /// Preserve the stack push and report its pre-decrement address.
        /// </summary>
        private void Push(byte value)
        {
            var address = (ushort)(0x0100 | cpu.S);
            cpu.Push(value);
            _transferObserver?.Invoke(new(BusCycleAccess.Write, address, value));
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. Pinned STACK_PEEK accesses the
        /// current stack index without modifying it.
        /// </summary>
        private bool BeginStackPeek(BodyPhase next)
        {
            Read((ushort)(0x0100 | cpu.S), BusCycleAccess.DummyRead);
            _body = next;
            return true;
        }

        /// <summary>
        /// 2026-11-26, TR-CYCLE-001 ac-04. Increment the byte stack index
        /// before PULL so the address wraps within page one.
        /// </summary>
        private byte PullStack()
        {
            PrepareStackPull();
            var value = Read((ushort)(0x0100 | cpu.S), BusCycleAccess.Read);
            _stackPullPrepared = false;
            return value;
        }

        /// <summary>
        /// 2026-11-26, FR-MOS6510-OP-RTI-IMP-001 ac-restore-status/ac-restore-address,
        /// FR-MOS6510-OP-PLP-IMP-001 ac-stack-data and FR-MOS6510-OP-RTS-IMP-001 ac-hold.
        /// VICE applies RTI status and increments SP before it checks bus ownership.
        /// A stopped pull retains the captured SP until its single read completes.
        /// </summary>
        private void PrepareStackPull()
        {
            if (_stackPullPrepared)
                return;
            if (_body == BodyPhase.RtiPullLow)
                cpu.P = (byte)(_operandValue | 0x20);
            cpu.S = unchecked((byte)(cpu.S + 1));
            _stackPullPrepared = true;
        }

        private void AdvancePc(int length) => cpu.PC = unchecked((ushort)(cpu.PC + length));

        /// <summary>
        /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Apply native JUMP's
        /// translated-bank policy. Sequential INC_PC keeps the current bank.
        /// </summary>
        private void JumpTo(ushort target, bool forceRefresh = false)
        {
            cpu.PC = target;
            cpu._bus.NotifyInstructionJump(target, forceRefresh);
        }
    }
}
