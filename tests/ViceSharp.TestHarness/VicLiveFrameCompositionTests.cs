using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-VIC-007 ac-live-frame-preserves-border-pixels.
/// A PAL raster line presents VICE's completed normal-border draw window,
/// including the sprite and border colors already resolved by the sequencer.
/// </summary>
public sealed class VicLiveFrameCompositionTests
{
    private const int RasterLine = 51;
    private const int DrawWindow = 104;
    private const uint Gray = 0xff444444;
    private const uint Green = 0xff9ad284;
    private const uint Red = 0xff68372b;
    private const uint Brown = 0xff6f4f25;

    /// <summary>
    /// Use case: Live frame mock rejects reclipping or repainting the draw window.
    /// Acceptance:
    /// 2026-11-26, FR-VIC-007 ac-live-frame-preserves-border-pixels.
    /// Prove exact row comparison detects recomputed geometry, lost sprite
    /// data, an offset draw window and a later color overwriting the border.
    /// </summary>
    [Fact]
    public void Live_frame_mock_rejects_reclipping_or_repainting_the_draw_window()
    {
        AssertVisiblePixels(ExpectedVisiblePixels());

        var rightClipped = ExpectedVisiblePixels();
        rightClipped.AsSpan(344, 8).Fill(Green);
        var spriteCovered = ExpectedVisiblePixels();
        spriteCovered[347] = Gray;
        var shifted = ExpectedVisiblePixels();
        shifted.AsSpan(8).CopyTo(shifted);
        var recolored = ExpectedVisiblePixels();
        recolored.AsSpan(352, 16).Fill(Green);

        foreach (var wrong in new[] { rightClipped, spriteCovered, shifted, recolored })
            Assert.ThrowsAny<XunitException>(() => AssertVisiblePixels(wrong));
    }

    /// <summary>
    /// Use case: Live frame keeps the composited border and sprite pixels.
    /// Acceptance:
    /// 2026-11-26, FR-VIC-007 ac-live-frame-preserves-border-pixels.
    /// Feed a composited scanline through the production completion path in
    /// both PAL variants, with text, sprites and bitmap display selected.
    /// </summary>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void Live_frame_keeps_the_composited_border_and_sprite_pixels(bool hmos, bool bitmap, bool sprites)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = hmos ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var renderer = new VideoRenderer(vic);
        renderer.SetPaletteColor(11, 0x44, 0x44, 0x44);
        renderer.SetPaletteColor(13, 0x9a, 0xd2, 0x84);
        renderer.SetPaletteColor(2, 0x68, 0x37, 0x2b);
        renderer.SetPaletteColor(9, 0x6f, 0x4f, 0x25);
        vic.Write(0xd011, bitmap ? (byte)0x3b : (byte)0x1b);
        vic.Write(0xd015, sprites ? (byte)1 : (byte)0);
        vic.Write(0xd016, 0x08);
        vic.Write(0xd020, 13);

        byte[] indices = vic.PixelSequencer.LineIndices;
        indices.AsSpan().Fill(1);
        var visible = indices.AsSpan(DrawWindow, 384);
        visible[..32].Fill(13);
        visible[32..352].Fill(11);
        visible[347] = 2;
        visible[352..368].Fill(9);
        visible[368..].Fill(13);

        renderer.NotifyLineCompleted(RasterLine);

        int rowOffset = (RasterLine - VideoRenderer.PalFirstVisibleRasterLine) * 384 * 4;
        var pixels = MemoryMarshal.Cast<byte, uint>(renderer.FrameBuffer.AsSpan(rowOffset, 384 * 4));
        AssertVisiblePixels(pixels.ToArray());
    }

    /// <summary>2026-11-26, FR-VIC-007 ac-live-frame-preserves-border-pixels. Compare the entire visible line.</summary>
    private static void AssertVisiblePixels(uint[] actual) => Assert.Equal(ExpectedVisiblePixels(), actual);

    /// <summary>
    /// 2026-11-26, FR-VIC-007 ac-live-frame-preserves-border-pixels.
    /// Gray at x344 is the pinned workload observation. Neighboring
    /// contrasting values exercise the remaining completed-line paths.
    /// </summary>
    private static uint[] ExpectedVisiblePixels()
    {
        var pixels = new uint[384];
        Array.Fill(pixels, Green);
        Array.Fill(pixels, Gray, 32, 320);
        pixels[347] = Red;
        Array.Fill(pixels, Brown, 352, 16);
        return pixels;
    }
}
