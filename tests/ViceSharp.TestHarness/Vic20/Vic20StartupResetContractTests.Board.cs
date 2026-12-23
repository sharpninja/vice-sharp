using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20StartupResetContractTests
{
    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001/ac-vic20-startup-reset-order and
    /// TEST-VICE-001/ac-vic20-startup-reset-order. Apply the mock-proven assertion
    /// to the normal board assembly path with portable KERNAL fixture bytes.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Board_startup_matches_pinned_reset_order(string model)
    {
        var transfers = new List<C64CpuBusTransfer>();
        var machine = new ArchitectureBuilder(StartupRoms()).BuildVic20Machine(
            new Vic20Descriptor(model), bus => new C64CpuBusCapture(bus, transfers.Add), usePackedKernalFetch: false);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var observations = new List<StartupCycle>(5);
        for (var step = 0; step < 5; step++)
        {
            machine.Clock.Step();
            var opcodeFetch = transfers.Exists(transfer => !transfer.IsWrite && transfer.Address == 0xFD22);
            observations.Add(new(machine.Clock.TotalCycles, opcodeFetch ? cpu.X : null, [.. transfers]));
            transfers.Clear();
        }
        AssertStartup(observations);
    }

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. Provide just the ROM windows and startup bytes used by the board.</summary>
    private static IRomProvider StartupRoms()
    {
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0x1FFC] = 0x22;
        kernal[0x1FFD] = 0xFD;
        kernal[0x1D22] = 0xA2;
        kernal[0x1D23] = 0xFF;
        kernal[0x1D24] = 0x78;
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
