using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-001 ac-07 and ac-stopped-timer-b-force-load.
/// Check the exact Timer B reload boundary on both C64 CIA slots.
/// </summary>
public sealed class C64CiaTimerForceLoadTests
{
    /// <summary>
    /// Use case: Stopped timer contract rejects early late partial or interrupting load.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-stopped-timer-b-force-load.
    /// Pinned ciatimer.c:145-150 and ciatimer.h:324-334 define the clock window.
    /// </summary>
    [Fact]
    public void Stopped_timer_contract_rejects_early_late_partial_or_interrupting_load()
    {
        TimerObservation[] native =
        [
            new(0, 0x3412, 0, 0), new(1, 0x3412, 0, 0), new(2, 0x3456, 0, 0), new(3, 0x3456, 0, 0)
        ];
        AssertForceLoadWindow(native);

        Reject([native[0] with { Counter = 0x3456 }, native[1], native[2], native[3]]);
        Reject([native[0], native[1] with { Counter = 0x3456 }, native[2], native[3]]);
        Reject([native[0], native[1], native[2] with { Counter = 0x3412 }, native[3]]);
        Reject([native[0], native[1], native[2] with { Counter = 0x0056 }, native[3]]);
        Reject([native[0], native[1], native[2] with { Control = 0x10 }, native[3]]);
        Reject([native[0], native[1], native[2] with { Control = 0x01 }, native[3]]);
        Reject([native[0], native[1], native[2] with { TimerBFlag = 0x02 }, native[3]]);
        Reject(native[..^1]);

        static void Reject(TimerObservation[] bad) =>
            Assert.ThrowsAny<XunitException>(() => AssertForceLoadWindow(bad));
    }

    /// <summary>
    /// Use case: Stopped timer loads on second clock.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-stopped-timer-b-force-load.
    /// Tick the loaded C64 board from the CRB write through the reload gate.
    /// </summary>
    [Theory]
    [InlineData("c64", DeviceRole.Cia1, 0xdc00, Mos6526.ChipRevision.Mos6526)]
    [InlineData("c64", DeviceRole.Cia2, 0xdd00, Mos6526.ChipRevision.Mos6526)]
    [InlineData("c64c", DeviceRole.Cia1, 0xdc00, Mos6526.ChipRevision.Mos6526A)]
    [InlineData("c64c", DeviceRole.Cia2, 0xdd00, Mos6526.ChipRevision.Mos6526A)]
    public void Stopped_timer_loads_on_second_clock(string model, DeviceRole role, ushort address, Mos6526.ChipRevision revision)
    {
        var board = C64ViceStartupTests.CreateMachine(model, 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(role));
        Assert.Equal(revision, cia.Revision);
        var bus = board.Bus;
        ushort low = (ushort)(address + 6);
        ushort high = (ushort)(address + 7);
        ushort control = (ushort)(address + 15);
        ushort icr = (ushort)(address + 13);
        bus.Write(control, 0);
        bus.Write(low, 0x12);
        bus.Write(high, 0x34);
        bus.Write(low, 0x56);
        bus.Write(control, 0x10);

        var observed = new List<TimerObservation>();
        long writtenAt = clock.TotalCycles;
        for (int index = 0; index <= 3; index++)
        {
            ushort counter = (ushort)(bus.Read(low) | (bus.Read(high) << 8));
            observed.Add(new(clock.TotalCycles - writtenAt, counter, bus.Read(control), (byte)(bus.Read(icr) & 0x02)));
            if (index < 3)
                clock.Step();
        }
        AssertForceLoadWindow(observed.ToArray());
    }

    /// <summary>
    /// 2026-11-26, FR-CIA-001 ac-stopped-timer-b-force-load. Check all four
    /// clocks, the full counter, the strobe and the Timer B interrupt flag.
    /// </summary>
    private static void AssertForceLoadWindow(TimerObservation[] actual)
    {
        TimerObservation[] expected =
        [
            new(0, 0x3412, 0, 0), new(1, 0x3412, 0, 0), new(2, 0x3456, 0, 0), new(3, 0x3456, 0, 0)
        ];
        Assert.Equal(expected, actual);
    }

    private sealed record TimerObservation(long Clock, ushort Counter, byte Control, byte TimerBFlag);
}
