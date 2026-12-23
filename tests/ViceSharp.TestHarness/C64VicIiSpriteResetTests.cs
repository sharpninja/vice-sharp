using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-VIC-010 ac-04/ac-07 and FR-MOS6510-TIMING-001.
/// Pins native sprite-fetch state at initialization and the actual warm
/// and power-cycle reset boundary on both PAL VIC-II revisions.
/// </summary>
public sealed class C64VicIiSpriteResetTests
{
    private const string EmptyControls = "000000000000000000000000000000000000000000000000000000000000000000";
    private const string DormantControls = "2A1015000000000000000000000000180100001403050206070800000000000009";
    private const string ExpandedControls = "2A1015000000000000000000000000180101011403050206070800000000000009";

    private static readonly byte[] SpriteRegisters =
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
        0x15, 0x17, 0x18, 0x1B, 0x1C, 0x1D, 0x25, 0x26, 0x27, 0x28, 0x29,
        0x2A, 0x2B, 0x2C, 0x2D, 0x2E
    ];

    private readonly record struct State(
        int Line, int Cycle, int Dma, int Display, string Registers,
        int X, int OtherX, int Pointer, int Mc, int McBase, uint Data, int Expansion);

    private static readonly State Cold = new(0, 6, 0, 0, EmptyControls, 0, 0, 0, 0, 0, 0, 0xFF);

    private static State Before(bool expanded) => expanded
        ? new(17, 10, 1, 1, ExpandedControls, 298, 21, 128, 3, 0, 0x010203, 0xFE)
        : new(17, 10, 0, 0, DormantControls, 298, 21, 128, 0, 0, 0xFF00FF, 0xFF);

    private static State After(bool expanded, bool powerCycle)
    {
        var resumed = Before(expanded) with { Line = 0, Cycle = 6 };
        return powerCycle
            ? resumed with { Registers = EmptyControls, X = 0, OtherX = 0, Expansion = 0xFF }
            : resumed;
    }

    /// <summary>
    /// FR-VIC-010 ac-04/ac-07. Use case: Reset a stopped or active
    /// expanded sprite. Acceptance: The native before and after state
    /// distinguishes warm reset from zero-valued power-cycle stores.
    /// Reject early counter reset, lost DMA, altered registers and an
    /// expansion flag initialized to the wrong level.
    /// </summary>
    [Theory]
    [InlineData(false, false, DormantControls, 0, 0, 0xFF00FFu, 0xFF)]
    [InlineData(false, true, EmptyControls, 0, 0, 0xFF00FFu, 0xFF)]
    [InlineData(true, false, ExpandedControls, 1, 3, 0x010203u, 0xFE)]
    [InlineData(true, true, EmptyControls, 1, 3, 0x010203u, 0xFF)]
    public void Mocks_discriminate_sprite_init_and_reset(
        bool expanded, bool powerCycle, string registers, int mask, int mc, uint data, int expansion)
    {
        var observedCold = new State(0, 6, 0, 0, EmptyControls, 0, 0, 0, 0, 0, 0, 255);
        var observedBefore = new State(17, 10, mask, mask, expanded ? ExpandedControls : DormantControls,
            298, 21, 128, mc, 0, data, expanded ? 254 : 255);
        var observedAfter = new State(0, 6, mask, mask, registers,
            powerCycle ? 0 : 298, powerCycle ? 0 : 21, 128, mc, 0, data, expansion);
        AssertPath(expanded, powerCycle, observedCold, observedBefore, observedAfter);

        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold with { Expansion = 0 }, observedBefore, observedAfter));
        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold, observedBefore, observedAfter with { Pointer = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold, observedBefore, observedAfter with { Dma = mask ^ 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold, observedBefore, observedAfter with { Registers = powerCycle ? ExpandedControls : EmptyControls }));
        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold, observedBefore, observedAfter with { Data = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertPath(expanded, powerCycle,
            observedCold, observedBefore, observedAfter with { Cycle = 7 }));
    }

    /// <summary>
    /// FR-VIC-010 ac-04/ac-07. Use case: Start a PAL machine and stage
    /// the documented native sprite and register inputs. Acceptance:
    /// The real machine matches the required state before and after
    /// each actual reset, with every active DMA lane retained.
    /// 2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Set the inactive
    /// fetch source before capturing the latch retained by either reset.
    /// </summary>
    [Theory]
    [InlineData("c64", false, false)]
    [InlineData("c64", false, true)]
    [InlineData("c64", true, false)]
    [InlineData("c64", true, true)]
    [InlineData("c64c", false, false)]
    [InlineData("c64c", false, true)]
    [InlineData("c64c", true, false)]
    [InlineData("c64c", true, true)]
    public void Real_board_retains_native_sprite_reset_state(string model, bool expanded, bool powerCycle)
    {
        var machine = MachineTestFactory.CreateC64Machine(model);
        var vic = Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        var cold = Capture(vic);
        machine.Clock.Unregister(Assert.IsAssignableFrom<IClockedDevice>(machine.Devices.GetByRole(DeviceRole.Cpu)));
        var bus = machine.Bus;
        bus.Write(0x3FFF, 0);
        bus.Write(0x07F8, 0x80);
        bus.Write(0x2000, 1);
        bus.Write(0x2001, 2);
        bus.Write(0x2002, 3);
        (int Gate, ushort Address, byte Value)[] stores =
        [
            (13, 0xD011, 0), (19, 0xD018, 0x14), (25, 0xD001, 16), (31, 0xD000, 42),
            (37, 0xD010, 1), (43, 0xD002, 21), (49, 0xD00F, 24), (55, 0xD01B, 3),
            (61, 0xD01C, 5), (67, 0xD01D, 2), (73, 0xD025, 6), (79, 0xD026, 7),
            (85, 0xD027, 8), (91, 0xD02E, 9), (97, 0xD017, (byte)(expanded ? 1 : 0)),
            (101, 0xD015, (byte)(expanded ? 1 : 0))
        ];
        foreach (var (gate, address, value) in stores)
        {
            machine.Clock.Step(gate - RasterClock(vic));
            bus.Write(address, value);
        }
        machine.Clock.Step(1081 - RasterClock(vic));
        var before = Capture(vic);
        var priorLanes = vic.CaptureSprites();
        if (powerCycle)
            machine.Reset();
        else
            machine.WarmReset();
        var after = Capture(vic);
        AssertPath(expanded, powerCycle, cold, before, after);

        var retained = vic.CaptureSprites();
        for (var i = 0; i < retained.Length; i++)
        {
            Assert.Equal(priorLanes[i].Pointer, retained[i].Pointer);
            Assert.Equal(priorLanes[i].Mc, retained[i].Mc);
            Assert.Equal(priorLanes[i].McBase, retained[i].McBase);
            Assert.Equal(priorLanes[i].Data, retained[i].Data);
        }
    }

    private static int RasterClock(Mos6569 vic) => vic.CurrentRasterLine * vic.CyclesPerLine + vic.RasterX;

    private static State Capture(Mos6569 vic)
    {
        var state = vic.CaptureSnapshotState();
        var controls = SpriteRegisters.Select(address => state.Registers[address]).ToArray();
        var sprites = vic.CaptureSprites();
        var expansion = 0;
        for (var i = 0; i < sprites.Length; i++)
        {
            if (sprites[i].ExpFlop)
                expansion |= 1 << i;
        }
        var first = sprites[0];
        return new(state.RasterLine, state.InLineCycle, state.SpriteDmaActiveMask,
            vic.CaptureRendering().SpriteDisplay, Convert.ToHexString(controls),
            first.X, sprites[1].X, first.Pointer, first.Mc, first.McBase, first.Data, expansion);
    }

    private static void AssertPath(bool expanded, bool powerCycle, State cold, State before, State after)
    {
        State[] expected = [Cold, Before(expanded), After(expanded, powerCycle)];
        State[] actual = [cold, before, after];
        Assert.Equal(expected, actual);
    }
}
