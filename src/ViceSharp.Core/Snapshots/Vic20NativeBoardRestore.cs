using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Vic;
using ViceSharp.Core.Vic20;
using ViceSharp.Core.Wiring;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Transfer the available xvic
/// CPU, memory, VIA and input checkpoint without issuing mapped bus accesses.
/// </summary>
internal static class Vic20NativeBoardRestore
{
    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Pinned VICE interrupt.h IK_IRQ.</summary>
    private const uint ActiveIrq = 1u << 1;
    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. IK_IRQPEND, distinct from VIA2 assertion.</summary>
    private const uint PendingIrq = 1u << 6;
    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. IK_NMI, independent of the current VIA1 line.</summary>
    private const uint PendingNmi = 1u;
    // 2026-11-28, ac-vic20-native-maincpu-empty-trap. The VSF does
    // not include the host callback queue. Stock consumes the empty trap
    // before fetching the saved opcode on both retained READY checkpoints.
    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. IK_TRAP.</summary>
    private const uint HostTrap = 1u << 3;

    /// <summary>2026-11-27, ac-vic20-native-public-ready-restore. Separate the apply and captured rollback for the host transaction.</summary>
    internal readonly record struct PreparedBoard(Action Apply, Action Rollback);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Validate the board and
    /// checkpoint before changing it, then return the exact pre-apply state as
    /// a rollback action. The caller holds the stopped board's snapshot lock.
    /// 2026-11-27, ac-vic20-native-fsdrive-filename. Apply the serialized filename
    /// workspace between VIA2 and TAPEPORT and retain the live serial checkpoint.
    /// </summary>
    internal static Action Apply(IMachine machine, Vic20NativeSnapshotState source,
        Vic20NativeMemory memory, ImmutableArray<uint> rows, ImmutableArray<uint> columns, byte joyport,
        ImmutableArray<byte> visibleRaster, VirtualDriveServer.FilenameState filename, UserPortSelection? user = null,
        ImmutableArray<byte> standardCartridge = default)
    {
        var transfer = Prepare(machine, source, memory, rows, columns, joyport, visibleRaster, filename, user, standardCartridge);
        try
        {
            transfer.Apply();
        }
        catch
        {
            transfer.Rollback();
            throw;
        }
        return transfer.Rollback;
    }

    /// <summary>2026-11-27, ac-vic20-native-public-ready-restore. Preflight the host and the coordinated drive graph before mutating either.</summary>
    internal static PreparedBoard Prepare(IMachine machine, Vic20NativeSnapshotState source,
        Vic20NativeMemory memory, ImmutableArray<uint> rows, ImmutableArray<uint> columns, byte joyport,
        ImmutableArray<byte> visibleRaster, VirtualDriveServer.FilenameState filename, UserPortSelection? user = null,
        ImmutableArray<byte> standardCartridge = default)
    {
        var (registers, pipeline) = ValidateSource(source, joyport, filename);

        var target = ResolveTarget(machine);
        var (_, serial, userPort, _, _, _, _, _, vic, _, _, _, _) = target;

        var keyboardState = new Vic20KeyboardMatrix.Checkpoint(ProjectKeyboard(rows, columns),
            source.Joyport.Buttons, joyport == 1, source.Via2.OldPa, source.Via2.OldPb);
        var via1State = source.Via1.ProjectTimerAndPortCheckpoint(pipeline.Clk, "VIC-20 VIA1");
        var via2State = source.Via2.ProjectTimerAndPortCheckpoint(pipeline.Clk, "VIC-20 VIA2");
        if (via2State.IrqAsserted != ((pipeline.GlobalPendingInt & ActiveIrq) != 0))
            throw InvalidBoard("the CPU IRQ and VIA2 line disagree");
        var tape = machine.Devices.GetAll<Datasette>().SingleOrDefault();
        var tapeRead = machine.Devices.GetAll<DatasetteReadBinding>().SingleOrDefault();
        var applyTape = NativeDatasetteRestore.Prepare(source.Tape, source.TapePort, pipeline.Clk, tape, tapeRead,
            writePinHigh: (source.Via2.OldPb & 8) != 0);
        var applyUserPort = userPort.Prepare(user);
        var restoreUserPort = userPort.CaptureRollback();
        var (video, videoPipeline) = PrepareVideo(source.Video, pipeline.Clk, vic, visibleRaster);
        var rom = PrepareRoms(machine, serial, source.Rom);
        // 2026-11-28, ac-vic20-native-standard-cart. Preflight the real block port before restoring RAM.
        var cartPort = standardCartridge.IsDefault ? null : machine.Devices.GetAll<Vic20ExpansionCartPort>().SingleOrDefault();
        if (!standardCartridge.IsDefault && (cartPort is null || standardCartridge.Length is not (0x2000 or 0x4000 or 0x6000)))
            throw InvalidBoard("the target is missing the saved standard cartridge window");
        var restoreCartridge = cartPort?.CaptureAttachmentRollback();
        var rig = machine as CoordinatorMachine;
        var iec = rig?.IecBus as InterSystemBus;
        var drives = NativeIecDriveRestore.Prepare(rig, pipeline.Clk, source.DriveCpus);
        if (rig is not null && (iec is null || rig.Coordinator.Systems.Count - 1 != drives.Length
            || drives.Any(drive => drive.Mechanism is null) || (source.IecPulls & ~0x83) != 0))
            throw InvalidBoard("the saved true-drive topology or IEC state is unsupported");

        var rollback = CaptureRollback(target, rig, iec, drives, restoreUserPort, restoreCartridge, rom, tape, tapeRead);
        var apply = CreateApplyAction(target, rig, iec, source, memory, rom, cartPort, standardCartridge, video,
            videoPipeline, visibleRaster, via1State, via2State, registers, pipeline, drives, filename, applyTape,
            keyboardState, applyUserPort);
        return new(apply, rollback);
    }

