using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    private const int SharedJamPhase = 32;
    private const ushort DisabledDriveTrapAddress = ushort.MaxValue;
    private byte _sharedJammedOpcode;

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts. The saved dispatch byte survives refetch.</summary>
    internal byte? SharedJammedOpcode => _sharedJammedOpcode == 0 ? null : _sharedJammedOpcode;

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action. Select one host action after the initial JAM fetch.</summary>
    internal Func<Mos6502, CycleExecution.JamHostAction>? SelectSharedJamHostAction { get; set; }

    /// <summary>2026-12-19, ac-jam-host-action. Request the VIC-20 board reset after the host action selects reset or power-up.</summary>
    internal Action<bool>? RequestVic20JamReset { get; set; }

    /// <summary>2026-12-19, ac-jam-host-action. Dispatch reset to the machine that owns this drive.</summary>
    internal Action<bool>? RequestDriveJamHostReset { get; set; }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Resolve the current drive ROM trap without changing its mapped bytes.</summary>
    internal Func<ushort, ushort?>? ResolveDriveIdleTrap { get; set; }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Request the board's alarm/stop bound after the trap fetch.</summary>
    internal Action? RequestDriveIdleAdvance { get; set; }

    /// <summary>2026-12-19, ac-jam-host-action and ac-drive-rom-idle-trap. Resolve a drive fetch before closing its clocks.</summary>
    internal bool NeedsEarlyDriveFetch => _useDriveInstructionCoreTiming && _cycle == 0 && _interruptSequenceRemaining == 0
        && ((_sharedJammedOpcode == 0 && SelectSharedJamHostAction is not null)
            || (_sharedJammedOpcode is 0 or 0x02 && ResolveDriveIdleTrap?.Invoke(_pc) is not null));

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-clock-order. Read at the drive's temporary pre-rewind source clock.</summary>
    internal Func<IBus, ushort, ushort, int, byte>? ReadRewoundDriveFetch { get; set; }

    /// <summary>2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-shared-fetch-path. Decode the twelve stock NMOS JAM bytes.</summary>
    private static bool IsSharedJamOpcode(byte opcode) =>
        (opcode & 0x0F) == 2 && opcode is not (0x82 or 0xA2 or 0xC2 or 0xE2);

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-clock-order.
    /// Run the drive's speculative fetch before rewind. VIC-20 keeps its two fetch clocks.
    /// 2026-12-19, ac-drive-disabled-trap-ffff. A false trap hit keeps the drive fetch clocks too.
    /// </summary>
    private bool TryBeginSharedJam(uint? packet, bool scalar)
    {
        if (!_useSharedInstructionCoreTiming || !IsSharedJamOpcode(_opcode))
            return false;

        _instructionCompletionPending = false;
        _suppressBootstrapBoundary = false;
        if (_useDriveInstructionCoreTiming)
        {
            if (!TryCompleteDriveTrap(_opcode))
            {
                ReadDriveJamOperands(_instructionPC, _opcode);
                LatchSharedJam();
            }
        }
        else
        {
            ScheduleVic20JamTail(_opcode, packet.HasValue, scalar);
        }
        return true;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-clock-order.
    /// Select the clock count using the byte actually fetched, even while dispatch remains jammed.
    /// </summary>
    private void ScheduleVic20JamTail(byte fetchOpcode, bool packed, bool scalar)
    {
        var third = InstructionFetch.ReadsThirdByte(fetchOpcode);
        _effectiveAddress = (ushort)(_instructionPC + (third ? 2 : 1));
        _fetched = packed ? PackedFetchLatch : scalar ? ScalarFetchLatch : (byte)0;
        _cycle = SharedJamPhase + (third ? 3 : 2);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts.
    /// Continue the forced opcode while still fetching the live bus bytes from the stalled PC.
    /// </summary>
    private bool TryRunSharedJamClock()
    {
        if (_cycle > SharedJamPhase)
        {
            AdvanceSharedJam();
            return true;
        }
        if (_sharedJammedOpcode == 0 || _cycle != 0)
            return false;

        _instructionPC = _pc;
        _opcode = _sharedJammedOpcode;
        var packed = _sharedTranslatedFetch && _bus.CanCapturePackedInstruction(_pc);
        var scalar = !packed && SelectScalarInstructionRead(_pc);
        var fetchOpcode = packed ? (byte)_bus.CapturePackedInstruction(_pc)
            : scalar ? _bus.ReadScalarInstruction(_pc) : _bus.ReadInstruction(_pc, _pc);
        if (_useDriveInstructionCoreTiming)
        {
            if (!TryCompleteDriveTrap(fetchOpcode))
                ReadDriveJamOperands(_pc, fetchOpcode);
        }
        else
            ScheduleVic20JamTail(fetchOpcode, packed, scalar);
        return true;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-drive-disabled-trap-ffff.
    /// The no-idle handler compares its -1 sentinel as a ushort. With trap-idle
    /// enabled, finish the temporary fetch first and let the board assign its clock.
    /// </summary>
    private bool TryCompleteDriveTrap(byte fetchedOpcode)
    {
        if (_opcode != 0x02)
            return false;

        if (ResolveDriveIdleTrap is { } resolve)
        {
            if (resolve(_instructionPC) is not { } continuation)
                return false;
            ReadDriveJamOperands(_instructionPC, fetchedOpcode);
            _pc = _visiblePC = continuation;
            _cycle = 0;
            RequestDriveIdleAdvance?.Invoke();
            return true;
        }

        if (_instructionPC != DisabledDriveTrapAddress)
            return false;
        _pc = _visiblePC = DisabledDriveTrapAddress;
        _cycle = SharedJamPhase + (InstructionFetch.ReadsThirdByte(fetchedOpcode) ? 2 : 1);
        _effectiveAddress = 0;
        return true;
    }

    /// <summary>2026-12-19, ac-jam-clock-order. Drive FETCH consumes two source clocks then rewinds both before JAM.</summary>
    private void ReadDriveJamOperands(ushort pc, byte fetchOpcode)
    {
        ReadDriveJamOperand(pc, 1);
        if (InstructionFetch.ReadsThirdByte(fetchOpcode))
        {
            ReadDriveJamOperand(pc, 2);
            _cycle = SharedJamPhase + 1;
        }
    }

    /// <summary>2026-12-19, ac-jam-clock-order. Invoke the mapped handler at its pre-rewind source position.</summary>
    private void ReadDriveJamOperand(ushort pc, int offset)
    {
        var address = (ushort)(pc + offset);
        if (ReadRewoundDriveFetch is { } read)
            read(_bus, pc, address, offset);
        else
            _bus.ReadInstruction(pc, address);
    }

    /// <summary>
    /// 2026-12-19, ac-jam-clock-order. Close the live VIC-20 fetch and charge one idle clock.
    /// 2026-12-19, ac-drive-disabled-trap-ffff. An accepted drive trap uses its actual wrapped fetch clocks.
    /// </summary>
    private void AdvanceSharedJam()
    {
        var remaining = _cycle-- - SharedJamPhase;
        if (_useDriveInstructionCoreTiming && _instructionPC == DisabledDriveTrapAddress && _opcode == 0x02)
        {
            _bus.ReadInstruction(_instructionPC, _effectiveAddress++);
            if (remaining == 1)
                _cycle = 0;
            return;
        }
        if (remaining == 1)
        {
            _cycle = 0;
            return;
        }
        if (_fetched != PackedFetchLatch)
        {
            var address = remaining == 3 ? (ushort)(_instructionPC + 1) : _effectiveAddress;
            ReadUnpackedInstructionOperand(address);
        }
        if (remaining == 2 && (_sharedJammedOpcode == 0 || _opcode == 0x02))
            _driveBusCompletionPending = true;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-rom-trap-admission.
    /// Resolve the fetched trap at VIC-20's unrewound fetch boundary. The
    /// handler can supply a resume PC, a substitute packet, or ordinary JAM.
    /// </summary>
    private void CompleteVic20JamFetch()
    {
        _pc = _visiblePC = _instructionPC;
        while (_opcode == 0x02 && RomTrapAdmission?.Invoke(_pc) == true)
        {
            var packet = RomTrapHandler?.Invoke(this) ?? uint.MaxValue;
            if (packet == uint.MaxValue)
                break;

            NotifySharedInstructionJump(_pc, forceRefresh: true);
            if (packet == 0)
            {
                _cycle = 0;
                return;
            }

            _opcode = (byte)packet;
            if (!IsSharedJamOpcode(_opcode))
            {
                RedispatchVic20TrapPacket(packet);
                return;
            }
        }

        LatchSharedJam();
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-rom-trap-admission.
    /// Feed the original instruction's operands from the supplied packet.
    /// Its body clocks run normally after the trap's two completed fetch clocks.
    /// </summary>
    private void RedispatchVic20TrapPacket(uint packet)
    {
        _instructionPC = _pc++;
        _instructionCompletionPending = true;
        BeginInstructionCoreRead(packet);
        AdvanceInstructionCoreRead();
        if (InstructionFetch.ReadsThirdByte(_opcode))
            AdvanceInstructionCoreRead();
        CompleteDriveBusAccess();
    }

    /// <summary>2026-12-19, ac-jam-host-action. Keep the trapped PC and notify the first JAM only.</summary>
    private void LatchSharedJam()
    {
        _pc = _visiblePC = _instructionPC;
        if (_sharedJammedOpcode != 0)
            return;

        _sharedJammedOpcode = _opcode;
        var action = SelectSharedJamHostAction?.Invoke(this) ?? CycleExecution.JamHostAction.Continue;
        if (UsesVic20InstructionCore)
            ApplyVic20JamHostAction(action);
        else if (_useDriveInstructionCoreTiming)
            ApplyDriveJamHostAction(action);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
    /// Drive FETCH has already rewound. Monitor returns at the same clock.
    /// A reset redirects the DOS PC and refreshes its mapping before notifying the owning host.
    /// </summary>
    private void ApplyDriveJamHostAction(CycleExecution.JamHostAction action)
    {
        if (action == CycleExecution.JamHostAction.Continue)
            return;

        ConsumedViceClockThisTick = false;
        ViceClocksThisTick = 0;
        _executedCycles--;
        if (action == CycleExecution.JamHostAction.Monitor)
            return;

        PC = 0xEAA0;
        NotifySharedInstructionJump(PC, forceRefresh: true);
        RequestDriveJamHostReset?.Invoke(action == CycleExecution.JamHostAction.PowerCycle);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
    /// Only continuing charges the idle clock. Monitor imports the selected
    /// registers and PC, and board reset is deferred until the fetch clock closes.
    /// </summary>
    private void ApplyVic20JamHostAction(CycleExecution.JamHostAction action)
    {
        switch (action)
        {
            case CycleExecution.JamHostAction.Monitor:
                _cycle = 0;
                NotifySharedInstructionJump(_pc, forceRefresh: true);
                break;
            case CycleExecution.JamHostAction.ResetCpu or CycleExecution.JamHostAction.PowerCycle:
                _cycle = 0;
                RequestVic20JamReset?.Invoke(action == CycleExecution.JamHostAction.PowerCycle);
                break;
        }
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action and ac-jam-latch-and-interrupts.
    /// After the VIC-20 board rebases to clock six, load the vector without
    /// spending more clocks, preserve general registers, set I and release JAM.
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-startup-reset-order.
    /// The startup reset uses the same register-preserving CPU reset path.
    /// </summary>
    internal void CompleteVic20ResetVector()
    {
        var target = (ushort)(Read(0xFFFC) | (Read(0xFFFD) << 8));
        var lastOpcode = _opcode;
        ResetInFlightState();
        _opcode = lastOpcode;
        _bootstrapCycles = 0;
        _suppressBootstrapBoundary = false;
        P |= 0x04;
        PC = target;
        NotifySharedInstructionJump(target, forceRefresh: true);
    }
}
