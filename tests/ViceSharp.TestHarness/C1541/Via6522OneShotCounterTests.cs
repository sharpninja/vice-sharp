using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.C1541;

/// <summary>
/// 2026-11-27, FR-VIA-001 and TEST-VIA-001 ac-t1-one-shot-keeps-counting.
/// Pin the separation between the shared VIA's one-shot alarm and its revolving counter.
/// </summary>
public sealed class Via6522OneShotCounterTests
{
    private sealed record Reading(ushort Counter, bool Flag, bool Irq, bool Pb7);

    private sealed record Sequence(Reading FirstZero, byte ClearedLow, Reading FirstWrap,
        Reading Reload, Reading LaterZero, Reading LaterWrap, Reading ReplayedReload);

    /// <summary>Match the native latch-plus-two period and single alarm from pinned viacore.c.</summary>
    private static void AssertSequence(Sequence actual, ushort latch)
    {
        var zero = new Reading(0, false, false, true);
        var wrap = zero with { Counter = 0xFFFF };
        var reload = zero with { Counter = latch };
        Assert.Equal(new Sequence(zero with { Flag = true, Irq = true }, 0, wrap,
            reload, zero, wrap, reload), actual);
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t1-one-shot-keeps-counting.
    /// Reject a held zero, wrongly restarted alarm, or a lost pending reload across replay.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(65535)]
    public void One_shot_mock_rejects_a_frozen_counter_and_a_repeated_irq(ushort latch)
    {
        var zero = new Reading(0, false, false, true);
        var wrap = new Reading(0xFFFF, false, false, true);
        var reload = new Reading(latch, false, false, true);
        var scripted = new Sequence(new Reading(0, true, true, true), 0, wrap,
            reload, zero, wrap, reload);
        AssertSequence(scripted, latch);

        foreach (var incorrect in new[]
        {
            scripted with { FirstZero = zero },
            scripted with { ClearedLow = 1 },
            scripted with { FirstWrap = zero },
            scripted with { Reload = reload with { Counter = (ushort)(latch ^ 1) } },
            scripted with { LaterZero = zero with { Flag = true } },
            scripted with { LaterWrap = wrap with { Irq = true } },
            scripted with { LaterWrap = wrap with { Pb7 = false } },
            scripted with { ReplayedReload = reload with { Counter = (ushort)(latch ^ 1) } }
        })
            Assert.Throws<EqualException>(() => AssertSequence(incorrect, latch));
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 and TEST-VIA-001 ac-t1-one-shot-keeps-counting.
    /// Use the shared drive VIA and physical IRQ line to check wraps and checkpoint restore.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(65535)]
    public void One_shot_counter_reloads_without_a_second_irq(ushort latch)
    {
        const ushort Io = 0x1C00;
        var irq = new InterruptLine(InterruptType.Irq);
        var via = new Via6522(new BasicBus(), irq) { BaseAddress = Io, Size = 0x0400 };
        via.Reset();
        via.Write(Io + 2, 0x80);
        via.Write(Io + 0x0B, 0x80);
        via.Write(Io + 0x0E, 0xC0);
        via.Write(Io + 4, (byte)latch);
        via.Write(Io + 5, (byte)(latch >> 8));
        for (int i = 0; i <= latch; i++)
            via.Tick();

        var firstZero = Read();
        byte cleared = via.Read(Io + 4);
        via.Tick();
        var firstWrap = Read();
        var checkpoint = via.CaptureCheckpoint();
        via.Tick();
        var reload = Read();
        for (int i = 0; i < latch; i++)
            via.Tick();
        var laterZero = Read();
        via.Tick();
        var laterWrap = Read();
        via.RestoreCheckpoint(checkpoint);
        via.Tick();
        AssertSequence(new Sequence(firstZero, cleared, firstWrap, reload, laterZero, laterWrap, Read()), latch);

        Reading Read() =>
            new((ushort)(via.Peek(Io + 4) | (via.Peek(Io + 5) << 8)),
                (via.Peek(Io + 0x0D) & 0x40) != 0, irq.IsAsserted, (via.Peek(Io) & 0x80) != 0);
    }
}
