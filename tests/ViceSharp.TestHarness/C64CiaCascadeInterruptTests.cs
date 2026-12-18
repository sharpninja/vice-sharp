using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock.
/// Check the ICR reads around Timer B's own cascade alarm on either CIA revision.
/// </summary>
public sealed class C64CiaCascadeInterruptTests
{
    /// <summary>
    /// Use case: Cascade irq mock rejects late or missing alarms.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. Check the native
    /// fixture and prove the assertion catches a missed or shifted master bit.
    /// </summary>
    [Theory]
    [InlineData(Mos6526.ChipRevision.Mos6526, 0x03)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, 0x83)]
    public void Cascade_irq_mock_rejects_late_or_missing_alarms(Mos6526.ChipRevision revision, int first)
    {
        byte[] continuous = [0, 1, 1, 1, 1, 1, 1, 1, (byte)first, 0x83, 0x83, 0x83];
        byte[] oneShot = [0, 1, (byte)first, 0x83];
        AssertNativeReads(revision, continuous, oneShot);
        Assert.ThrowsAny<XunitException>(() => AssertNativeReads(revision, continuous[..^1], oneShot));
        continuous[9] = 3;
        Assert.ThrowsAny<XunitException>(() => AssertNativeReads(revision, continuous, oneShot));
        continuous[9] = 0x83;
        oneShot[2] ^= 0x80;
        Assert.ThrowsAny<XunitException>(() => AssertNativeReads(revision, continuous, oneShot));
        oneShot[2] ^= 0x80;
        oneShot[3] = 3;
        Assert.ThrowsAny<XunitException>(() => AssertNativeReads(revision, continuous, oneShot));
    }

    /// <summary>
    /// Use case: Icr reports the pinned cascade underflow clock.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. Replay the pinned
    /// Lorenz cia1tab ICR window and stop Timer A after queuing the only STEP
    /// in the minimal one-shot window. Each ICR read starts with fresh state.
    /// </summary>
    [Theory]
    [InlineData(Mos6526.ChipRevision.Mos6526)]
    [InlineData(Mos6526.ChipRevision.Mos6526A)]
    public void Icr_reports_the_pinned_cascade_underflow_clock(Mos6526.ChipRevision revision)
    {
        var continuous = new byte[12];
        for (int index = 0; index < continuous.Length; index++)
            continuous[index] = ReadAtGate(revision, 22 + index, oneShot: false);
        var oneShot = new byte[4];
        for (int index = 0; index < oneShot.Length; index++)
            oneShot[index] = ReadAtGate(revision, 3 + index, oneShot: true);
        AssertNativeReads(revision, continuous, oneShot);
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. Reproduce the
    /// timed register inputs and read ICR once at the selected gate.
    /// </summary>
    private static byte ReadAtGate(Mos6526.ChipRevision revision, int gate, bool oneShot)
    {
        var cia = new Mos6526(new BasicBus(), new InterruptLine(InterruptType.Irq))
        {
            BaseAddress = 0xdc00,
            Revision = revision
        };
        cia.Reset();
        cia.Write(0xdc04, oneShot ? (byte)2 : (byte)21);
        cia.Write(0xdc05, 0);
        cia.Write(0xdc04, 2);
        cia.Write(0xdc06, oneShot ? (byte)0 : (byte)2);
        cia.Write(0xdc07, 0);
        cia.Write(0xdc0d, 0x82);
        cia.Write(0xdc0f, 0x47);
        for (int clock = 0; clock < 6; clock++)
            cia.Tick();
        cia.Write(0xdc0e, oneShot ? (byte)0x0b : (byte)3);
        for (int clock = 0; clock < gate; clock++)
            cia.Tick();
        return cia.Read(0xdc0d);
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-007 ac-timer-b-cascade-irq-clock. Lorenz cia1tab.s
    /// right table and the one-shot continuation from ciat_set_alarm and
    /// ciacore_inttb_entry define the revision-specific master-bit sample.
    /// </summary>
    private static void AssertNativeReads(Mos6526.ChipRevision revision, byte[] continuous, byte[] oneShot)
    {
        byte first = revision == Mos6526.ChipRevision.Mos6526 ? (byte)3 : (byte)0x83;
        byte[] expectedContinuous = [0, 1, 1, 1, 1, 1, 1, 1, first, 0x83, 0x83, 0x83];
        byte[] expectedOneShot = [0, 1, first, 0x83];
        Assert.Equal(expectedContinuous, continuous);
        Assert.Equal(expectedOneShot, oneShot);
    }
}
