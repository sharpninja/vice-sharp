using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Tape;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Input;
using ViceSharp.Core.Wiring;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-physical-ram-and-port-latches.
/// Transfer the existing C64 resume fields from a native VICE instance at its
/// loaded snapshot boundary. The native provider must stay paused through export.
/// </summary>
internal static class C64ViceSnapshotStateBridge
{
    private const int RamLength = 65536;
    private const int VicRegisterLength = 64;
    // VICE datasette/datasette.h DATASETTE_CONTROL_STOP and DATASETTE_CONTROL_START.

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Native values copied before the managed board is touched.
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. Retain the original validated GLUE payload.
    /// 2026-11-27, ac-c64-native-vic-sprite-continuation. Retain the validated VIC-II sprite state.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Retain the original FSDRIVE filename state.
    /// 2026-11-27, ac-c64-native-joyport-selectors. Retain the selected control-port devices.
    /// 2026-11-28, ac-c64-native-board-rom. Carry optional images from the stock C64ROM reader.
    /// 2026-11-28, ac-c64-native-saved-jam. Carry the serialized latch apart from the saved opcode flags.
    /// </summary>
    internal sealed record State(MachineState Cpu, NativeCpuPipelineState Port, ushort RasterLine, byte RasterCycle,
        bool AllowBadLines, bool Idle, ImmutableArray<byte> VicRegisters, NativeCiaState Cia1, NativeCiaState Cia2,
        ImmutableArray<byte> PhysicalRam, C64NativeSnapshotDevices? Continuation, GlueFields? Glue = null,
        C64NativeVicSpriteContinuation? VicSprites = null, VirtualDriveServer.FilenameState? FsDrive = null,
        C64DigitalPortSelection? DigitalPorts = null, UserPortSelection? UserPort = null,
        NativeBoardRomImages? Rom = null, bool CpuJammed = false);

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. The three persisted GLUE fields.</summary>
    internal readonly record struct GlueFields(byte Kind, byte OldBank, bool Armed);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-03. Validate the target and
    /// copy the native state before resetting and staging the managed board.
    /// This transfer covers RAM, written port latches, CPU registers, VIC-II
    /// registers and phase, and both CIA register and counter banks.
    /// </summary>
    /// <param name="machine">Managed C64 with both CIA banks.</param>
    /// <param name="native">Paused native VICE instance after a successful snapshot load.</param>
    /// <exception cref="ViceSnapshotCompatibilityException">The fields or the target topology are incomplete.</exception>
    internal static void StageManagedFromNative(IMachine machine, IViceNative native)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(native);
        Apply(machine, Capture(native, null));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Read the C64SC device subset
    /// used by the READY continuation before any managed or session mutation.
    /// </summary>
    internal static State CaptureReadyContinuation(IViceNative native)
    {
        ArgumentNullException.ThrowIfNull(native);
        if (native is not IC64NativeSnapshotRuntime runtime)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                "The runtime does not expose C64SC continuation state.");

