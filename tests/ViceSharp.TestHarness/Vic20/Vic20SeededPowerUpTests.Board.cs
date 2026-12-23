using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Vic20;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20SeededPowerUpTests
{
    /// <summary>
    /// 2026-12-19, TR-DET-001/ac-vic20-seeded-power-up-ram. Observe board
    /// power-up, managed replay, and native RAM import at the production seams.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Managed_board_matches_native_seeded_fill(string model)
    {
        var board = BuildBoard(model);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var ram = Assert.IsType<Vic20SystemRam>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var initial = ReadImage(ram);
        board.Bus.Write(0x0338, 0x45);
        board.Reset();
        var sameClock = ReadImage(ram);
        var clockPayload = clock.CaptureSnapshot();
        var snapshots = new RuntimeSnapshotStore();
        var checkpoint = snapshots.Capture(board);

        clock.RestoreLegacyPosition(NextPowerClock);
        board.Reset();
        var next = ReadImage(ram);

        clock.RestoreSnapshot(clockPayload);
        Assert.Equal(InitialContinuation, ram.CapturePowerState()?.State);
        snapshots.Restore(board, checkpoint);
        var restored = ReadImage(ram);
        clock.RestoreLegacyPosition(NextPowerClock);
        board.Reset();
        var repeated = ReadImage(ram);

        // Model the VIC20MEM restore with all RAM blocks present. Stock VSF
        // restores those bytes but carries no lib.c state or power-up clock.
        ram.RestoreNativeRam(Vic20RamBlocks.All, initial.Ram);
        var stock = ReadImage(ram);

        var observed = ObserveGuestRamRead(model);
        AssertRun(model, new(model, initial, sameClock, next, restored, repeated, stock, observed));
    }

    /// <summary>
    /// 2026-12-19, ac-vic20-seeded-power-up-ram. Execute the same mapped LDA
    /// in isolation at VICE's source clock, with a three-byte portable ROM fixture.
    /// </summary>
    private static (long Clock, ushort Address, byte Data) ObserveGuestRamRead(string model)
    {
        IMachine? active = null;
        var observed = new List<(long Clock, ushort Address, byte Data)>();
        var board = BuildBoard(model, bus => new C64CpuBusCapture(bus, transfer =>
        {
            if (!transfer.IsWrite && transfer.Address == 0x0338)
                observed.Add((active!.Clock.TotalCycles, transfer.Address, transfer.Data));
        }));
        active = board;
        Assert.IsType<SystemClock>(board.Clock).RestoreLegacyPosition(1125);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        cpu.SetNextInstructionAddress(0xFD95);
        cpu.X = 0x38;
        board.Clock.Step(4);
        return Assert.Single(observed);
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Read physical RAM and continuation without a guest access.</summary>
    private static Image ReadImage(Vic20SystemRam ram)
    {
        var power = ram.CapturePowerState() ?? throw new InvalidOperationException("The VIC-20 is missing its power context.");
        return new(ram.Span.ToArray(), power.Seed, power.State, power.LastPowerClock);
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Bind a stock model with VICE seed 1 and fixture KERNAL.</summary>
    private static IMachine BuildBoard(string model, Func<IBus, IBus>? decorate = null)
    {
        var stock = Vic20MachineProfiles.Resolve(model);
        var core = Vic20SystemCoreDefinition.Unexpanded(stock.DefaultDriveModel, stock.DefaultDriveDosRomName)
            with { StartupRandomSeed = 1 };
        var profile = new Vic20MachineProfile(stock.Id, stock.DisplayName, stock.Aliases, stock.NominalClockHz,
            stock.VideoStandard, stock.CyclesPerLine, stock.RasterLines, stock.Vic, stock.RomSet,
            stock.BasicRomName, stock.KernalRomName, stock.CharacterRomName, CoreDefinition: core);
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0x1FFC] = 0x22;
        kernal[0x1FFD] = 0xFD;
        kernal[0x1D95] = 0xBD;
        kernal[0x1D97] = 0x03;
        var roms = Substitute.For<IRomProvider>();
        roms.IsAvailable(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        roms.LoadRom(profile.KernalRomName, Arg.Any<string>()).Returns(new ReadOnlyMemory<byte>(kernal));
        roms.LoadRom(profile.BasicRomName, Arg.Any<string>()).Returns(new ReadOnlyMemory<byte>(new byte[Vic20ViceRomNames.BasicRomSize]));
        roms.LoadRom(profile.CharacterRomName, Arg.Any<string>()).Returns(new ReadOnlyMemory<byte>(new byte[Vic20ViceRomNames.CharacterRomSize]));
        return new ArchitectureBuilder(roms).BuildVic20Machine(new Vic20Descriptor(profile), decorate, usePackedKernalFetch: false);
    }
}
