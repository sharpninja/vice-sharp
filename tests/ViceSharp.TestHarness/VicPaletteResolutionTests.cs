using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// FR-VIC-007/ac-pal-guest-color-store-draw-stage and ac-pal-draw-buffer-line-wrap.
/// Compare the PAL palette stages with VICE vicii-draw-cycle.c:585-663.
/// </summary>
public sealed class VicPaletteResolutionTests
{
    private const int LastFullPixelGroup = 512;
    private const byte FirstBackground = 0x21;
    private const byte SecondBackground = 0x22;
    private const byte FourthBackground = 0x24;
    private const byte NoPaletteWrite = 0xFF;

    /// <summary>
    /// FR-VIC-007/ac-pal-guest-color-store-draw-stage.
    /// Use case: Prove the palette assertions with independent observations.
    /// Acceptance: Reject the wrong first pixel, any wrong remaining pixel, a resolved
    /// future symbol, and a chip write that was applied one draw early.
    /// </summary>
    /// <remarks>2026-12-15: Verify the mock before changing the palette resolution loop.</remarks>
    [Fact]
    public void Palette_contract_rejects_wrong_draw_and_pending_states()
    {
        foreach (bool colorLatency in new[] { true, false })
        {
            foreach (bool pendingWrite in new[] { true, false })
            {
                var matching = Expected(colorLatency, pendingWrite);
                AssertPalette(colorLatency, pendingWrite, matching);

                for (int pixel = 0; pixel < 8; pixel++)
                {
                    byte[] colors = [.. matching.Colors];
                    colors[pixel] ^= 1;
                    Assert.NotNull(Record.Exception(() =>
                        AssertPalette(colorLatency, pendingWrite, matching with { Colors = colors })));
                }

                byte[] ring = [.. matching.Ring];
                ring[4] = 9;
                Assert.NotNull(Record.Exception(() => AssertPalette(colorLatency, pendingWrite, matching with { Ring = ring })));
                Assert.NotNull(Record.Exception(() =>
                    AssertPalette(colorLatency, pendingWrite, matching with { FourthColor = 12 })));
                Assert.NotNull(Record.Exception(() =>
                    AssertPalette(colorLatency, pendingWrite, matching with { PendingRegister = NoPaletteWrite })));
            }
        }
    }

    /// <summary>
    /// FR-VIC-007/ac-pal-guest-color-store-draw-stage and ac-pal-draw-buffer-line-wrap.
    /// Use case: Resolve the last admissible pixel group with a queued color
    /// update and a second write arriving from the chip.
    /// Acceptance: Check every output pixel, the carried ring, the lookup and
    /// the staged write. The first draw beyond the buffer leaves those states intact.
    /// </summary>
    /// <remarks>2026-12-15: Bind the same palette assertions to both PAL models.</remarks>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Palette_resolution_matches_VICE_at_the_last_full_group(bool colorLatency, bool pendingWrite)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = colorLatency ? new Mos6569(bus, irq) : new Mos8565(bus, irq);
        vic.Reset();
        var draw = vic.PixelSequencer;
        draw.DbufOffset = LastFullPixelGroup;
        draw.Cregs[FirstBackground] = 3;
        draw.Cregs[SecondBackground] = 4;
        draw.Cregs[FourthBackground] = 6;
        draw.LastColorReg = pendingWrite ? FirstBackground : NoPaletteWrite;
        draw.LastColorValue = 9;
        vic.VicLastColorRegWrite = FourthBackground;
        vic.VicLastColorValueWrite = 12;

        byte[] priorSymbols = [colorLatency ? (byte)3 : FirstBackground, FirstBackground, SecondBackground, 2, FourthBackground, SecondBackground, FourthBackground, 0];
        byte[] nextSymbols = [FirstBackground, 3, SecondBackground, FourthBackground, FirstBackground, 1, FirstBackground, FourthBackground];
        priorSymbols.CopyTo(draw.PixelBuffer, 0);
        nextSymbols.CopyTo(draw.RenderBuffer, 0);
        draw.LineIndices[LastFullPixelGroup - 1] = 11;

        draw.DrawColors8();
        AssertPalette(colorLatency, pendingWrite, Observe());
        Assert.Equal((byte)11, draw.LineIndices[LastFullPixelGroup - 1]);

        vic.VicLastColorRegWrite = SecondBackground;
        vic.VicLastColorValueWrite = 13;
        draw.DrawColors8();
        AssertPalette(colorLatency, pendingWrite, Observe());
        Assert.Equal(SecondBackground, vic.VicLastColorRegWrite);
        Assert.Equal((byte)4, draw.Cregs[SecondBackground]);

