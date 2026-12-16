namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// 2026-12-16, FR-VIC-002/ac-01 and ac-02. Compare standard text output
/// and graphics latches with pinned VICE vicii-draw-cycle.c:144-295.
/// </summary>
public sealed class VicBlankTextPipelineTests
{
    private const byte BackgroundRegister = 0x21;
    private const int RasterIndex = 12;

    /// <summary>2026-12-16, FR-VIC-002/ac-01 and ac-02. Source-derived inputs and expectations for one draw.</summary>
    private sealed record DrawCase(byte Scroll, byte PreviousGlyph, byte NextGlyph, bool SetMulticolor,
        int ForegroundPixel, byte ForegroundColor, byte FinalFlop, byte FinalVbuf, byte FinalCbuf);

    /// <summary>2026-12-16, FR-VIC-002/ac-01 and ac-02. Preserve emitted symbols, priority and live continuation.</summary>
    private sealed record DrawObservation(byte[] Pixels, byte[] Priority, byte[] LinePriority,
        byte Flop, byte Vbuf, byte Cbuf, byte Glyph, byte Mode16, byte Mode16Delayed);

    /// <summary>
    /// 2026-12-16, FR-VIC-002/ac-01 and ac-02. Include every ordinary XSCROLL
    /// latch position, each nonblank glyph source, and a pending mode edge.
    /// </summary>
    private static IEnumerable<DrawCase> Cases()
    {
        for (byte scroll = 0; scroll < 8; scroll++)
        {
            // XSCROLL sets the flop, then each pixel through index 7 toggles it.
            yield return new(scroll, 0, 0, false, -1, 0, (byte)(1 ^ (scroll & 1)), 0x32, 0x0D);
        }

        yield return new(4, 0x80, 0, false, 0, 5, 1, 0x32, 0x0D);
        yield return new(4, 0, 0x80, false, 4, 0x0D, 1, 0x32, 0x0D);
        yield return new(0, 0, 0, true, -1, 0, 1, 0x32, 0x0D);
        yield return new(8, 0, 0, false, -1, 0, 0, 0x14, 5);
    }

    /// <summary>Prove wrong pixels, priority, and continuation latches fail the same comparisons as the real draw.</summary>
    /// <remarks>2026-12-16, FR-VIC-002/ac-01 and ac-02.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-002/ac-01 and ac-02.
    /// Use case: Compare scripted blank text and adjacent graphics observations.
    /// Acceptance: Reject wrong pixels, invalid priority and altered continuation latches.
    /// </remarks>
    [Fact]
    public void Blank_text_mock_rejects_wrong_pixels_priority_and_pipe_state()
    {
        foreach (var test in Cases())
        {
            var expected = Expected(test);
            AssertDraw(test, expected);
            var pixel = expected.Pixels.ToArray();
            pixel[0] ^= 1;
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Pixels = pixel })));
            var pri = expected.Priority.ToArray();
            pri[0] ^= 2;
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Priority = pri })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { LinePriority = pri })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Flop = (byte)(expected.Flop ^ 1) })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Vbuf = (byte)(expected.Vbuf ^ 1) })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Cbuf = (byte)(expected.Cbuf ^ 1) })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Glyph = 1 })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Mode16 = (byte)(expected.Mode16 ^ 4) })));
            Assert.NotNull(Record.Exception(() => AssertDraw(test, expected with { Mode16Delayed = (byte)(expected.Mode16Delayed ^ 4) })));
        }
    }

    /// <summary>Bind the reference background, neighboring foreground pixels and retained latches on both PAL video models.</summary>
    /// <remarks>2026-12-16, FR-VIC-002/ac-01 and ac-02.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-002/ac-01 and ac-02.
    /// Use case: Draw a blank text region beside ordinary graphics on both PAL VIC-II models.
    /// Acceptance: Match background, neighboring foreground and retained latches to the pinned reference.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Blank_text_and_adjacent_graphics_keep_the_native_output_and_pipe_state(bool c64c)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = c64c ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var registers = new byte[64];
        var sequencer = new PixelSequencer(registers, new byte[40], new byte[40], vic);
        foreach (var test in Cases())
        {
            registers[0x16] = test.SetMulticolor ? (byte)0x10 : (byte)0;
            sequencer.InjectDraw(new PixelSequencer.DrawReplay
            {
                XscrollPipe = test.Scroll,
                GbufReg = test.PreviousGlyph,
                GbufPipe1Reg = test.NextGlyph,
                GbufPixelReg = 3,
                VbufReg = 0x14,
                CbufReg = 5,
                VbufPipe1Reg = 0x32,
                CbufPipe1Reg = 0x0D,
            });
            sequencer.DrawGraphics8(RasterIndex, visEn: false, vborder: true, idleState: true, gbuf: 0);
            var state = sequencer.CaptureDraw();
            AssertDraw(test, new(state.RenderBuffer, state.PriBuffer, state.LinePriority.AsSpan(RasterIndex * 8, 8).ToArray(),
                state.GbufMcFlop, state.VbufReg, state.CbufReg, state.GbufReg, state.Vmode16Pipe, state.Vmode16Pipe2));
        }
    }

    /// <summary>2026-12-16, FR-VIC-002/ac-01 and ac-02. Resolve the fixture's lone possible foreground bit.</summary>
    private static DrawObservation Expected(DrawCase test)
    {
        var pixels = Enumerable.Repeat(BackgroundRegister, 8).ToArray();
        var priority = new byte[8];
        if (test.ForegroundPixel >= 0)
        {
            pixels[test.ForegroundPixel] = test.ForegroundColor;
            priority[test.ForegroundPixel] = 2;
        }

        byte mode = test.SetMulticolor ? (byte)4 : (byte)0;
        return new(pixels, priority, priority, test.FinalFlop, test.FinalVbuf, test.FinalCbuf, 0, mode, mode);
    }

    /// <summary>2026-12-16, FR-VIC-002/ac-01 and ac-02. Compare graphics arrays and scalar continuation fields.</summary>
    private static void AssertDraw(DrawCase test, DrawObservation actual)
    {
        var expected = Expected(test);
        Assert.Equal(expected.Pixels, actual.Pixels);
        Assert.Equal(expected.Priority, actual.Priority);
        Assert.Equal(expected.LinePriority, actual.LinePriority);
        Assert.Equal((expected.Flop, expected.Vbuf, expected.Cbuf, expected.Glyph, expected.Mode16, expected.Mode16Delayed),
            (actual.Flop, actual.Vbuf, actual.Cbuf, actual.Glyph, actual.Mode16, actual.Mode16Delayed));
    }
}
