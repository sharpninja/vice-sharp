namespace ViceSharp.TestHarness.Vic20;

using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Core.Vic20;
using Xunit;
using Xunit.Sdk;

/// <summary>Checks the pinned VICE CPU and video data latches for the VIC-20's uninstalled BLK0 window.</summary>
/// <remarks>2026-12-18: FR-VIC20-002/ac-blk0-open-video-bus, pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075.</remarks>
public sealed class Vic20OpenBlockZeroTests
{
    private sealed record BusObservation(byte? Value, byte CpuData, byte VideoData, byte VideoHigh);

    /// <summary>Checks the oracle assertions with scripted transfers before binding them to a machine.</summary>
    [Fact]
    public void BlockZeroAssertionsDetectWrongLatchSideEffects()
    {
        BusObservation[] scripted =
        [
            new(0x53, 0xA6, 0x53, 0x07),
            new(0x53, 0x53, 0x53, 0x0D),
            new(null, 0x87, 0x87, 0x0D),
            new(0xAC, 0xAC, 0xAC, 0x0D),
        ];
        AssertTransfers(scripted, writesDoNotStick: true);

        Assert.ThrowsAny<XunitException>(() => AssertTransfers(scripted, writesDoNotStick: false));
        for (int index = 0; index < scripted.Length; index++)
        {
            foreach (var wrong in new[]
            {
                scripted[index] with { Value = 0 },
                scripted[index] with { CpuData = 0 },
                scripted[index] with { VideoData = 0 },
                scripted[index] with { VideoHigh = 0 },
            })
            {
                var corrupt = scripted.ToArray();
                corrupt[index] = wrong;
                Assert.ThrowsAny<XunitException>(() => AssertTransfers(corrupt, writesDoNotStick: true));
            }
        }
    }

    /// <summary>Checks both bounds of the uninstalled BLK0 window on each video standard.</summary>
    /// <param name="model">The VIC-20 model selector.</param>
    /// <param name="address">The start or end of BLK0.</param>
    [Theory]
    [InlineData("vic20", 0x0400)]
    [InlineData("vic20", 0x0FFF)]
    [InlineData("vic20ntsc", 0x0400)]
    [InlineData("vic20ntsc", 0x0FFF)]
    public void OpenBlockZeroUsesVideoDataAndSamplesColorOnRead(string model, ushort address)
    {
        var machine = MachineTestFactory.CreateVic20Machine(model);
        var bus = Assert.IsType<BasicBus>(machine.Bus);
        var ram = Assert.Single(machine.Devices.GetAll<Vic20SystemRam>());
        byte original = ram.Span[address];
        bus.Write((ushort)(Vic20ColorRam.StartAddress + (address & 0x03FF)), 0x0D);
        bus.Write(0x2000, 0xA6);
        bus.NoteVicDisplayFetch(0x53, 0x07);

        BusObservation Observe(byte? value) => new(value, bus.LastBusValue, bus.VBusLastData, bus.Vic20VideoBusHigh);

        var peek = Observe(bus.Peek(address));
        var read = Observe(bus.Read(address));
        bus.Write(address, 0x87);
        var write = Observe(null);
        bus.NoteVicDisplayFetch(0xAC, 0x05);
        var afterVideoFetch = Observe(bus.Read(address));

        AssertTransfers([peek, read, write, afterVideoFetch], ram.Span[address] == original);
    }

    /// <summary>Checks that installed BLK0 RAM remains the CPU address owner.</summary>
    [Fact]
    public void InstalledBlockZeroStillRetainsWrites()
    {
        var descriptor = new Vic20Descriptor().WithExpansion(Vic20Expansion.Exp3K);
        var bus = Assert.IsType<BasicBus>(MachineTestFactory.CreateVic20Machine(descriptor).Bus);
        bus.Write(0x0400, 0x42);
        bus.NoteVicDisplayFetch(0xAC, 0x05);
        Assert.Equal(0x42, bus.Read(0x0400));
    }

    /// <summary>Applies the source-derived assertions to either scripted or production transfers.</summary>
    private static void AssertTransfers(IReadOnlyList<BusObservation> actual, bool writesDoNotStick)
    {
        BusObservation[] expected =
        [
            new(0x53, 0xA6, 0x53, 0x07),
            new(0x53, 0x53, 0x53, 0x0D),
            new(null, 0x87, 0x87, 0x0D),
            new(0xAC, 0xAC, 0xAC, 0x0D),
        ];
        Assert.Equal(expected, actual);
        Assert.True(writesDoNotStick);
    }
}