    /// <summary>2026-11-27, ac-vic20-native-board-rom. Resolve the current CPU and VIC-I ROM overlays and capture all before applying any.</summary>
    /// <remarks>2026-12-22, ac-vic20-native-kernal-fetch-rom. Preflight and transact the independent CPU fetch view with the mapped ROM overlays.</remarks>
    private static (Action Apply, Action Rollback)? PrepareRoms(IMachine machine, Vic20SerialPort serial, NativeBoardRomImages? source)
    {
        if (source is null)
            return null;
        if (source.KernalFetch.IsDefault || source.KernalFetch.Length != NativeBoardRomImages.BasicAndKernalSize)
            throw InvalidBoard("the translated KERNAL ROM image is unavailable");

        var previousFetch = serial.NativeKernalFetch;
        var kernal = Prepare(DeviceRole.KernalRom, source.Kernal, NativeBoardRomImages.BasicAndKernalSize);
        var basic = Prepare(DeviceRole.BasicRom, source.Basic, NativeBoardRomImages.BasicAndKernalSize);
        var character = Prepare(DeviceRole.ChargenRom, source.Character, NativeBoardRomImages.CharacterSize);
        return (() =>
        {
            kernal.Apply();
            basic.Apply();
            character.Apply();
            serial.NativeKernalFetch = source.KernalFetch;
        }, () =>
        {
            kernal.Rollback();
            basic.Rollback();
            character.Rollback();
            serial.NativeKernalFetch = previousFetch;
        });

        (Action Apply, Action Rollback) Prepare(DeviceRole role, ImmutableArray<byte> image, int size)
        {
            if (image.IsDefault || image.Length != size || machine.Devices.GetByRole(role) is not RomDevice target)
                throw InvalidBoard($"the {role} image or ROM overlay is unavailable");
            var original = target.CaptureSnapshotContents();
            if (original.Length != size)
                throw InvalidBoard($"the {role} overlay has a different size");
            return (() => target.RestoreSnapshotContents(image.AsSpan()), () => target.RestoreSnapshotContents(original));
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Preflight the raster standard,
    /// timing, saved fetch cursor, palette-index canvas and scheduled light pen.
    /// 2026-12-22, ac-vic20-native-interlace-raster-resume. Accept the stock field and loaded screen height.
    /// </summary>
    private static (Vic20VideoLockstepState Video, Mos6561.RasterPipelineCheckpoint Pipeline) PrepareVideo(
        Vic20NativeVideoContinuation source, ulong clock, Mos6561 target, ImmutableArray<byte> visibleRaster)
    {
        var aux = source.Aux;
        int columns = target.IsNtsc ? 31 : 32;
        bool interlaced = aux.InterlaceEnabled == 1;
        int lineLimit = interlaced ? 263 : aux.ScreenHeight;
        bool validField = target.IsNtsc
            ? aux.InterlaceEnabled is 0 or 1 && aux.InterlaceField is 0 or 1
                && (interlaced ? aux.ScreenHeight is 261 or 262 or 263 : aux.ScreenHeight == 261 && aux.InterlaceField == 0)
            : aux.InterlaceEnabled == 0 && aux.InterlaceField == 0 && aux.ScreenHeight == target.TotalLines;
        if (source.Registers.IsDefaultOrEmpty || source.Registers.Length != 16
            || source.ColorBuffer.IsDefaultOrEmpty || source.ColorBuffer.Length != 32
            || source.GraphicsBuffer.IsDefaultOrEmpty || source.GraphicsBuffer.Length != 32
            || visibleRaster.IsDefaultOrEmpty || visibleRaster.Length != target.FrameWidth * target.FrameHeight
            || aux.CanvasWidth != target.FrameWidth || aux.LastLine - aux.FirstLine + 1 != target.FrameHeight
            || !validField || aux.FrameStart > clock || source.RasterLine >= lineLimit
            || source.RasterCycle >= target.CyclesPerLine
            || clock - aux.FrameStart != (ulong)(source.RasterLine * target.CyclesPerLine + source.RasterCycle)
            || source.Area > 3 || source.FetchState > 4 || source.TextCols > columns || source.TextLines > 63
            || aux.PendingTextCols > columns || aux.BufferOffset > columns
            || source.CharHeight is not (8 or 16) || aux.RowIncreaseLine != source.CharHeight
            || aux.LightPenXExtra > 1)
            throw InvalidBoard("the VIC-I snapshot is outside the supported raster geometry");

        var video = new Vic20VideoLockstepState
        {
            Cycle = (uint)clock,
            RasterLine = source.RasterLine,
            RasterCycle = source.RasterCycle,
            Area = source.Area,
            FetchState = source.FetchState,
            TextCols = source.TextCols,
            TextLines = source.TextLines,
            YCounter = source.YCounter,
            RowCounter = source.RowCounter,
            BlankThisLine = source.BlankThisLine,
            LineWasBlank = source.LineWasBlank,
            CharHeight = source.CharHeight,
            Memptr = source.Memptr,
            MemptrInc = source.MemptrInc,
            Regs = source.Registers.ToArray(),
            Cbuf = source.ColorBuffer.ToArray(),
            Gbuf = source.GraphicsBuffer.ToArray()
        };
        ulong? delay = aux.LightPenClock != ulong.MaxValue && aux.LightPenClock > clock ? aux.LightPenClock - clock : null;
        var pen = new Mos6561.LightPenCheckpoint(aux.LightPenLow != 0, aux.LightPenTriggered != 0,
            aux.LightPenX, aux.LightPenY, aux.LightPenXExtra, delay);
        var state = new Mos6561.RasterPipelineCheckpoint(aux.ScreenLatch, (int)aux.BufferOffset, (int)aux.PendingTextCols,
            aux.DisplayXStart, aux.DisplayXStop, source.TextCols == 0 ? 22 : source.TextCols,
            source.TextLines == 0 ? 23 : source.TextLines, pen, interlaced, aux.InterlaceField != 0, aux.ScreenHeight, aux.FrameStart);
        return (video, state);
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Verify both directions of the
    /// stock eight-by-eight matrix before adopting the rows used by the board.
    /// </summary>
    private static ImmutableArray<byte> ProjectKeyboard(ImmutableArray<uint> rows, ImmutableArray<uint> columns)
    {
        if (rows.IsDefaultOrEmpty || rows.Length != 16 || columns.IsDefaultOrEmpty || columns.Length != 8
            || rows.AsSpan(8, 8).ContainsAnyExcept(0U))
            throw InvalidBoard("the keyboard checkpoint is outside the VIC-20 matrix");

        Span<byte> projectedRows = stackalloc byte[8];
        for (var row = 0; row < projectedRows.Length; row++)
        {
            if (rows[row] > byte.MaxValue)
                throw InvalidBoard("the keyboard checkpoint has bits outside the VIC-20 matrix");
            projectedRows[row] = (byte)rows[row];
        }

        for (var column = 0; column < columns.Length; column++)
        {
            uint projectedColumn = 0;
            for (var row = 0; row < projectedRows.Length; row++)
                projectedColumn |= (uint)((projectedRows[row] >> column) & 1) << row;
            if (columns[column] != projectedColumn)
                throw InvalidBoard("the keyboard row and column checkpoints disagree");
        }

        return ImmutableArray.Create((ReadOnlySpan<byte>)projectedRows);
    }

    /// <summary>2026-11-28, ac-02. Report an unsupported transfer before any board mutation.</summary>
    private static ViceSnapshotCompatibilityException InvalidBoard(string reason) =>
        new(ViceSnapshotErrorCode.ManagedValidationFailed, $"The saved VIC-20 board cannot be installed because {reason}.");

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Stack-valued references to the original validated VIC-20 target.</summary>
    private readonly record struct BoardTarget(Vic20KeyboardMatrix Keyboard, Vic20SerialPort Serial, UserPortBinding UserPort,
        Mos6502 Cpu, SystemClock Clock, BasicBus Bus, Vic20SystemRam Ram, Vic20ColorRam ColorRam, Mos6561 Vic,
        Via6522 Via1, Via6522 Via2, InterruptLine Nmi, InterruptLine Irq);

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Preserve VIC-20 preflight, apply and rollback order.</summary>
    private static (MachineState Registers, NativeCpuPipelineState Pipeline) ValidateSource(Vic20NativeSnapshotState source,
        byte joyport, VirtualDriveServer.FilenameState filename)
    {
        var registers = source.Cpu;
        var pipeline = source.Pipeline;
        if (registers.Cycle < 0 || pipeline.Clk != (ulong)registers.Cycle
            || (pipeline.GlobalPendingInt & ~(ActiveIrq | PendingIrq | PendingNmi | HostTrap)) != 0
            || ((pipeline.GlobalPendingInt & (ActiveIrq | PendingIrq)) != 0 && pipeline.IrqClk > pipeline.Clk)
            || ((pipeline.GlobalPendingInt & PendingNmi) != 0 && pipeline.NmiClk > pipeline.Clk)
            || source.PhysicalRam.IsDefaultOrEmpty || source.PhysicalRam.Length != 0x10000
            || source.Joyport.Device != joyport || joyport > 1 || source.Joyport.Buttons > 0x1f)
            throw InvalidBoard("the CPU boundary, physical memory or joystick checkpoint is unsupported");
        if (filename.Buffer.IsDefault || filename.Buffer.Length != VirtualDriveServer.FilenameBufferLength
            || filename.Cursor >= VirtualDriveServer.FilenameBufferLength)
            throw InvalidBoard("the FSDRIVE filename checkpoint is outside the supported format");
        return (registers, pipeline);
    }


    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Preserve VIC-20 preflight, apply and rollback order.</summary>
    private static BoardTarget ResolveTarget(IMachine machine)
    {
        var keyboard = machine.Devices.GetAll<Vic20KeyboardMatrix>().SingleOrDefault();
        var serial = machine.Devices.GetAll<Vic20SerialPort>().SingleOrDefault();
        var userPort = machine.Devices.GetAll<UserPortBinding>().SingleOrDefault();
        if (machine.PrimaryCpu is not Mos6502 { ActiveCycleExecution: null } cpu
            || machine.Clock is not SystemClock clock || machine.Bus is not BasicBus bus
            || machine.Devices.GetByRole(DeviceRole.SystemRam) is not Vic20SystemRam ram
            || bus.FindAddressSpace<Vic20ColorRam>() is not { } colorRam
            || machine.Devices.GetByRole(DeviceRole.VideoChip) is not Mos6561 vic
            || machine.Devices.GetByRole(DeviceRole.Via1) is not Via6522 via1
            || machine.Devices.GetByRole(DeviceRole.Via2) is not Via6522 via2
            || via1.ConnectedLines.SingleOrDefault() is not InterruptLine nmi
            || via2.ConnectedLines.SingleOrDefault() is not InterruptLine irq
            || ReferenceEquals(nmi, irq) || keyboard is null || serial is null || userPort is null)
            throw InvalidBoard("the target is missing its VIC-20 devices");
        return new(keyboard, serial, userPort, cpu, clock, bus, ram, colorRam, vic, via1, via2, nmi, irq);
    }


    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Capture all rollback state in its original pre-apply order.</summary>
    private static Action CaptureRollback(BoardTarget target, CoordinatorMachine? rig, InterSystemBus? iec,
        NativeIecDriveRestore.PreparedDrive[] drives, Action restoreUserPort, Action? restoreCartridge,
        (Action Apply, Action Rollback)? rom, Datasette? tape, DatasetteReadBinding? tapeRead)
    {
        var (keyboard, serial, _, cpu, clock, bus, ram, colorRam, vic, via1, via2, _, _) = target;
        var restoreRam = ram.CaptureNativeRollback();
        var restoreBus = bus.CaptureDataRollback();
        var restoreCpu = cpu.CaptureExecutionRollback();
        var restoreClock = rig?.Coordinator.CaptureClockRollback() ?? clock.CaptureClockRollback();
        var restoreIec = iec?.CaptureRollback();
        var restoreDrives = drives.Select(drive => drive.CaptureRollback()).ToArray();
        var previousColor = colorRam.Span.ToArray();
        var previousVia1 = via1.CaptureCheckpoint();
        var previousVia2 = via2.CaptureCheckpoint();
        var previousSerial = serial.Traps.CaptureCheckpoint();
        var previousKeyboard = keyboard.CaptureCheckpoint();
        var restoreTape = tape?.CaptureNativeRestoreRollback();
        var restoreTapeRead = tapeRead?.CaptureNativeRestoreRollback();
        var restoreVideo = vic.CaptureNativeSnapshotRollback();
        Action restoreDevices = () =>
        {
            restoreUserPort();
            restoreRam();
            restoreCartridge?.Invoke();
            rom?.Rollback();
            previousColor.AsSpan().CopyTo(colorRam.Span);
            restoreBus();
            restoreCpu();
            via1.RestoreCheckpoint(previousVia1);
            via2.RestoreCheckpoint(previousVia2);
            serial.Traps.RestoreCheckpoint(previousSerial);
            keyboard.RestoreCheckpoint(previousKeyboard);
            restoreTape?.Invoke();
            restoreTapeRead?.Invoke();
            restoreVideo();
            foreach (var restoreDrive in restoreDrives)
                restoreDrive();
            restoreClock();
        };
        // 2026-12-16, TR-LOCKSTEP-VSF-001/ac-03. Restore IEC line latches after devices under the shared pause.
        return () => NativeIecDriveRestore.RestoreWithSynchronizationPaused(rig?.Coordinator, restoreIec, restoreDevices);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-02/ac-03. Apply the prepared VIC-20 board under the existing notification leases.</summary>
    private static Action CreateApplyAction(BoardTarget target, CoordinatorMachine? rig, InterSystemBus? iec,
        Vic20NativeSnapshotState source, Vic20NativeMemory memory, (Action Apply, Action Rollback)? rom,
        Vic20ExpansionCartPort? cartPort, ImmutableArray<byte> standardCartridge, Vic20VideoLockstepState video,
        Mos6561.RasterPipelineCheckpoint videoPipeline, ImmutableArray<byte> visibleRaster,
        Via6522.Checkpoint via1State, Via6522.Checkpoint via2State, MachineState registers, NativeCpuPipelineState pipeline,
        NativeIecDriveRestore.PreparedDrive[] drives, VirtualDriveServer.FilenameState filename,
        Action? applyTape, Vic20KeyboardMatrix.Checkpoint keyboardState, Action? applyUserPort)
    {
        var (keyboard, serial, _, cpu, clock, bus, ram, colorRam, vic, via1, via2, nmi, irq) = target;
        return ApplyBoard;

        void ApplyBoard()
        {
            using var synchronization = rig?.Coordinator.PausePeripheralSynchronization();
            using var notifications = iec?.PauseLineNotifications();
            var physical = source.PhysicalRam.AsSpan();
            ram.RestoreNativeRam(memory.Banks, physical);
            rom?.Apply();
            cartPort?.AttachStandardBlock(standardCartridge.AsSpan());
            physical.Slice(Vic20ColorRam.StartAddress, colorRam.Span.Length).CopyTo(colorRam.Span);
            bus.AdoptVic20BusLatches(memory.CpuLastData, memory.VicLastData, memory.VicLastHigh);
            vic.AdoptNativeSnapshot(video, videoPipeline, visibleRaster.AsSpan(), source.Video.DrawBanks);
            via1.RestoreCheckpoint(via1State);
            via2.RestoreCheckpoint(via2State);
            nmi.RestoreSource(via1, via1State.IrqAsserted);
            irq.RestoreSource(via2, via2State.IrqAsserted);
            cpu.AdoptNativeInstructionBoundary(registers.A, registers.X, registers.Y, registers.S,
                registers.P, registers.PC, pipeline.LastOpcodeInfo);
            clock.RestoreLegacyPosition(registers.Cycle);
            if (via2State.IrqAsserted)
                clock.AdoptInstructionCoreIrqClock((long)pipeline.IrqClk);
            else if ((pipeline.GlobalPendingInt & PendingIrq) != 0)
                clock.AdoptReleasedVicIrq(pipeline.IrqClk, source.IrqPendingDeadline, pipeline.LastOpcodeInfo);
            if ((pipeline.GlobalPendingInt & PendingNmi) != 0)
                clock.AdoptPendingVicNmi(pipeline.NmiClk);
            if (rig is not null)
                serial.RestoreNativeIecPulls(source.IecPulls);
            // 2026-12-16, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Share the per-drive apply sequence.
            NativeIecDriveRestore.ApplyPreparedDrives(drives);
            serial.Server.RestoreFilename(filename);
            applyTape?.Invoke();
            keyboard.RestoreCheckpoint(keyboardState);
            applyUserPort?.Invoke();
        }
    }
}
