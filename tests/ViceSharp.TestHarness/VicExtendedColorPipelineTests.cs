using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// FR-VIC-002/ac-ecm-background-color-lookup, FR-VIC-007/ac-pal-guest-color-store-draw-stage.
/// Verify the ECM color code and the piped write timing against pinned VICE's
/// vicii-draw-cycle.c draw_graphics and draw_colors_6569/8565.
/// </summary>
public sealed class VicExtendedColorPipelineTests
{
    private const byte OldColor = 3;
    private const byte NewColor = 7;

    /// <summary>
    /// FR-VIC-002/ac-ecm-background-color-lookup.
    /// Use case: Validate the independent assertions for a guest write to any ECM background register.
    /// Acceptance: Reject direct palette lookup, a wrong register selector, a premature update,
    /// and substitution of either PAL variant's first-pixel behavior for the other.
    /// </summary>
    /// <remarks>2026-12-15: Prove the source-derived ECM observations before changing the renderer.</remarks>
    [Fact]
    public void Ecm_contract_distinguishes_symbols_palette_stage_and_model()
    {
        foreach (byte register in new byte[] { 0x21, 0x22, 0x23, 0x24 })
        {
            foreach (bool colorLatency in new[] { true, false })
            {
                byte firstPixel = colorLatency ? OldColor : (byte)15;
                byte[] symbols = [register, register, register, register, register, register, register, register];
                byte[] pixels = [firstPixel, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor];
                AssertTransfer(register, colorLatency, symbols, OldColor, NewColor, pixels);

                byte[] resolvedSymbols = [NewColor, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor];
                Assert.NotNull(Record.Exception(() => AssertTransfer(register, colorLatency, resolvedSymbols, OldColor, NewColor, pixels)));

                byte[] wrongSelector = [.. symbols];
                wrongSelector[^1] = register == 0x24 ? (byte)0x21 : (byte)(register + 1);
                Assert.NotNull(Record.Exception(() => AssertTransfer(register, colorLatency, wrongSelector, OldColor, NewColor, pixels)));
                Assert.NotNull(Record.Exception(() => AssertTransfer(register, colorLatency, symbols, NewColor, NewColor, pixels)));
                Assert.NotNull(Record.Exception(() => AssertTransfer(register, colorLatency, symbols, OldColor, OldColor, pixels)));

                byte[] wrongModel = [.. pixels];
                wrongModel[0] = colorLatency ? (byte)15 : OldColor;
                Assert.NotNull(Record.Exception(() => AssertTransfer(register, colorLatency, symbols, OldColor, NewColor, wrongModel)));
            }
        }
    }

    /// <summary>
    /// FR-VIC-002/ac-ecm-background-color-lookup.
    /// Use case: Change the selected ECM color while the graphics pixels are entering the palette pipeline.
    /// Acceptance: The eight symbols retain the selected $D021 through $D024 code. The
    /// first resolved pixel follows the 6569 ring delay or the 8565 grey-dot rule.
    /// </summary>
    /// <remarks>2026-12-15: Bind the independent ECM observations to both PAL chip models at their draw stages.</remarks>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(false, 3)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    public void Ecm_background_uses_selected_register_through_palette_pipeline(bool colorLatency, int selector)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = colorLatency ? new Mos6569(bus, irq) : new Mos8565(bus, irq);
        vic.Reset();
        vic.Write(0xD011, 0x5B);
        var draw = vic.PixelSequencer;
        byte register = (byte)(0x21 + selector);
        draw.Cregs[register] = OldColor;
        draw.Vmode11Pipe = 0x10;
        draw.VbufPipe1Reg = (byte)(selector << 6);
        vic.Write((ushort)(0xD000 + register), NewColor);

        draw.DrawGraphics8(30, visEn: true, vborder: false, idleState: true, gbuf: 0);
        byte[] symbols = [.. draw.RenderBuffer];
        draw.DrawColors8();
        byte before = draw.Cregs[register];
        draw.DrawColors8();

        AssertTransfer(register, colorLatency, symbols, before, draw.Cregs[register], draw.LineIndices.AsSpan(8, 8).ToArray());
    }

    /// <summary>2026-12-15, FR-VIC-002/ac-ecm-background-color-lookup: compare the selected code, palette stages, and output pixels.</summary>
    private static void AssertTransfer(byte register, bool colorLatency, byte[] symbols, byte before, byte after, byte[] pixels)
    {
        Assert.Equal(new byte[] { register, register, register, register, register, register, register, register }, symbols);
        Assert.Equal(OldColor, before);
        Assert.Equal(NewColor, after);
        Assert.Equal(new byte[] { colorLatency ? OldColor : (byte)15, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor, NewColor }, pixels);
    }
}