        PaletteResult Observe() => new(draw.LineIndices.AsSpan(LastFullPixelGroup, 8).ToArray(), [.. draw.PixelBuffer],
            draw.Cregs[FirstBackground], draw.Cregs[FourthBackground], draw.LastColorReg, draw.LastColorValue, draw.DbufOffset);
    }

    /// <summary>2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage. Reject mistakes in the uniform background, carry and palette write.</summary>
    /// <remarks>
    /// 2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage.
    /// Use case: Compare scripted uniform palette values at the relevant pipeline stages.
    /// Acceptance: Reject wrong model timing, palette writes and carry behavior.
    /// </remarks>
    [Fact]
    public void Uniform_palette_mock_rejects_wrong_model_stage_or_carry()
    {
        foreach (bool colorLatency in new[] { false, true })
        {
            foreach (bool mixed in new[] { false, true })
            {
                var expected = UniformExpected(colorLatency, mixed);
                byte[] line = [15, 9, 9, 9, 9, 9, 9, 9];
                byte[] ring = [0x22, 0x21, 0x22, 0x24, 1, 2, 3, 4];
                if (colorLatency)
                {
                    line[0] = 3;
                    ring[0] = 4;
                }
                if (mixed)
                    line[7] = 6;
                AssertUniform(expected, new(line, ring, 9, 6, 0x24, 12, 520));
                for (int pixel = 0; pixel < 8; pixel++)
                {
                    byte[] wrong = [.. expected.Colors];
                    wrong[pixel] ^= 1;
                    Assert.NotNull(Record.Exception(() => AssertUniform(expected, expected with { Colors = wrong })));
                }

                byte[] wrongCarry = [.. expected.Ring];
                wrongCarry[0] ^= 1;
                Assert.NotNull(Record.Exception(() => AssertUniform(expected, expected with { Ring = wrongCarry })));
                Assert.NotNull(Record.Exception(() => AssertUniform(expected, expected with { FourthColor = 12 })));
                Assert.NotNull(Record.Exception(() => AssertUniform(expected, expected with { PendingRegister = NoPaletteWrite })));
            }
        }
    }

    /// <summary>2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage. Verify both PAL routes through the adjacent uniform and mixed symbolic-palette cases.</summary>
    /// <remarks>
    /// 2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage.
    /// Use case: Run adjacent uniform and mixed palette draws on both PAL VIC-II models.
    /// Acceptance: Match model-specific draw stage, palette and carry to the native observations.
    /// </remarks>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Uniform_palette_preserves_the_native_pipeline(bool colorLatency, bool mixed)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = colorLatency ? new Mos6569(bus, irq) : new Mos8565(bus, irq);
        vic.Reset();
        var draw = vic.PixelSequencer;
        draw.DbufOffset = LastFullPixelGroup;
        draw.Cregs[FirstBackground] = 3;
        draw.Cregs[SecondBackground] = 4;
        draw.Cregs[FourthBackground] = 6;
        draw.LastColorReg = FirstBackground;
        draw.LastColorValue = 9;
        vic.VicLastColorRegWrite = FourthBackground;
        vic.VicLastColorValueWrite = 12;
        draw.PixelBuffer.AsSpan().Fill(FirstBackground);
        if (colorLatency)
            draw.PixelBuffer[0] = 3;
        if (mixed)
            draw.PixelBuffer[7] = FourthBackground;
        byte[] next = [SecondBackground, FirstBackground, SecondBackground, FourthBackground, 1, 2, 3, 4];
        next.CopyTo(draw.RenderBuffer, 0);

        draw.DrawColors8();

        var actual = new PaletteResult(draw.LineIndices.AsSpan(LastFullPixelGroup, 8).ToArray(), [.. draw.PixelBuffer],
            draw.Cregs[FirstBackground], draw.Cregs[FourthBackground], draw.LastColorReg, draw.LastColorValue, draw.DbufOffset);
        AssertUniform(UniformExpected(colorLatency, mixed), actual);
        Assert.Equal(NoPaletteWrite, vic.VicLastColorRegWrite);
    }

    /// <summary>2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage. The first 6569 pixel is already resolved and the 8565 can emit a grey dot.</summary>
    private static PaletteResult UniformExpected(bool colorLatency, bool mixed) => new(
        [colorLatency ? (byte)3 : (byte)15, 9, 9, 9, 9, 9, 9, mixed ? (byte)6 : (byte)9],
        [colorLatency ? (byte)4 : SecondBackground, FirstBackground, SecondBackground, FourthBackground, 1, 2, 3, 4],
        FirstColor: 9, FourthColor: 6, PendingRegister: FourthBackground, PendingColor: 12, Cursor: 520);

    /// <summary>2026-12-16, FR-VIC-007/ac-pal-guest-color-store-draw-stage. Assert pixels, next-group symbols and staged writes at the same draw boundary.</summary>
    private static void AssertUniform(PaletteResult expected, PaletteResult actual)
    {
        Assert.Equal(expected.Colors, actual.Colors);
        Assert.Equal(expected.Ring, actual.Ring);
        Assert.Equal((expected.FirstColor, expected.FourthColor, expected.PendingRegister, expected.PendingColor, expected.Cursor),
            (actual.FirstColor, actual.FourthColor, actual.PendingRegister, actual.PendingColor, actual.Cursor));
    }

    /// <summary>2026-12-15, FR-VIC-007/ac-pal-guest-color-store-draw-stage: compare palette outputs and stored state together.</summary>
    private static void AssertPalette(bool colorLatency, bool pendingWrite, PaletteResult actual)
    {
        AssertUniform(Expected(colorLatency, pendingWrite), actual);
    }

    /// <summary>2026-12-15, FR-VIC-007/ac-pal-guest-color-store-draw-stage: enumerate the expected VICE observations.</summary>
    private static PaletteResult Expected(bool colorLatency, bool pendingWrite)
    {
        byte firstColor = pendingWrite ? (byte)9 : (byte)3;
        byte firstPixel = !colorLatency && pendingWrite ? (byte)15 : (byte)3;
        return new([firstPixel, firstColor, 4, 2, 6, 4, 6, 0],
            [colorLatency ? firstColor : FirstBackground, 3, SecondBackground, FourthBackground, FirstBackground, 1, FirstBackground, FourthBackground],
            FirstColor: firstColor, FourthColor: 6, PendingRegister: FourthBackground, PendingColor: 12, Cursor: 520);
    }

    /// <summary>2026-12-15, FR-VIC-007/ac-pal-guest-color-store-draw-stage: palette state visible at a draw boundary.</summary>
    private sealed record PaletteResult(byte[] Colors, byte[] Ring, byte FirstColor, byte FourthColor,
        byte PendingRegister, byte PendingColor, int Cursor);
}
