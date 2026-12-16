using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.IEC;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback and ac-c64-iec-channel-rollback.
/// Pin the live virtual IEC state that must survive a failed native restore.
/// </summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64VirtualIecRollbackTests
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback. Physical drive and disk observations.</summary>
    private sealed record DriveObservation(bool SameDisk, byte DiskByte, byte SectorBuffer, bool Online, byte Track,
        bool Motor, long Rotation, long NextRotation, long RampingDriveAfterItsFirstRotation, string[] Pulls);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. KERNAL result and status bytes.</summary>
    private sealed record TrapObservation(bool FinishedName, (byte Data, byte Status) FirstOtherDriveByte,
        (byte Data, byte Status)[] SavedStream, (byte Data, byte Status) AfterEof);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback. Reject partial drive and media recovery.</summary>
    [Fact]
    public void Mock_drive_state_rejects_media_timer_and_line_loss()
    {
        var correct = new DriveObservation(true, 0x51, 0x74, true, 18, true, 2, 3, 2,
            ["ATN:IEC Drive 8", "CLK:external", "DATA:IEC Drive 8"]);
        AssertDrive(correct);
        Reject(correct with { SameDisk = false });
        Reject(correct with { DiskByte = 0x07 });
        Reject(correct with { SectorBuffer = 0 });
        Reject(correct with { Online = false });
        Reject(correct with { Track = 1 });
        Reject(correct with { Motor = false, Rotation = 0, NextRotation = 0 });
        Reject(correct with { RampingDriveAfterItsFirstRotation = 0 });
        Reject(correct with { Pulls = ["ATN:IEC Drive 8", "DATA:IEC Drive 8"] });
        Reject(correct with { Pulls = ["ATN:IEC Drive 9", "CLK:external", "DATA:IEC Drive 8"] });

        static void Reject(DriveObservation wrong) => Assert.ThrowsAny<XunitException>(() => AssertDrive(wrong));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. Reject resumed reads from a wrong cursor or disk.</summary>
    [Fact]
    public void Mock_trap_state_rejects_lost_names_and_reopened_streams()
    {
        var correct = new TrapObservation(true, (1, 0),
            [(0x07, 0), (0x08, 0), (0x0a, 0), (0, 0), (0x80, 0), (0, 0), (0, 0), (0, 0x40)], (0, 0x40));
        AssertTrap(correct);
        Reject(correct with { FinishedName = false });
        Reject(correct with { FirstOtherDriveByte = (0, 0x40) });
        Reject(correct with { SavedStream = [(0x01, 0), (0x08, 0), .. correct.SavedStream] });
        Reject(correct with { SavedStream = [(0x51, 0), .. correct.SavedStream[1..]] });
        Reject(correct with { SavedStream = [.. correct.SavedStream[..^1], (0, 0)] });
        Reject(correct with { AfterEof = (0, 0) });

        static void Reject(TrapObservation wrong) => Assert.ThrowsAny<XunitException>(() => AssertTrap(wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback and ac-c64-iec-channel-rollback.
    /// Fail a live apply after clearing both virtual drives and the trap.
    /// Resume the original ACPTR and unfinished filename across two drives.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    public void Failed_apply_restores_open_traps_and_virtual_drive_state()
    {
        var board = C64ViceStartupTests.CreateMachine("c64c", 1, (1 << 8) | (1 << 9));
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var trap = Assert.IsType<KernalSerialTrap>(memory.SerialTrap);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var drive8 = board.Devices.GetAll<IecDrive>().Single(drive => drive.DriveNumber == 8);
        var drive9 = board.Devices.GetAll<IecDrive>().Single(drive => drive.DriveNumber == 9);
        var iec = Assert.Single(board.Devices.GetAll<IecBusDevice>()).Bus;
        var other = iec.AttachEndpoint("external");
        other.Pull("CLK", true);
        var media = VirtualDriveServerTests.BuildDisk();
        drive8.InsertDisk(media.RawData);
        drive9.InsertDisk(media.RawData);
        BanachOpenRollbackIecStream(Command, Send, Receive);

        // The already open stream must keep its original bytes even though
        // the mounted disk changed before rollback capture.
        var originalDisk = Assert.IsType<D64Image>(drive8.DiskImage);
        originalDisk.WriteSectorByte(17, 0, 4, 0x51);
        drive8.SectorBuffer[0x22] = 0x74;
        drive8.SetAtn(true);
        drive8.SetData(true);
        drive8.SetMotor(true);
        drive9.SetMotor(true);
        Tick(drive8, 300002);
        Tick(drive9, 5);

        Command(0x29);
        Command(0xf3);
        Assert.True(Send((byte)'T'));
        Assert.True(Send((byte)'E'));

        var session = new EmulatorRuntimeSession("iec-rollback", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var starting = transaction.Begin(session);
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(starting, () => new C64VirtualIecRollback(board).Restore, ApplyThenFail,
                TestContext.Current.CancellationToken));
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.Equal(starting.Generation, session.SnapshotMutationGeneration);
        BanachObserveIecRollback(drive8, drive9, iec, originalDisk, Command, Send, Receive);

        void ApplyThenFail() => BanachApplyIecThenFail(originalDisk, drive8, drive9, trap);

        void Command(byte value) => BanachRollbackIecCommand(value, board, trap);

        bool Send(byte value) => BanachRollbackIecSend(value, board, trap);

        (byte Data, byte Status) Receive() => BanachRollbackIecReceive(board, trap, cpu);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback. Advance an isolated virtual motor.</summary>
    private static void Tick(IecDrive drive, int clocks)
    {
        for (int index = 0; index < clocks; index++)
            drive.Tick();
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-virtual-drive-rollback. Require every saved drive observation.</summary>
    private static void AssertDrive(DriveObservation actual)
    {
        Assert.True(actual.SameDisk);
        Assert.Equal(((byte)0x51, (byte)0x74, true, (byte)18, true),
            (actual.DiskByte, actual.SectorBuffer, actual.Online, actual.Track, actual.Motor));
        Assert.Equal((2L, 3L, 2L), (actual.Rotation, actual.NextRotation, actual.RampingDriveAfterItsFirstRotation));
        Assert.Equal(["ATN:IEC Drive 8", "CLK:external", "DATA:IEC Drive 8"], actual.Pulls);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-iec-channel-rollback. Compare the resumed ACPTR transcript.</summary>
    private static void AssertTrap(TrapObservation actual)
    {
        Assert.True(actual.FinishedName);
        Assert.Equal(((byte)1, (byte)0), actual.FirstOtherDriveByte);
        Assert.Equal<(byte, byte)>(
            [(0x07, 0), (0x08, 0), (0x0a, 0), (0, 0), (0x80, 0), (0, 0), (0, 0), (0, 0x40)], actual.SavedStream);
        Assert.Equal(((byte)0, (byte)0x40), actual.AfterEof);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="value">The existing value input.</param>
    /// <param name="board">The existing board input.</param>
    /// <param name="trap">The existing trap input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachRollbackIecCommand(byte value, IMachine board, KernalSerialTrap trap) {

            board.Bus.Write(0x95, value);
            Assert.Equal(0U, trap.DispatchRomTrap(0xed24));
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="value">The existing value input.</param>
    /// <param name="board">The existing board input.</param>
    /// <param name="trap">The existing trap input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static bool BanachRollbackIecSend(byte value, IMachine board, KernalSerialTrap trap) {

            board.Bus.Write(0x95, value);
            return trap.DispatchRomTrap(0xed41) == 0;
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="board">The existing board input.</param>
    /// <param name="trap">The existing trap input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static (byte Data, byte Status) BanachRollbackIecReceive(IMachine board, KernalSerialTrap trap, Mos6502 cpu) {

            board.Bus.Write(0x90, 0);
            Assert.Equal(0U, trap.DispatchRomTrap(0xee14));
            return (cpu.A, board.Bus.Peek(0x90));
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="originalDisk">The existing originalDisk input.</param>
    /// <param name="drive8">The existing drive8 input.</param>
    /// <param name="drive9">The existing drive9 input.</param>
    /// <param name="trap">The existing trap input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachApplyIecThenFail(D64Image originalDisk, IecDrive drive8, IecDrive drive9, KernalSerialTrap trap) {

            originalDisk.WriteSectorByte(17, 0, 4, 0xe7);
            drive8.EjectDisk();
            drive8.Reset();
            drive8.Detach();
            drive8.SetAtn(false);
            drive8.SetClock(true);
            drive8.SetData(false);
            drive8.SectorBuffer[0x22] = 0;
            drive9.EjectDisk();
            drive9.Reset();
            trap.Reset();
            throw new InvalidOperationException("Scripted failure after applying IEC media.");
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="drive8">The existing drive8 input.</param>
    /// <param name="drive9">The existing drive9 input.</param>
    /// <param name="iec">The existing iec input.</param>
    /// <param name="originalDisk">The existing originalDisk input.</param>
    /// <param name="Command">The existing Command input.</param>
    /// <param name="Send">The existing Send input.</param>
    /// <param name="Receive">The existing Receive input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachObserveIecRollback(IecDrive drive8, IecDrive drive9, IInterSystemBus iec, D64Image originalDisk, Action<byte> Command, Func<byte, bool> Send, Func<(byte Data, byte Status)> Receive) {

        long rotation = drive8.MotorRotationCycles;
        drive8.Tick();
        Tick(drive9, 299997);
        var lines = iec.Snapshot().Lines.SelectMany(line => line.Pullers.Select(puller => $"{line.Signal}:{puller}"))
            .OrderBy(pull => pull, StringComparer.Ordinal).ToArray();
        AssertDrive(new DriveObservation(ReferenceEquals(originalDisk, drive8.DiskImage),
            originalDisk.ReadSectorByte(17, 0, 4), drive8.SectorBuffer[0x22], drive8.IsOnline,
            drive8.CurrentTrack, drive8.MotorOn, rotation, drive8.MotorRotationCycles, drive9.MotorRotationCycles, lines));

        bool finishedName = Send((byte)'S') && Send((byte)'T');
        Command(0x3f);
        Command(0x49);
        Command(0x63);
        var otherFirst = Receive();
        Command(0x5f);
        Command(0x48);
        Command(0x60);
        var bytes = Enumerable.Range(0, 8).Select(_ => Receive()).ToArray();
        AssertTrap(new TrapObservation(finishedName, otherFirst, bytes, Receive()));

    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="Command">The existing Command input.</param>
    /// <param name="Send">The existing Send input.</param>
    /// <param name="Receive">The existing Receive input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachOpenRollbackIecStream(Action<byte> Command, Func<byte, bool> Send, Func<(byte Data, byte Status)> Receive) {

        Command(0x28);
        Command(0xf0);
        foreach (byte key in "TEST"u8)
            Assert.True(Send(key));
        Command(0x3f);
        Command(0x48);
        Command(0x60);
        Assert.Equal(((byte)1, (byte)0), Receive());
        Assert.Equal(((byte)8, (byte)0), Receive());
        Command(0x5f);

    }
}
