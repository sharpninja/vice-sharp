using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using static ViceSharp.TestHarness.Vic20.Vic20NativeSnapshotStagingTests;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20LiveViaInterruptTests
{
    /// <summary>
    /// 2026-12-19, ac-vic20-live-via-timer1-interrupt. Test the real machine
    /// with the mock-proven assertions for the VIA-latched timestamp and entry.
    /// </summary>
    [Theory]
    [InlineData("vic20", false)]
    [InlineData("vic20", true)]
    [InlineData("vic20ntsc", false)]
    [InlineData("vic20ntsc", true)]
    public void Board_matches_xvic_timer_interrupt_entry(string model, bool nmi)
    {
        var busTransfers = new List<CheckpointTransfer>();
        var builder = new ArchitectureBuilder(CreateFixtureRoms());
        var machine = builder.BuildVic20Machine(new Vic20Descriptor(model),
            bus => new CheckpointBusCapture(bus, busTransfers.Add), usePackedKernalFetch: false);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var probe = new CheckpointPhi2Registers(clock, cpu);
        clock.Register(probe);
        for (var step = 0; step < 4; step++)
            clock.Step();
        Assert.Equal(8L, clock.TotalCycles);
        InstallTimerProgram(machine.Bus, cpu, nmi);

        var sourceClock = 0;
        var captured = new List<ObservedClock>();
        while (clock.TotalCycles < 66)
        {
            busTransfers.Clear();
            clock.Step();
            var timing = clock.CaptureInterruptTiming();
            if (sourceClock == 0)
            {
                if (nmi && timing.VicNmiAssertionClock is { } nmiSource)
                    sourceClock = checked((int)nmiSource);
                else if (!nmi && timing.IrqAssertCycle != long.MaxValue)
                    sourceClock = checked((int)timing.IrqAssertCycle);
            }

            if (clock.TotalCycles < 55)
                continue;

            Assert.Equal(clock.TotalCycles, probe.Clock);
            var transfer = Assert.Single(busTransfers);
            var registers = probe.Registers;
            var kind = transfer.IsWrite ? TransferKind.Write : transfer.IsDummy ? TransferKind.DummyRead : TransferKind.Read;
            captured.Add(new((int)probe.Clock, (ushort)registers.Pc, (byte)registers.P, (byte)registers.Sp,
                kind, transfer.Address, transfer.Value));
        }
        AssertEntry(model, nmi, new(model, nmi, sourceClock, [.. captured]));
    }

    /// <summary>2026-12-19, ac-vic20-live-via-timer1-interrupt. Install the same timer stimulus as the xvic monitor.</summary>
    private static void InstallTimerProgram(IBus bus, Mos6502 cpu, bool nmi)
    {
        byte timer = nmi ? (byte)0x10 : (byte)0x20;
        byte[] program =
        [
            0x78, 0xA9, 0x7F, 0x8D, 0x1E, 0x91, 0x8D, 0x2E, 0x91,
            0xA9, 0, 0x8D, 0x1B, 0x91, 0x8D, 0x2B, 0x91,
            0xA9, 0xC0, 0x8D, (byte)(timer | 0x0E), 0x91,
            0xA9, 6, 0x8D, (byte)(timer | 4), 0x91,
            0xA9, 0, 0x8D, (byte)(timer | 5), 0x91,
            0x58, 0xEA, 0xEA, 0xEA, 0xEA, 0xEA, 0xEA, 0xEA, 0xEA, 0x4C, 0x29, 2
        ];
        for (var i = 0; i < program.Length; i++)
            bus.Write((ushort)(0x0200 + i), program[i]);
        cpu.A = cpu.X = cpu.Y = 0;
        cpu.S = 0xFF;
        cpu.P = 0x24;
        cpu.SetNextInstructionAddress(0x0200);
    }

    /// <summary>2026-12-19, ac-vic20-live-via-timer1-interrupt. Use only the pinned reset and vector bytes exercised by this test.</summary>
    private static IRomProvider CreateFixtureRoms()
    {
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0x1D22] = 0xA2;
        kernal[0x1D23] = 0xFF;
        kernal[0x1D24] = 0x78;
        kernal[0x1FFA] = 0xA9;
        kernal[0x1FFB] = 0xFE;
        kernal[0x1FFC] = 0x22;
        kernal[0x1FFD] = 0xFD;
        kernal[0x1FFE] = 0x72;
        kernal[0x1FFF] = 0xFF;
        kernal[0x1EA9] = 0x78;
        kernal[0x1F72] = 0x48;
        var roms = Substitute.For<IRomProvider>();
        foreach (var name in new[] { Vic20ViceRomNames.KernalPal, Vic20ViceRomNames.KernalNtsc })
        {
            roms.IsAvailable(name, Arg.Any<string>()).Returns(true);
            roms.LoadRom(name, Arg.Any<string>()).Returns(new ReadOnlyMemory<byte>(kernal));
        }
        roms.IsAvailable(Vic20ViceRomNames.Basic, Arg.Any<string>()).Returns(true);
        roms.LoadRom(Vic20ViceRomNames.Basic, Arg.Any<string>()).Returns(
            new ReadOnlyMemory<byte>(new byte[Vic20ViceRomNames.BasicRomSize]));
        roms.IsAvailable(Vic20ViceRomNames.Character, Arg.Any<string>()).Returns(true);
        roms.LoadRom(Vic20ViceRomNames.Character, Arg.Any<string>()).Returns(
            new ReadOnlyMemory<byte>(new byte[Vic20ViceRomNames.CharacterRomSize]));
        return roms;
    }
}
