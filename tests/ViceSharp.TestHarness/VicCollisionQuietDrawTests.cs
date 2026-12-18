using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-collision-latches
/// and TEST-SNP-002. Verify pinned VICE's deferred collision-clear contract
/// when the next VIC-II draw contributes no fresh collision masks.
/// </summary>
public sealed class VicCollisionQuietDrawTests
{
    private const ushort SpriteCollision = 0xD01E;
    private const ushort BackgroundCollision = 0xD01F;

    /// <summary>Expected visibility across the read, draw, and collision IRQ check.</summary>
    private sealed record Observation(byte Read, byte BeforeSprite, byte BeforeBackground,
        byte AfterSprite, byte AfterBackground, byte Pending, byte Irq);

    /// <summary>Reject dropping a pending clear, clearing both latches, or raising a collision IRQ on a quiet draw.</summary>
    /// <remarks>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-collision-latches.
    /// Use case: Drive a deferred collision clear with a scripted draw that contributes no fresh masks.
    /// Acceptance: Reject lost clears, clearing the other latch and a spurious IRQ.
    /// </remarks>
    [Fact]
    public void Quiet_draw_assertions_reject_lost_clear_and_spurious_irq()
    {
        var spriteClear = new Observation(0x03, 0x03, 0x01, 0x00, 0x01, 0, 0);
        var backgroundClear = new Observation(0x01, 0x03, 0x01, 0x03, 0x00, 0, 0);
        Check(SpriteCollision, spriteClear);
        Check(BackgroundCollision, backgroundClear);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(SpriteCollision, spriteClear with { BeforeSprite = 0 }));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(SpriteCollision, spriteClear with { AfterSprite = 0x03, Pending = 0x1E }));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(BackgroundCollision, backgroundClear with { AfterSprite = 0 }));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(BackgroundCollision, backgroundClear with { Irq = 0x02 }));
    }

    /// <summary>Clock both PAL dies with sticky latches and no enabled sprite drawing.</summary>
    /// <remarks>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-collision-latches.
    /// Use case: Draw on both PAL dies after reading one sticky collision latch.
    /// Acceptance: Clear only the selected latch and leave the pending and IRQ observations consistent with stock VICE.
    /// </remarks>
    [Theory]
    [InlineData(false, SpriteCollision)]
    [InlineData(false, BackgroundCollision)]
    [InlineData(true, SpriteCollision)]
    [InlineData(true, BackgroundCollision)]
    public void Quiet_draw_clears_only_the_latch_selected_by_the_read(bool mos8565, ushort register)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        vic.Reset();
        vic.Tick();
        vic.InjectEventLatches(new Mos6569.EventLatchReplay { SpriteSprite = 0x03, SpriteBackground = 0x01 });
        byte value = vic.Read(register);
        var before = vic.CaptureEventLatches();

        vic.Tick();

        var after = vic.CaptureEventLatches();
        byte irqBits = (byte)(vic.Peek(0xD019) & 0x06);
        Check(register, new Observation(value, before.SpriteSprite, before.SpriteBackground,
            after.SpriteSprite, after.SpriteBackground, after.PendingCollisionClear, irqBits));
    }

    /// <summary>Compare both latches and the exact deferred-clear and IRQ results.</summary>
    private static void Check(ushort register, Observation actual)
    {
        var expected = register == SpriteCollision
            ? new Observation(0x03, 0x03, 0x01, 0x00, 0x01, 0, 0)
            : new Observation(0x01, 0x03, 0x01, 0x03, 0x00, 0, 0);
        Assert.Equal(expected, actual);
    }
}
