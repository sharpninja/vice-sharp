using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Snapshots;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7.
/// The CIA timer owns its selected Port B bit in both CIA revisions.
/// </summary>
public sealed class C64CiaTimerPortBTests
{
    /// <summary>
    /// Use case: Port output mock rejects dropped pulse inverted toggle and gpio override.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7.
    /// A two-count latch underflows on gates four and seven. VICE's
    /// ciacore.c:745-782,1014-1017,1068-1071,1187-1210 selects the pin level.
    /// </summary>
    [Fact]
    public void Port_output_mock_rejects_dropped_pulse_inverted_toggle_and_gpio_override()
    {
        var native = new OutputWindow(
            [false, false, false, false, true, false, false, true],
            [true, true, true, true, false, false, false, true],
            [0xbf, 0xff, 0xbf, 0xff]);
        AssertOutput(native, 0x40);
        Reject(native with { Pulse = [false, false, false, false, false, false, false, true] });
        Reject(native with { Pulse = [false, false, false, false, true, true, false, true] });
        Reject(native with { Toggle = [false, false, false, false, true, true, true, false] });
        Reject(native with { Published = [0xff, 0xff, 0xbf, 0xff] });
        Reject(native with { Published = [0xbf, 0xff, 0xbf] });

        static void Reject(OutputWindow bad) => Assert.ThrowsAny<XunitException>(() => AssertOutput(bad, 0x40));
    }

    /// <summary>
    /// Use case: Timer owns the port b pin with pinned pulse and toggle timing.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Read the mapped PRB,
    /// test the driven port update callbacks and distinguish pulse from toggle.
    /// </summary>
    [Theory]
    [InlineData(Mos6526.ChipRevision.Mos6526, 0xdc00, false)]
    [InlineData(Mos6526.ChipRevision.Mos6526, 0xdc00, true)]
    [InlineData(Mos6526.ChipRevision.Mos6526, 0xdd00, false)]
    [InlineData(Mos6526.ChipRevision.Mos6526, 0xdd00, true)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, 0xdc00, false)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, 0xdc00, true)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, 0xdd00, false)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, 0xdd00, true)]
    public void Timer_owns_the_port_b_pin_with_pinned_pulse_and_toggle_timing(
        Mos6526.ChipRevision revision, ushort address, bool timerB)
    {
        byte mask = timerB ? (byte)0x80 : (byte)0x40;
        ushort port = (ushort)(address + 1);
        ushort direction = (ushort)(address + 3);
        ushort control = (ushort)(address + (timerB ? 15 : 14));
        var (pulseBus, pulse) = SetUp(revision, address, timerB);
        pulse.PortBInput = () => 0xff;
        var published = new List<byte>();
        pulse.PortBOutputChanged = published.Add;
        pulseBus.Write(control, 0x02);
        Assert.Equal(0, pulseBus.Read(port) & mask);
        pulseBus.Write(control, 0x03);

        var pulseLevels = new bool[8];
        for (int gate = 0; gate < pulseLevels.Length; gate++)
        {
            if (gate != 0)
                pulse.Tick();
            pulseLevels[gate] = (pulseBus.Read(port) & mask) != 0;
            Assert.Equal(pulseBus.Read(port), pulseBus.Peek(port));
            if (gate == 4)
            {
                _ = pulseBus.Read((ushort)(address + 13));
                Assert.Equal(mask, pulseBus.Read(port) & mask);
                pulseBus.Write(port, 0xa5);
            }
            if (gate == 5)
                pulseBus.Write(direction, 0);
        }
        pulseBus.Write(control, 0x01);
        Assert.Equal(mask, pulseBus.Read(port) & mask);

        var (toggleBus, toggle) = SetUp(revision, address, timerB);
        toggle.PortBInput = () => (byte)~mask;
        toggleBus.Write(control, 0x07);
        var toggleLevels = new bool[8];
        for (int gate = 0; gate < toggleLevels.Length; gate++)
        {
            if (gate != 0)
                toggle.Tick();
            toggleLevels[gate] = (toggleBus.Read(port) & mask) != 0;
        }
        toggleBus.Write(control, 0x05);
        Assert.Equal(0, toggleBus.Read(port) & mask);
        AssertOutput(new(pulseLevels, toggleLevels, published.ToArray()), mask);
    }

    /// <summary>
    /// Use case: Execution image restores pulse and hidden toggle level.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7 and FR-SNP-003.
    /// Capture on a timer pulse and replay the pulse and associated toggle.
    /// </summary>
    [Fact]
    public void Execution_image_restores_pulse_and_hidden_toggle_level()
    {
        var board = C64ViceStartupTests.CreateMachine("c64c", 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var bus = board.Bus;
        bus.Write(0xdc04, 2);
        bus.Write(0xdc05, 0);
        bus.Write(0xdc0e, 0x03);
        clock.Step(4);
        Assert.Equal(0x40, bus.Read(0xdc01) & 0x40);
        var image = C64ChipExecutionImage.Capture(board);
        clock.Step(3);
        bus.Write(0xdc0e, 0x07);
        Assert.Equal(0x40, bus.Read(0xdc01) & 0x40);

        image.Restore(board);
        Assert.Equal(0x40, bus.Read(0xdc01) & 0x40);
        bus.Write(0xdc0e, 0x07);
        Assert.Equal(0, bus.Read(0xdc01) & 0x40);
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Isolate the mapped timer and PRB on a CIA bus.</summary>
    private static (BasicBus Bus, Mos6526 Chip) SetUp(Mos6526.ChipRevision revision, ushort address, bool timerB)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var chip = new Mos6526(bus, irq) { BaseAddress = address, Revision = revision };
        chip.Reset();
        bus.RegisterDevice(chip);
        int low = address + (timerB ? 6 : 4);
        bus.Write((ushort)low, 2);
        bus.Write((ushort)(low + 1), 0);
        return (bus, chip);
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-output-pb6-pb7. Check the exact gate and callback sequences.</summary>
    private static void AssertOutput(OutputWindow actual, byte mask)
    {
        Assert.Equal([false, false, false, false, true, false, false, true], actual.Pulse);
        Assert.Equal([true, true, true, true, false, false, false, true], actual.Toggle);
        byte low = (byte)~mask;
        Assert.Equal([low, (byte)0xff, low, (byte)0xff], actual.Published);
    }

    private sealed record OutputWindow(bool[] Pulse, bool[] Toggle, byte[] Published);
}
