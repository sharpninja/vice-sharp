namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// 2026-12-16, FR-VIC-010/ac-04 and ac-06. Check sprite activation on both
/// sides of the pixel-four display latch in pinned VICE vicii-draw-cycle.c.
/// </summary>
public sealed class VicSpriteTriggerWindowTests
{
    private const byte Sprite7 = 0x80;
    private const byte Sprite7Color = 0x2e;

    /// <summary>
    /// The PAL table gives base x 352 at raster index 57 and 344 at
    /// index 56. VICE reads the piped x before copying display bits
    /// into pending bits at pixel four of the check cycle.
    /// </summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-04 and ac-06. Pinned vicii-draw-cycle.c:304-340,469-532.</remarks>
    private static readonly (int RasterIndex, byte Pending, byte Display, int SpriteX, int FirstPixel, byte PendingAfter)[] Windows =
    [
        (57, 0, 0, 356, -1, 0),
        (57, 0, Sprite7, 356, 4, Sprite7),
        (57, 0, Sprite7, 355, -1, Sprite7),
        (57, Sprite7, 0, 353, 1, 0),
        (57, Sprite7, 0, 356, -1, 0),
        (56, Sprite7, 0, 348, 4, Sprite7),
    ];

    /// <summary>Prove the assertion rejects early, late, and omitted activation and an incorrect latch.</summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-04 and ac-06.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-010/ac-04 and ac-06.
    /// Use case: Compare scripted activation on either side of the sprite display latch.
    /// Acceptance: Reject early, late or missing activation and incorrect latch state.
    /// </remarks>
    [Fact]
    public void Sprite_trigger_mock_rejects_wrong_side_of_the_display_latch()
    {
        foreach (var (_, _, _, _, firstPixel, pendingAfter) in Windows)
        {
            var scripted = Expected(firstPixel, pendingAfter);
            AssertWindow(scripted, firstPixel, pendingAfter);
            Assert.NotNull(Record.Exception(() => AssertWindow((scripted.FirstPixel + 1, scripted.Active, scripted.Pending), firstPixel, pendingAfter)));
            Assert.NotNull(Record.Exception(() => AssertWindow((scripted.FirstPixel - 1, scripted.Active, scripted.Pending), firstPixel, pendingAfter)));
            Assert.NotNull(Record.Exception(() => AssertWindow((scripted.FirstPixel, (byte)(scripted.Active ^ Sprite7), scripted.Pending), firstPixel, pendingAfter)));
            Assert.NotNull(Record.Exception(() => AssertWindow((scripted.FirstPixel, scripted.Active, (byte)(scripted.Pending ^ Sprite7)), firstPixel, pendingAfter)));
        }
    }

    /// <summary>Bind the same windows to the real sprite sequencer on the two PAL variants.</summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-04 and ac-06. Exercise admission with existing pending bits and a same-cycle latch.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-010/ac-04 and ac-06.
    /// Use case: Exercise both PAL sprite sequencers with pending bits and same-cycle latch state.
    /// Acceptance: Match the native activation window on both sides of pixel four.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sprite_trigger_uses_pending_bits_before_and_after_pixel_four(bool c64c)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = c64c ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var sequencer = new PixelSequencer(new byte[0x40], new byte[40], new byte[40], vic);
        foreach (var (raster, pending, display, spriteX, firstPixel, pendingAfter) in Windows)
        {
            var state = new PixelSequencer.DrawReplay { SpritePendingBits = pending };
            state.SpriteXPipe[7] = spriteX;
            state.SbufReg[7] = 0xFFFFFF;
            sequencer.InjectDraw(state);
            sequencer.DrawSprites8(raster, display);
            var actual = sequencer.CaptureDraw();
            AssertWindow((Array.IndexOf(actual.RenderBuffer, Sprite7Color), actual.SpriteActiveBits, actual.SpritePendingBits),
                firstPixel, pendingAfter);
        }
    }

    /// <summary>2026-12-16, FR-VIC-010/ac-06. A triggered sprite remains active while the fixture's shift register contains pixels.</summary>
    private static (int FirstPixel, byte Active, byte Pending) Expected(int firstPixel, byte pending) =>
        (firstPixel, firstPixel < 0 ? (byte)0 : Sprite7, pending);

    /// <summary>2026-12-16, FR-VIC-010/ac-04 and ac-06. Compare the same observables with the mock and real provider.</summary>
    private static void AssertWindow((int FirstPixel, byte Active, byte Pending) actual, int pixel, byte pending) =>
        Assert.Equal(Expected(pixel, pending), actual);
}
