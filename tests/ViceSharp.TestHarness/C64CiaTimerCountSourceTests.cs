using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Snapshots;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline.
/// Check the Timer A COUNT2/COUNT3 handoff from pinned VICE.
/// </summary>
public sealed class C64CiaTimerCountSourceTests
{
    private const ushort TimerALow = 0xdc04;
    private const ushort TimerAHigh = 0xdc05;
    private const ushort ControlA = 0xdc0e;

    /// <summary>
    /// Use case: Clock source mock rejects wrong timer transitions.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline.
    /// Verify all sampled windows and reject an early or missing count,
    /// a lost trailing gate, or an illicit change when writing the latch.
    /// </summary>
    [Fact]
    public void Clock_source_mock_rejects_wrong_timer_transitions()
    {
        ushort[][] native =
        [
            [0x1234, 0x1234, 0x1234, 0x1234],
            [0x1234, 0x1234, 0x1234, 0x1233, 0x1232],
            [0x1232, 0x1231, 0x1230, 0x1230],
            [0x1231, 0x1230, 0x1230]
        ];
        AssertWindows(native);
        Reject([[0x1234, 0x1234, 0x4434, 0x4434], native[1], native[2], native[3]]);
        Reject([[0x1234, 0x1233, 0x1232, 0x1231], native[1], native[2], native[3]]);
        Reject([native[0], [0x1234, 0x1234, 0x1233, 0x1232, 0x1231], native[2], native[3]]);
        Reject([native[0], [0x1234, 0x1234, 0x1234, 0x1234, 0x1233], native[2], native[3]]);
        Reject([native[0], native[1], [0x1232, 0x1231, 0x1231, 0x1231], native[3]]);
        Reject([native[0], native[1], native[2], [0x1231, 0x1231, 0x1231]]);
        Reject(native[..^1]);

        static void Reject(ushort[][] bad) => Assert.ThrowsAny<XunitException>(() => AssertWindows(bad));
    }

    /// <summary>
    /// Use case: Timer A observes the pinned count source windows.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline and FR-SNP-003.
    /// Bind the four windows to the board register and restore a captured
    /// timer with one pending PHI2 count remaining.
    /// </summary>
    [Theory]
    [InlineData("c64", Mos6526.ChipRevision.Mos6526)]
    [InlineData("c64c", Mos6526.ChipRevision.Mos6526A)]
    public void Timer_A_observes_the_pinned_count_source_windows(string model, Mos6526.ChipRevision revision)
    {
        var board = C64ViceStartupTests.CreateMachine(model, 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var chip = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        Assert.Equal(revision, chip.Revision);
        var bus = board.Bus;

        bus.Write(TimerALow, 0x34);
        bus.Write(TimerAHigh, 0x12);
        bus.Write(ControlA, 0x21);
        var cnt = new ushort[] { ReadCounter(bus), 0, 0, 0 };
        clock.Step(3);
        cnt[1] = ReadCounter(bus);
        bus.Write(TimerAHigh, 0x44);
        cnt[2] = ReadCounter(bus);
        clock.Step(3);
        cnt[3] = ReadCounter(bus);

        bus.Write(ControlA, 0x01);
        var intoPhi2 = ReadWindow(bus, clock, 5);
        bus.Write(ControlA, 0x21);
        var intoCnt = new ushort[] { ReadCounter(bus), 0, 0, 0 };
        clock.Step();
        intoCnt[1] = ReadCounter(bus);
        var saved = C64ChipExecutionImage.Capture(board);
        clock.Step();
        intoCnt[2] = ReadCounter(bus);
        clock.Step();
        intoCnt[3] = ReadCounter(bus);

        saved.Restore(board);
        var restored = ReadWindow(bus, clock, 3);
        AssertWindows([cnt, intoPhi2, intoCnt, restored]);
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline. Read the mapped counter.</summary>
    private static ushort ReadCounter(IBus bus) => (ushort)(bus.Read(TimerALow) | (bus.Read(TimerAHigh) << 8));

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline. Sample before and after each gate.</summary>
    private static ushort[] ReadWindow(IBus bus, SystemClock clock, int count)
    {
        var results = new ushort[count];
        results[0] = ReadCounter(bus);
        for (int index = 1; index < count; index++)
        {
            clock.Step();
            results[index] = ReadCounter(bus);
        }
        return results;
    }

    /// <summary>2026-11-26, FR-CIA-001 ac-timer-a-count-source-pipeline. Assert every source clock.</summary>
    private static void AssertWindows(ushort[][] actual)
    {
        ushort[][] expected =
        [
            [0x1234, 0x1234, 0x1234, 0x1234],
            [0x1234, 0x1234, 0x1234, 0x1233, 0x1232],
            [0x1232, 0x1231, 0x1230, 0x1230],
            [0x1231, 0x1230, 0x1230]
        ];
        Assert.Equal(expected, actual);
    }
}
