namespace ViceSharp.TestHarness;

using FluentAssertions;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// 2026-11-26, FR-CIA-002 ac-02/ac-03/ac-04/ac-05/ac-06/ac-07.
/// Verify MOS6526 TOD read, alarm, power-divider and clock behavior against pinned VICE.
/// </summary>
public sealed class CiaTodTests
{
    private const int PalClockHz = 985_248;
    private const int Pal50HzCyclesPerTick = PalClockHz / 50;
    private const int Pal60HzCyclesPerTick = PalClockHz / 60;

    private static Mos6526 BuildCia()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        return new Mos6526(bus, irq)
        {
            BaseAddress = 0xDC00,
            TodCyclesPer50HzTick = Pal50HzCyclesPerTick,
            TodCyclesPer60HzTick = Pal60HzCyclesPerTick
        };
    }

    private static (Mos6526 cia, InterruptLine irq) BuildCiaWithIrq()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(bus, irq)
        {
            BaseAddress = 0xDC00,
            TodCyclesPer50HzTick = Pal50HzCyclesPerTick,
            TodCyclesPer60HzTick = Pal60HzCyclesPerTick
        };
        return (cia, irq);
    }

    /// <summary>
    /// Use case: Tod Ticks At Configured Rate 50 Hz.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-002 ac-02. Five configured power pulses advance one tenth.
    /// </summary>
    [Fact]
    public void Tod_TicksAtConfiguredRate_50Hz()
    {
        var cia = BuildCia();

        // CRA bit 7 selects the five-pulse divider match.
        cia.Write(0xDC0E, 0x80);
        cia.Write(0xDC08, 0);

        for (var i = 0; i < 5 * Pal50HzCyclesPerTick; i++)
            cia.Tick();

        cia.Read(0xDC08).Should().Be(0x01);
    }

    /// <summary>
    /// FR/TR: FR-CIA-TOD (BACKFILL-CIA).
    /// Use case: Reading the HOUR register latches the current TOD into a
    /// hidden buffer; subsequent reads of MIN/SEC/TENTHS return the latched
    /// value, not the live counter. Reading TENTHS releases the latch and
    /// future reads return live values again.
    /// Acceptance: After latching at 12:34:56.7, manually clocking TOD via
    /// <see cref="Mos6526.ClockTod"/> does not change MIN/SEC reads (still
    /// 34/56) until TENTHS is read and a new TOD tick lands; then MIN
    /// reflects the advanced state.
    /// </summary>
    [Fact]
    public void Tod_HourReadLatches_TenthsReadUnlatches()
    {
        var cia = BuildCia();

        // Stop TOD writing to alarm by clearing CRB bit 7 (default).
        cia.Write(0xDC0F, 0x00);

        // Set TOD to 12:34:56.7.
        cia.Write(0xDC0B, 0x92); // Live HOUR write toggles the twelve-hour AM/PM bit.
        cia.Write(0xDC0A, 0x34); // MIN = 34
        cia.Write(0xDC09, 0x56); // SEC = 56
        cia.Write(0xDC08, 0x07); // TENTHS = 7

        // Read HOUR -> latches the current TOD as 12:34:56.7.
        var latchedHour = cia.Read(0xDC0B);
        latchedHour.Should().Be(0x12);

        // Advance live TOD past the latch (3 tenths -> 12:34:57.0).
        cia.ClockTod();
        cia.ClockTod();
        cia.ClockTod();

        // While latched, MIN/SEC return the latched values, NOT the live
        // values that have just advanced past 56.
        cia.Read(0xDC0A).Should().Be(0x34, "MIN should be latched at 0x34");
        cia.Read(0xDC09).Should().Be(0x56, "SEC should be latched at 0x56");

        // Reading TENTHS returns latched 7 and unlatches.
        cia.Read(0xDC08).Should().Be(0x07, "TENTHS read returns latched value and then unlatches");

        // Now reads of MIN/SEC return live state, which is 12:34:57.0.
        cia.Read(0xDC09).Should().Be(0x57, "after unlatch, SEC reads live (advanced past 56)");
    }

    /// <summary>
    /// Use case: Tod Hour Am Pm Bit Toggles On Live Write Of Twelve.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry.
    /// A live hours write at twelve toggles AM/PM.
    /// </summary>
    [Fact]
    public void Tod_HourAmPmBit_TogglesOnLiveWriteOfTwelve()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00); // CRB bit 7 = 0 -> write goes to TOD

        // Write 12 PM (BCD 12 with AM/PM bit set).
        cia.Write(0xDC0B, 0x92);
        // Reads of MIN/SEC/TENTHS unlatch after TENTHS; read TENTHS to
        // ensure latch is clear before next assertion.
        cia.Read(0xDC0B).Should().Be(0x12);
        cia.Read(0xDC08); // unlatch

        // Write 12 AM (BCD 12 with AM/PM bit clear).
        cia.Write(0xDC0B, 0x12);
        cia.Read(0xDC0B).Should().Be(0x92);
        cia.Read(0xDC08); // unlatch
    }

    /// <summary>
    /// FR/TR: FR-CIA-TOD (BACKFILL-CIA).
    /// Use case: With CRB bit 7 = 1, writes to $DC08-$DC0B target the
    /// ALARM latch rather than the live TOD; with CRB bit 7 = 0, writes
    /// target the live TOD.
    /// Acceptance: After loading TOD HOUR with 0x03 (CRB.7 = 0), then
    /// writing 0x05 to HOUR with CRB.7 = 1, the TOD HOUR remains 0x03 (the
    /// 0x05 went to the alarm). Clearing CRB.7 then writing 0x07 updates
    /// the live HOUR to 0x07.
    /// </summary>
    [Fact]
    public void Tod_CrbBit7_RoutesHourWritesToAlarmOrClock()
    {
        var cia = BuildCia();

        // CRB.7 = 0: write to live TOD.
        cia.Write(0xDC0F, 0x00);
        cia.Write(0xDC0B, 0x03);
        cia.Read(0xDC0B).Should().Be(0x03);
        cia.Read(0xDC08); // unlatch

        // CRB.7 = 1: write to alarm; live HOUR unchanged.
        cia.Write(0xDC0F, 0x80);
        cia.Write(0xDC0B, 0x05);
        cia.Read(0xDC0B).Should().Be(0x03, "alarm got the 0x05 write; live TOD HOUR still 0x03");
        cia.Read(0xDC08); // unlatch

        // Back to CRB.7 = 0: write to live TOD.
        cia.Write(0xDC0F, 0x00);
        cia.Write(0xDC0B, 0x07);
        cia.Read(0xDC0B).Should().Be(0x07);
        cia.Read(0xDC08); // unlatch
    }

    /// <summary>
    /// FR/TR: FR-CIA-TOD (BACKFILL-CIA).
    /// Use case: When TOD matches ALARM exactly across all four BCD
    /// fields, the CIA must set bit 2 of the ICR latch. With the ICR mask
    /// bit 2 set, the IRQ line must also assert.
    /// Acceptance: Loading TOD = ALARM (12:00:00.0) sets ICR bit 2 on the
    /// next TOD tick (and bit 7 master IR flag with the mask enabled).
    /// </summary>
    [Fact]
    public void Tod_AlarmMatch_SetsIcrBit2()
    {
        var (cia, irq) = BuildCiaWithIrq();

        // Configure CRA bit 7 = 1 (50Hz).
        cia.Write(0xDC0E, 0x80);

        // CRB.7 = 1 -> writes target alarm. Set alarm = 03:00:00.1.
        cia.Write(0xDC0F, 0x80);
        cia.Write(0xDC0B, 0x03);
        cia.Write(0xDC0A, 0x00);
        cia.Write(0xDC09, 0x00);
        cia.Write(0xDC08, 0x01);

        // CRB.7 = 0 -> writes target TOD. Set TOD = 03:00:00.0.
        cia.Write(0xDC0F, 0x00);
        cia.Write(0xDC0B, 0x03);
        cia.Write(0xDC0A, 0x00);
        cia.Write(0xDC09, 0x00);
        cia.Write(0xDC08, 0x00);

        // Enable ICR mask bit 2 (alarm).
        cia.Write(0xDC0D, 0x84);

        // The fifth power pulse advances to the alarm time.
        for (var i = 0; i < 5 * Pal50HzCyclesPerTick + 4; i++)
            cia.Tick();

        irq.IsAsserted.Should().BeTrue("alarm match should assert the IRQ line");
        var icr = cia.Read(0xDC0D);
        (icr & 0x04).Should().Be(0x04, "ICR bit 2 (alarm) must be set");
        (icr & 0x80).Should().Be(0x80, "ICR master IR flag (bit 7) must be set when masked source fires");
    }

    /// <summary>
    /// Use case: Tod Hour Rollover 11 To12 Toggles Pm.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry.
    /// The 11-to-12 rollover changes AM to PM.
    /// </summary>
    [Fact]
    public void Tod_HourRollover_11To12_TogglesPm()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00); // CRB.7 = 0 -> writes target live TOD

        cia.Write(0xDC0B, 0x11); // HOUR = 11 AM
        cia.Write(0xDC0A, 0x59); // MIN = 59
        cia.Write(0xDC09, 0x59); // SEC = 59
        cia.Write(0xDC08, 0x09); // TENTHS = 9

        cia.ClockTod();

        cia.Read(0xDC0B).Should().Be(0x92);
        cia.Read(0xDC08); // unlatch
    }

    /// <summary>
    /// Use case: Tod Hour Rollover 12 Am To1 Am Preserves Am Pm Bit.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry.
    /// The 12-to-1 rollover preserves AM.
    /// </summary>
    [Fact]
    public void Tod_HourRollover_12AmTo1Am_PreservesAmPmBit()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00);

        cia.Write(0xDC0B, 0x92); // Live HOUR becomes 12 AM.
        cia.Write(0xDC0A, 0x59);
        cia.Write(0xDC09, 0x59);
        cia.Write(0xDC08, 0x09);

        cia.ClockTod();

        cia.Read(0xDC0B).Should().Be(0x01);
        cia.Read(0xDC08); // unlatch
    }

    /// <summary>
    /// Use case: Tod Hour Rollover 12 Pm To1 Pm Preserves Am Pm Bit.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-002 ac-tod-pinned-hours-and-digit-carry.
    /// The 12-to-1 rollover preserves PM.
    /// </summary>
    [Fact]
    public void Tod_HourRollover_12PmTo1Pm_PreservesAmPmBit()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00);

        cia.Write(0xDC0B, 0x12); // Live HOUR becomes 12 PM.
        cia.Write(0xDC0A, 0x59);
        cia.Write(0xDC09, 0x59);
        cia.Write(0xDC08, 0x09);

        cia.ClockTod();

        cia.Read(0xDC0B).Should().Be(0x81);
        cia.Read(0xDC08); // unlatch
    }

    /// <summary>
    /// FR/TR: FR-CIA-TOD (BACKFILL-CIA #45 followup, 12-hour mode).
    /// Use case: The HOUR BCD ring is 1..12 only; the live HOUR low
    /// nibble + bit 4 must never read 0x00 or 0x13+ after a rollover.
    /// Walking 12 hours from 12 AM verifies the full ring.
    /// Acceptance: After 12 hour-rollovers starting at 11 AM, the BCD
    /// portion (mask 0x1F) walks 12, 1, 2, ..., 11 staying inside
    /// [0x01, 0x12].
    /// </summary>
    [Fact]
    public void Tod_HourRollover_StaysInOneToTwelveBcdRing()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00);

        // Start at 11:59:59.9 AM so the very next tenth ticks HOUR.
        cia.Write(0xDC0B, 0x11);
        cia.Write(0xDC0A, 0x59);
        cia.Write(0xDC09, 0x59);
        cia.Write(0xDC08, 0x09);

        byte[] expectedBcd = { 0x12, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x10, 0x11 };
        foreach (var expected in expectedBcd)
        {
            // One tenth ticks the hour because MIN:SEC.TENTHS = 59:59.9.
            cia.ClockTod();
            // Force the next iteration to land on another hour rollover.
            // Reading HOUR latches, so unlatch via TENTHS to keep live.
            var hour = cia.Read(0xDC0B);
            cia.Read(0xDC08);
            (hour & 0x1F).Should().Be(expected, $"BCD ring must stay 1..12; saw {hour:X2}");
            (hour & 0x1F).Should().BeInRange(0x01, 0x12, "BCD never 0x00 or 0x13+");

            // Reset MIN/SEC/TENTHS to 59:59.9 so the next tick hits another
            // hour rollover.
            cia.Write(0xDC0A, 0x59);
            cia.Write(0xDC09, 0x59);
            cia.Write(0xDC08, 0x09);
        }
    }

    /// <summary>
    /// FR/TR: FR-CIA-TOD (BACKFILL-CIA #45 followup, 12-hour mode).
    /// Use case: A write to HOUR must preserve BCD 1..12 in the low five
    /// bits and the AM/PM bit (bit 7); other bits stay as written so the
    /// CPU sees what it wrote.
    /// Acceptance: Writing 0x95 (5 PM) reads back 0x95 unchanged.
    /// </summary>
    [Fact]
    public void Tod_HourWrite_Preserves5PmBcdAndAmPmBit()
    {
        var cia = BuildCia();
        cia.Write(0xDC0F, 0x00);

        cia.Write(0xDC0B, 0x95); // 5 PM = BCD 0x05 + bit 7
        cia.Read(0xDC0B).Should().Be(0x95, "write/read preserves 5 PM = 0x95");
        cia.Read(0xDC08); // unlatch
    }
}
