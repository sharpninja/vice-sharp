namespace ViceSharp.TestHarness.Vic20;

using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Core.Vic20;
using Xunit;
using Xunit.Sdk;

/// <summary>Checks CPU access to VIC-20 video-bus RAM and unclaimed I/O against the pinned VICE latch rules.</summary>
/// <remarks>2026-12-18: FR-VIC20-002/ac-cpu-video-latch-refresh.</remarks>
public sealed class Vic20CpuVideoBusTests
{
    private sealed record Latches(byte CpuData, byte VideoData, byte VideoHigh);

    /// <summary>Proves that the shared assertions reject stale latches and peek side effects.</summary>
    [Fact]
    public void CpuTransferAssertionsRejectStaleVideoLatches()
    {
        var peek = new Latches(0xA6, 0x53, 0x07);
        var read = new Latches(0x42, 0x42, 0x0D);
        var write = new Latches(0x87, 0x87, 0x0D);
        AssertTransfer(0x42, peek, read, write);
        Assert.ThrowsAny<XunitException>(() => AssertTransfer(0x42, read, read, write));
        Assert.ThrowsAny<XunitException>(() => AssertTransfer(0x42, peek, read with { VideoHigh = 0x07 }, write));
        Assert.ThrowsAny<XunitException>(() => AssertTransfer(0x42, peek, read with { VideoData = 0x53 }, write));
        Assert.ThrowsAny<XunitException>(() => AssertTransfer(0x42, peek, read, write with { VideoData = 0x42 }));
        Assert.ThrowsAny<XunitException>(() => AssertTransfer(0x42, peek, read, write with { VideoHigh = 0x08 }));
    }

    /// <summary>Checks mapped RAM, character ROM, and unclaimed I/O on PAL and NTSC without advancing the CPU.</summary>
    /// <param name="model">The VIC-20 model selector.</param>
    /// <param name="address">The CPU address being checked.</param>
    /// <param name="expected">The CPU read value for the selected physical mapping.</param>
    [Theory]
    [InlineData("vic20", 0x0001, 0x42)]
    [InlineData("vic20ntsc", 0x0201, 0x42)]
    [InlineData("vic20", 0x0401, 0x42)]
    [InlineData("vic20ntsc", 0x1001, 0x42)]
    [InlineData("vic20", 0x8001, 0x22)]
    [InlineData("vic20ntsc", 0x9101, 0xA6)]
    [InlineData("vic20", 0x9801, 0xA6)]
    [InlineData("vic20ntsc", 0x9C01, 0xA6)]
    public void CpuReadsSampleColorAndWritesPreserveTheHighLatch(string model, ushort address, byte expected)
    {
        var descriptor = new Vic20Descriptor(model).WithExpansion(Vic20Expansion.Exp3K);
        var bus = Assert.IsType<BasicBus>(MachineTestFactory.CreateVic20Machine(descriptor).Bus);
        if (address <= 0x1FFF)
            bus.Write(address, 0x42);
        bus.Write((ushort)(Vic20ColorRam.StartAddress + (address & 0x03FF)), 0x0D);
        bus.Write(0x2000, 0xA6);
        bus.NoteVicDisplayFetch(0x53, 0x07);
        Latches Observe() => new(bus.LastBusValue, bus.VBusLastData, bus.Vic20VideoBusHigh);

        Assert.Equal(expected, bus.Peek(address));
        var peek = Observe();
        Assert.Equal(expected, bus.Read(address));
        var read = Observe();
        bus.Write(address, 0x87);
        AssertTransfer(expected, peek, read, Observe());
    }

    /// <summary>Applies the pinned VICE latch assertions to scripted and machine observations.</summary>
    private static void AssertTransfer(byte readValue, Latches peek, Latches read, Latches write)
    {
        Assert.Equal(new Latches(0xA6, 0x53, 0x07), peek);
        Assert.Equal(new Latches(readValue, readValue, 0x0D), read);
        Assert.Equal(new Latches(0x87, 0x87, 0x0D), write);
    }
}