        var state = Capture(native, runtime.ReadSnapshotDevices());
        var devices = state.Continuation!;
        var video = devices.Video;
        if (state.Port.Clk > long.MaxValue || devices.SidBusLifetime > int.MaxValue
            || devices.ColorRam.Length != 1024 || video.VideoBuffer.Length != 40 || video.ColorBuffer.Length != 40
            || video.MatrixIndex > video.VideoBuffer.Length || devices.CiaTimerPipelines.Length != 4
            || video.Collision is { PendingClear: not (0 or 0x1E or 0x1F) }
            || (video.LightPen is { TriggerClock: { } target } && target > state.Port.Clk
                && target - state.Port.Clk > int.MaxValue)
            || devices.CiaTimerClocks.Length != 4 || devices.CiaTimerClocks.Any(clock => clock != state.Port.Clk)
            || (!devices.CiaPortB.IsDefault && (devices.CiaPortB.Length != 2
                || devices.CiaPortB.Any(port => ((port.Toggles | port.Pulses) & 0x3F) != 0)))
            || (!devices.CiaSerial.IsDefault && (devices.CiaSerial.Length != 2
                || devices.CiaSerial.Any(serial => serial.AlarmClock > long.MaxValue)))
            || (!devices.CiaInterrupts.IsDefault && (devices.CiaInterrupts.Length != 2
                || devices.CiaInterrupts.Any(irq => irq.NextClock > long.MaxValue || irq.LastRead > state.Port.Clk
                    || irq.IdleAlarm > long.MaxValue)))
            || (!devices.CiaTod.IsDefault && (devices.CiaTod.Length != 2
                || devices.CiaTod[0].RandomState != devices.CiaTod[1].RandomState
                || devices.CiaTod.Any(tod => Math.Abs((long)tod.AlarmClock - (long)state.Port.Clk) > int.MaxValue - tod.Period))))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                "The C64SC checkpoint contains an unsupported device boundary.");
        return state;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Copy the native state into owned immutable buffers.</summary>
    private static State Capture(IViceNative native, C64NativeSnapshotDevices? devices)
    {
        var nativeVic = native.GetVicState();
        if (nativeVic.Registers is not { Length: >= VicRegisterLength } registers)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                "Native VICE did not export the complete VIC-II register bank.");

        var vicRegisters = ImmutableArray.Create(registers.AsSpan(0, VicRegisterLength));
        var cpuRegisters = native.GetState();
        var processorPort = native.GetCpuPipelineState();
        var cia1 = native.GetCiaState(0);
        var cia2 = native.GetCiaState(1);
        var physicalRam = ImmutableArray.CreateBuilder<byte>(RamLength);
        for (int address = 0; address < RamLength; address++)
            physicalRam.Add(native.PeekRam((ushort)address));
        return new State(cpuRegisters, processorPort, nativeVic.RasterLine, nativeVic.RasterCycle,
            nativeVic.AllowBadLines != 0, nativeVic.IdleState != 0, vicRegisters, cia1, cia2,
            physicalRam.MoveToImmutable(), devices);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Stage the captured state on
    /// a compatible managed board. Callers of a live session must handle rollback.
    /// 2026-11-26, ac-c64-native-tape-play-apply. Restore the embedded TAP and its active PLAY alarm.
    /// 2026-11-27, ac-c64-native-c1541-iec-restore. Compose the coordinated CPU, VIA and IEC state without line edges.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Install the empty mechanism after the VIA pair.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Stage a raw GCR surface after preflight.
    /// 2026-11-27, ac-c64-native-saved-opcode-irq. Reinstate the MAINCPU
    /// opcode markers used on the first restored C64 boundary.
    /// 2026-11-27, ac-c64-native-vic-raster-irq. Reinstate VIC-II source ownership before applying the saved CPU IRQ stamp.
    /// 2026-11-27, ac-c64-native-cia1-input-restore. Install the paused matrix and joystick state before CIA1 resumes.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Install the shared serial filename before the next guest transfer.
    /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order.
    /// Apply represented stock C64 stages in the reader order and reconstruct the
    /// assembled interrupt lines before the snapshot transaction releases the machine.
    /// </summary>
    /// <param name="machine">The validated managed C64 board or coordinated rig.</param>
    /// <param name="state">Detached values from the paused native reader.</param>
    /// <param name="preserveDestinationPowerContext">Keep receiver PCG and mains phase for public stock restore.</param>
    /// <param name="onModuleApplied">Receives completed native stages in order, including checks for absent optional payloads.</param>
    internal static void Apply(IMachine machine, State state, bool preserveDestinationPowerContext = false,
        Action<string>? onModuleApplied = null)
    {
        var (ram, cpu, vic, cia1, cia2) = ValidateBoard(machine);

        var devices = state.Continuation;
        var clock = machine.Clock as SystemClock;
        var memory = ram as C64MemoryMap;
        ValidateMemoryTarget(state, devices, memory);
        var rasterIrq = devices?.Video.RasterIrq;
        var vicIrqLine = rasterIrq is null ? null : vic.ConnectedLines.SingleOrDefault() as InterruptLine;
        if (rasterIrq is { CompareLine: > 0x1FF } || (rasterIrq is not null && vicIrqLine is null))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The native VIC-II raster IRQ requires an in-range compare and a restorable board source.");
        var reuPort = memory?.Reu1764Port;
        var sid = machine.Devices.GetByRole(DeviceRole.AudioChip) as Sid6581;
        var tod = ValidateContinuation(machine, state, devices, clock, memory, sid, reuPort);

        var (applyTape, applyMemoryExpansion, applyUserPort, rig, drives) = PrepareDevices(machine, state, devices, memory);
        var iec = drives.Length == 0 ? null : (InterSystemBus)rig!.IecBus!;
        using var linePause = iec?.PauseLineNotifications();
        // TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install. CIA2 undump
        // publishes pins while the host and peripheral clocks are being installed.
        using var synchronizationPause = rig?.Coordinator.PausePeripheralSynchronization();
        var (hasContinuation, destinationTod1, destinationTod2) = InitializeBoard(machine, state, devices, ram, cpu, vic,
            cia1, cia2, clock, memory, preserveDestinationPowerContext, applyUserPort, onModuleApplied);
        if (!hasContinuation)
            return;

        long savedClock = ApplyCiaSidAndDrives(state, devices!, memory!, reuPort, tod, preserveDestinationPowerContext, cia1, cia2,
            destinationTod1, destinationTod2, sid!, drives, onModuleApplied);

        ApplyVideoContinuation(state, devices!, vic, memory!, rasterIrq, vicIrqLine, onModuleApplied);

        ApplyGlueAndInputs(state, devices!, memory!, savedClock, applyMemoryExpansion, applyTape, applyUserPort, onModuleApplied);

        // 2026-11-27, ac-c64-native-vic-raster-irq. Use the assembled line
        // after each device has independently restored its source ownership.
        if (clock!.LiveIrqAsserted)
            clock.AdoptNativeIrqTiming(state.Port);
        // 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership.
        if (!devices!.CiaInterrupts.IsDefault)
            clock.AdoptNativeNmiTiming(state.Port);
        // 2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-c64-host-interrupt-resume.
        // Keep the stock reset and generic CPU DMA lifecycle separate from device IRQ and REU state.
        clock.AdoptNativeC64HostInterrupts(state.Port);
    }

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Adopt MAINCPU's register boundary.</summary>
    private static void ApplyCpuRegisters(Mos6502 cpu, MachineState saved) =>
        cpu.InjectSnapshotResumeState(saved.A, saved.X, saved.Y, saved.S, saved.P, saved.PC);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order.
    /// Restore one CIA including its timer, released port, TOD and serial pipelines
    /// before the next stock module is applied.
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start; TEST-SNP-002/ac-01.
    /// Use the native timer pipeline words for each timer's live START state.
    /// </summary>
    private static void ApplyCiaContinuation(Mos6526 target, NativeCiaState source, C64NativeSnapshotDevices devices,
        int index, long savedClock, Mos6526.TodReplayState? destinationPower)
    {
        var interrupt = devices.CiaInterrupts.IsDefault ? null : devices.CiaInterrupts[index];
        ApplyCia(target, source, ProjectCiaInterrupt(interrupt, savedClock));
        var timers = devices.CiaTimerPipelines;
        // 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start; TEST-SNP-002/ac-01.
        // The native timer words carry live START even when a running one-shot has counter == latch.
        target.InjectTimerRunning((timers[2 * index] & 1) != 0, (timers[2 * index + 1] & 1) != 0);
        target.InjectTimerPipeline(ProjectTimerPipeline(timers[2 * index]), ProjectTimerPipeline(timers[2 * index + 1]));
        if (!devices.CiaPortB.IsDefault)
            ApplyCiaPortB(target, devices.CiaPortB[index]);
        if (!devices.CiaTod.IsDefault)
            ApplyCiaTod(target, savedClock, devices.CiaTod[index], destinationPower);
        if (!devices.CiaSerial.IsDefaultOrEmpty)
            ApplyCiaSerial(target, source.Cra, devices.CiaSerial[index], savedClock);
    }

    /// <summary>2026-11-28, ac-c64-native-resid-model-boundary. Require the restored reSID model to match the live chip.</summary>
    internal static void ValidateSidTarget(IMachine board, SidNativeSnapshotState? source)
    {
        if (source?.Model is not { } savedModel)
            return;
        if (board.Devices.GetByRole(DeviceRole.AudioChip) is not Sid6581 target
            || target.IsMos8580FilterSeam != (savedModel == SidSnapshotModel.Mos8580))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedModel,
                $"The saved SID model {savedModel} differs from the C64 session SID.");
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-topology.
    /// Require a coordinated target when the native continuation contains a true drive.
    /// </summary>
    internal static void ValidateDriveTarget(IMachine machine, bool containsTrueDrive)
    {
        if (containsTrueDrive && machine is not CoordinatorMachine)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved 1541 state requires a coordinated true-drive C64.");
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
    /// Install TOD state directly, avoiding guest read-latch or alarm side effects.
    /// 2026-11-28, TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context.
    /// Keep the destination power phase while scheduling the absolute saved deadline.
    /// </summary>
    private static void ApplyCiaTod(Mos6526 target, long clock, C64NativeCiaTodContinuation source,
        Mos6526.TodReplayState? destinationPower)
    {
        int period = source.Period;
        if (destinationPower is { } power)
        {
            if (power.PowerPeriod > 0)
                period = power.PowerPeriod;
            else if (power.ClockHz > 0 && power.PowerHz > 0)
                period = power.ClockHz / power.PowerHz;
        }
        long cycleCounter = period - ((long)source.AlarmClock - clock);
        if (cycleCounter is < int.MinValue or > int.MaxValue)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved C64 CIA TOD deadline exceeds the destination power clock range.");
        target.InjectTod(new Mos6526.TodReplayState
        {
            Tenths = (byte)source.Live,
            Seconds = (byte)(source.Live >> 8),
            Minutes = (byte)(source.Live >> 16),
            Hours = (byte)(source.Live >> 24),
            AlarmTenths = (byte)source.Alarm,
            AlarmSeconds = (byte)(source.Alarm >> 8),
            AlarmMinutes = (byte)(source.Alarm >> 16),
            AlarmHours = (byte)(source.Alarm >> 24),
            LatchedTenths = (byte)source.Latch,
            LatchedSeconds = (byte)(source.Latch >> 8),
            LatchedMinutes = (byte)(source.Latch >> 16),
            LatchedHours = (byte)(source.Latch >> 24),
            Latched = source.Latched,
            Stopped = source.Stopped,
            Divider = source.Divider,
            PowerPeriod = period,
            CycleCounter = (int)cycleCounter,
            PowerTicks = destinationPower?.PowerTicks ?? source.PowerTicks,
            PowerPulse = destinationPower?.PowerPulse ?? source.PowerPulse,
            ClockHz = source.ClockHz,
            PowerHz = source.PowerHz
        });
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial.
    /// Seed the CIA's clocked SDR delay lanes from the loaded shifter without a guest write.
    /// 2026-12-16, ac-c64-native-cia-serial-first-close; TEST-SNP-002/ac-01.
    /// Rebase the distinct SDR alarm clock to the receiver's local CIA clock.
    /// </summary>
    internal static void ApplyCiaSerial(Mos6526 target, byte cra, C64NativeCiaSerialContinuation source, long savedClock)
    {
        bool output = (cra & 0x40) != 0;
        target.InjectSdr(source.Sdr);
        target.InjectSerialOutput(target.CaptureSerialOutput() with
        {
            ShiftRegister = (byte)source.Shifter,
            Transmitting = output && source.HalfEdges != 0,
            ClockPin = output && source.CntOutput,
            SrBits = output ? source.HalfEdges : 0,
            Shifter = source.Shifter,
            Delay = source.Delay,
            ForceFinish = source.ForceFinish,
            CntOutput = source.CntOutput,
            Valid = source.Buffered,
            NativeTiming = true,
            NativeAlarm = source.AlarmClock is { } alarm ? (long)alarm - savedClock : null
        });
        // ciacore_set_cnt counts both levels. Only rising edges have shifted
        // an input bit into SDR's byte so far.
        int received = !output && source.HalfEdges is > 0 and <= 16 ? 8 - ((source.HalfEdges + 1) / 2) : 0;
        target.InjectSerialInput((byte)source.Shifter, received, source.SpInput, source.CntInput);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Apply the pinned VIC register, fetch, and bus latches.
    /// 2026-11-27, ac-c64-native-vic-collision-latches. Restore the live masks and clear after register injection.
    /// 2026-11-27, ac-c64-native-vic-light-pen. Rebase the pending beam trigger without signaling a new pin edge.
    /// 2026-11-28, ac-c64-native-vic-vertical-scroll. Use the layout's saved bad-line comparator when available.
    /// </summary>
    private static void ApplyVideo(Mos6569 vic, ReadOnlySpan<byte> registers, C64NativeVicContinuation state, ulong clock,
        byte? verticalScroll)
    {
        vic.InjectSnapshotState(registers, state.RasterLine, state.RasterCycle, state.AllowBadLines, state.Idle,
            state.VideoCounter, state.VideoCounterBase, state.RowCounter, state.MatrixIndex, state.RefreshCounter, state.SpriteDma);
        var rasterPipe = state.RasterCycle > 0 ? state.RasterCycle - 1 : vic.CyclesPerLine - 1;
        vic.InjectFetchLatches(state.VideoBuffer.AsSpan(), state.ColorBuffer.AsSpan(), state.BadLine, rasterPipe,
            state.SpriteDisplay, state.PrefetchCycles);
        vic.InjectReg11Delay(new() { Delay = state.Reg11Delay, VerticalScroll = verticalScroll });
        var events = vic.CaptureEventLatches() with { LastReadPhi1 = state.LastPhi1, LastBusPhi2 = state.LastPhi2 };
        if (state.Collision is { } collision)
        {
            events = events with
            {
                SpriteSprite = collision.Sprite,
                SpriteBackground = collision.Background,
                PendingCollisionClear = collision.PendingClear
            };
        }
        if (state.LightPen is { } pen)
        {
            events = events with
            {
                LightPenX = pen.X,
                LightPenY = pen.Y,
                LightPenTriggered = pen.Triggered,
                LightPenState = pen.Low,
                LightPenExtraBits = pen.Extra,
                LightPenCountdown = pen.TriggerClock is { } due && due > clock ? (int)(due - clock) : 0
            };
        }
        vic.InjectEventLatches(events);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Map pinned ciatimer.h bits to the managed timer pipeline.</summary>
    private static Mos6526.TimerPipeline ProjectTimerPipeline(ushort native)
    {
        return Carry(0x002, Mos6526.TimerPipeline.Count2)
            | Carry(0x040, Mos6526.TimerPipeline.Count3)
            | Carry(0x004, Mos6526.TimerPipeline.Step)
            | Carry(0x010, Mos6526.TimerPipeline.ForceLoad)
            | Carry(0x080, Mos6526.TimerPipeline.Load1)
            | Carry(0x200, Mos6526.TimerPipeline.Load)
            | Carry(0x100, Mos6526.TimerPipeline.OneShot0)
            | Carry(0x1000, Mos6526.TimerPipeline.OneShot);

        Mos6526.TimerPipeline Carry(ushort mask, Mos6526.TimerPipeline flag) =>
            (native & mask) != 0 ? flag : Mos6526.TimerPipeline.None;
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
    /// Rebase the native clock stamps to the reset CIA's local PHI2 clock.
    /// The native reader represents an out-of-window ICR read by clock zero.
    /// </summary>
    private static Mos6526.IrqPipelineReplayState? ProjectCiaInterrupt(C64NativeCiaInterruptContinuation? source, long clock)
    {
        if (source is null)
            return null;

        return new Mos6526.IrqPipelineReplayState
        {
            NextClock = (long)source.NextClock - clock,
            LastRead = source.LastRead is { } read ? (long)read - clock : -121,
            IdleAlarm = source.IdleAlarm is { } idle ? (long)idle - clock : long.MaxValue,
            Delay = unchecked((int)source.Delay),
            AckFlags = source.AckFlags,
            NewFlags = source.NewFlags,
            LineAsserted = source.LineAsserted
        };
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-native-cia-interrupt-pipeline.
    /// Install the register fields and any loaded IFR stages without a guest ICR read.
    /// </summary>
    private static void ApplyCia(Mos6526 target, NativeCiaState source, Mos6526.IrqPipelineReplayState? interrupt = null) =>
        target.InjectSnapshotState(source.PortA, source.PortB, source.DdrA, source.DdrB,
            source.TimerA, source.TimerALatch, source.TimerB, source.TimerBLatch,
            source.Cra, source.Crb, source.InterruptFlags, source.IrqMask, interrupt);

    /// <summary>2026-11-27, ac-c64-native-cia-portb-output. Restore pin levels after the timer controls are installed.</summary>
    private static void ApplyCiaPortB(Mos6526 target, C64NativeCiaPortB source) =>
        target.InjectTimerPortB(target.CaptureTimerPortB() with
        {
            Toggles = source.Toggles,
            Pulses = source.Pulses,
            Published = source.Published
        });

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static (IMemory Ram, Mos6502 Cpu, Mos6569 Vic, Mos6526 Cia1, Mos6526 Cia2) ValidateBoard(IMachine machine)
    {
        if (machine.Devices.GetByRole(DeviceRole.SystemRam) is not IMemory ram || ram.Span.Length < RamLength
            || machine.Devices.GetByRole(DeviceRole.Cpu) is not Mos6502 cpu
            || machine.Devices.GetByRole(DeviceRole.VideoChip) is not Mos6569 vic
            || machine.Devices.GetByRole(DeviceRole.Cia1) is not Mos6526 cia1
            || machine.Devices.GetByRole(DeviceRole.Cia2) is not Mos6526 cia2)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The C64 snapshot requires system RAM, a MOS 6502-compatible CPU, VIC-II, and both CIAs.");
        return (ram, cpu, vic, cia1, cia2);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static void ValidateMemoryTarget(State state, C64NativeSnapshotDevices? devices, C64MemoryMap? memory)
    {
        if (devices?.ProcessorPort is not null && memory?.ProcessorPortCharge is null)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The C64 board does not have a native processor-port charge binding.");
        if (state.Rom is { } rom && (memory is null || rom.Kernal.Length != NativeBoardRomImages.BasicAndKernalSize
            || rom.Basic.Length != NativeBoardRomImages.BasicAndKernalSize || rom.Character.Length != NativeBoardRomImages.CharacterSize))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved C64ROM images do not match the C64 board overlays.");
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static ImmutableArray<C64NativeCiaTodContinuation> ValidateContinuation(IMachine machine, State state,
        C64NativeSnapshotDevices? devices, SystemClock? clock, C64MemoryMap? memory, Sid6581? sid, C64Reu1764Port? reuPort)
    {
        if (devices is not null && (clock is null || memory is null || sid is null))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The READY continuation requires a C64 system clock, physical color RAM and SID.");
        ValidateSidTarget(machine, devices?.Sid);
        if (state.Glue is { } glue && (memory?.HasVicBankClock != true || glue.Kind > 1 || glue.OldBank > 3 ||
            (glue.Armed && glue.Kind == 1 && state.Port.Clk >= long.MaxValue)))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved GLUE state requires supported bank values and a C64 source clock.");
        if (state.FsDrive is { } fsDrive && (memory?.SerialDrive is null || fsDrive.Cursor >= VirtualDriveServer.FilenameBufferLength ||
            fsDrive.Buffer.Length != VirtualDriveServer.FilenameBufferLength))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved FSDRIVE state requires a C64 serial workspace and a valid filename cursor.");
        if (devices?.Cia1Input is { } input && (input.Rows.Length != 8 || (input.Port1 | input.Port2) > 0x1F))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The C64 CIA1 input state requires eight matrix rows and two digital joystick masks.");
        var tod = devices is null ? default : devices.CiaTod;
        if (!tod.IsDefault && memory?.StartupRandom is null)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The native TOD state requires the C64 board's shared random stream.");
        // 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-preflight.
        if (devices?.Reu is { } reu && (reuPort is null || reu.Registers.Length != 11 ||
            reu.Ram.Length != C64NativeReuContinuation.RamLength || state.Port.IrqDelayCycles > uint.MaxValue))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The native 1764 state is incomplete or the live C64 does not have 1764 wiring.");
        return tod;
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static (Action? Tape, Action? MemoryExpansion, Action? UserPort, CoordinatorMachine? Rig,
        NativeIecDriveRestore.PreparedDrive[] Drives) PrepareDevices(IMachine machine, State state,
        C64NativeSnapshotDevices? devices, C64MemoryMap? memory)
    {
        var tape = devices is null ? null : memory!.Datasette;
        var flagWire = devices is null ? null : machine.Devices.GetAll<DatasetteCia1FlagBinding>().SingleOrDefault();
        var applyTape = NativeDatasetteRestore.Prepare(devices?.Tape, devices?.TapePort, state.Port.Clk, tape, flagWire,
            writePinHigh: ((~state.Port.PportDir | state.Port.PportData) & 8) != 0);
        var applyMemoryExpansion = memory?.PrepareNativeMemoryExpansion(devices?.MemoryExpansion);
        var userPort = machine.Devices.GetAll<UserPortBinding>().SingleOrDefault();
        if (state.UserPort is not null && userPort is null)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The C64 is missing the saved user port.");
        var applyUserPort = userPort?.Prepare(state.UserPort);
        ValidateDriveTarget(machine, devices is { DriveCpus.IsDefaultOrEmpty: false });
        var rig = machine as CoordinatorMachine;
        var drives = NativeIecDriveRestore.Prepare(rig, state.Port.Clk, state.Continuation?.DriveCpus ?? default);
        return (applyTape, applyMemoryExpansion, applyUserPort, rig, drives);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static (bool HasContinuation, Mos6526.TodReplayState? Tod1, Mos6526.TodReplayState? Tod2) InitializeBoard(
        IMachine machine, State state, C64NativeSnapshotDevices? devices, IMemory ram, Mos6502 cpu, Mos6569 vic,
        Mos6526 cia1, Mos6526 cia2, SystemClock? clock, C64MemoryMap? memory, bool preserveDestinationPowerContext,
        Action? applyUserPort, Action<string>? onModuleApplied)
    {
        memory?.RestoreNativeMemoryExpansion(null);
        // 2026-11-28, TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context.
        // Stock CIA modules carry the alarm and divider, but not the receiver's
        // PCG or mains accumulator (pinned ciacore.c:2296-2316,2456-2492).
        ulong? destinationRandom = preserveDestinationPowerContext ? memory?.StartupRandom?.State : null;
        Mos6526.TodReplayState? destinationTod1 = preserveDestinationPowerContext ? cia1.CaptureTod() : null;
        Mos6526.TodReplayState? destinationTod2 = preserveDestinationPowerContext ? cia2.CaptureTod() : null;
        if (devices is null)
            memory?.RestoreNativeRomImages(state.Rom);
        machine.Reset();
        var cpuRegisters = state.Cpu;
        if (devices is not null)
        {
            clock!.AdoptElapsedCycles((long)state.Port.Clk);
            ApplyCpuRegisters(cpu, cpuRegisters);
            cpu.ActiveCycleExecution?.RestoreNativeOpcodeInfo(state.Port.LastOpcodeInfo);
            cpu.ActiveCycleExecution?.RestoreNativeJamLatch(state.CpuJammed);
            onModuleApplied?.Invoke("MAINCPU");
        }
        else if (state.FsDrive is { } legacyFilename)
        {
            memory!.SerialDrive!.RestoreFilename(legacyFilename);
        }
        state.PhysicalRam.AsSpan().CopyTo(ram.Span);
        if (devices?.ProcessorPort is { } port)
        {
            // 2026-11-28, ac-c64-native-port-charge. Apply without changes to hidden RAM, tape pins or the random stream.
            memory!.RestoreNativeProcessorPort(state.Port.PportDir, state.Port.PportData, port);
        }
        else
        {
            machine.Bus.Write(0x0000, state.Port.PportDir);
            machine.Bus.Write(0x0001, state.Port.PportData);
            // The physical bytes beneath 6510 writes receive the VIC-II PHI1
            // value on a running C64. Put back the separately saved RAM bytes.
            state.PhysicalRam.AsSpan(0, 2).CopyTo(ram.Span);
        }
        if (destinationRandom is { } random)
            memory!.StartupRandom!.AdoptNativeState(random);
        if (devices is null)
        {
            ApplyCpuRegisters(cpu, cpuRegisters);
            vic.InjectSnapshotState(state.VicRegisters.AsSpan(), state.RasterLine, state.RasterCycle,
                allowBadLines: state.AllowBadLines, idleState: state.Idle);
            ApplyCia(cia1, state.Cia1);
            ApplyCia(cia2, state.Cia2);
            applyUserPort?.Invoke();
            return (false, destinationTod1, destinationTod2);
        }
        return (true, destinationTod1, destinationTod2);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static long ApplyCiaSidAndDrives(State state, C64NativeSnapshotDevices devices, C64MemoryMap memory,
        C64Reu1764Port? reuPort, ImmutableArray<C64NativeCiaTodContinuation> tod, bool preserveDestinationPowerContext,
        Mos6526 cia1, Mos6526 cia2, Mos6526.TodReplayState? destinationTod1, Mos6526.TodReplayState? destinationTod2,
        Sid6581 sid, NativeIecDriveRestore.PreparedDrive[] drives, Action<string>? onModuleApplied)
    {
        memory!.RestoreNativeRomImages(state.Rom);
        reuPort?.RestoreNativeSnapshot(devices.Reu);
        if (!tod.IsDefault && !preserveDestinationPowerContext)
            memory.StartupRandom!.AdoptNativeState(tod[0].RandomState);
        onModuleApplied?.Invoke("C64");

        long savedClock = (long)state.Port.Clk;
        ApplyCiaContinuation(cia1, state.Cia1, devices, 0, savedClock, destinationTod1);
        onModuleApplied?.Invoke("CIA1");
        ApplyCiaContinuation(cia2, state.Cia2, devices, 1, savedClock, destinationTod2);
        onModuleApplied?.Invoke("CIA2");

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
        // The last operation on the SID reinstates the native shared latch.
        if (devices.Sid is { } sidState)
            sid!.InjectNativeSnapshot(sidState);
        sid!.InjectDataBus(devices.SidBusValue, (int)devices.SidBusLifetime);
        onModuleApplied?.Invoke("SID");

        // 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Share the per-drive apply sequence.
        NativeIecDriveRestore.ApplyPreparedDrives(drives);
        onModuleApplied?.Invoke("DRIVE");
        if (state.FsDrive is { } savedFilename)
            memory.SerialDrive!.RestoreFilename(savedFilename);
        onModuleApplied?.Invoke("FSDRIVE");
        return savedClock;
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.
    /// 2026-12-16, ac-c64-native-vic-raster-canvas. Install the saved presentation canvas before notifying restore observers.
    /// 2026-12-16, ac-c64-native-vic-reset-cycle-flags. Install the pending draw word independently of the departing PHI2 slot.</summary>
    private static void ApplyVideoContinuation(State state, C64NativeSnapshotDevices devices, Mos6569 vic,
        C64MemoryMap memory, C64NativeRasterIrq? rasterIrq, InterruptLine? vicIrqLine, Action<string>? onModuleApplied)
    {
        ApplyVideo(vic, state.VicRegisters.AsSpan(), devices.Video, state.Port.Clk, state.VicSprites?.VerticalScroll);
        // 2026-11-27, ac-c64-native-vic-draw-continuation. Apply the saved draw stages after register hydration.
        if (state.VicSprites is { } draw)
        {
            vic.InjectNativeDrawContinuation(draw.Sprites, draw.Draw, draw.RasterPipe, draw.ResetDrawCycleFlags,
                draw.Border, draw.FrameStart, draw.PendingColor);
            if (draw.Canvas is { } canvas)
                vic.InstallNativeRasterCanvas(canvas);
        }
        if (rasterIrq is { } savedRaster)
        {
            var asserted = vic.InjectNativeRasterIrq((ushort)savedRaster.CompareLine, savedRaster.Triggered, savedRaster.Status);
            vicIrqLine!.RestoreSource(vic, asserted);
        }
        memory.InjectSnapshotColorRam(devices.ColorRam.AsSpan());
        onModuleApplied?.Invoke("VIC-II");
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Preserve the original phase and optional device order.</summary>
    private static void ApplyGlueAndInputs(State state, C64NativeSnapshotDevices devices, C64MemoryMap memory, long savedClock,
        Action? applyMemoryExpansion, Action? applyTape, Action? applyUserPort, Action<string>? onModuleApplied)
    {
        // CIA2 undump installs both effective banks before the stock GLUE reader runs.
        if (state.Glue is { } savedGlue)
            memory.RestoreNativeVicGlue(savedGlue.Kind, savedGlue.OldBank, savedGlue.Armed, savedClock);
        onModuleApplied?.Invoke("GLUE");
        // The stock EVENT call is inert at event mode zero.
        applyMemoryExpansion?.Invoke();
        onModuleApplied?.Invoke("MEMHACKS");
        applyTape?.Invoke();
        onModuleApplied?.Invoke("TAPEPORT");
        var savedInput = devices.Cia1Input;
        if (savedInput is not null)
            memory.RestoreKeyboardRows(savedInput.Rows.AsSpan(), restorePressed: false);
        onModuleApplied?.Invoke("KEYBOARD");
        if (savedInput is not null)
            memory.RestoreNativeJoystick(firstPort: true, savedInput.Port1, state.DigitalPorts?.Port1Connected);
        onModuleApplied?.Invoke("JOYPORT1");
        if (savedInput is not null)
            memory.RestoreNativeJoystick(firstPort: false, savedInput.Port2, state.DigitalPorts?.Port2Connected);
        onModuleApplied?.Invoke("JOYPORT2");
        applyUserPort?.Invoke();
        onModuleApplied?.Invoke("USERPORT");
    }
}
