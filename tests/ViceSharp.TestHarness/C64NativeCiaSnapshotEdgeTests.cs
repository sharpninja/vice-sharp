using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-cia-snapshot-flag-ack and TEST-SNP-002/ac-01.
/// Specify the stock CIA state at snapshot observation and after serial direction changes.
/// </summary>
/// <remarks>
/// Expectations are derived from ciacore.c in VICE cc67418cba58e71d8e70fd353e9de47199ad2075.
/// Clocks are CIA source clocks. Interrupt masks and both timers are disabled in these cases.
/// </remarks>
public sealed class C64NativeCiaSnapshotEdgeTests
{
    private sealed record FlagObservation(int Clock, byte Flags, byte AckFlags);

    private sealed record FlagTimeline(FlagObservation BeforeRead, byte ReadValue,
        FlagObservation AfterRead, FlagObservation BeforeAckProbe, FlagObservation? AfterNewEdge,
        FlagObservation AckProbe, FlagObservation NextProbe);

    private sealed record SerialObservation(int Clock, bool OutputMode, bool ForceFinish,
        uint Delay, int? Alarm, byte Flags);

    private sealed record SerialTimeline(SerialObservation Applied, SerialObservation AfterWrite,
        SerialObservation FirstClose, SerialObservation SecondClose, SerialObservation ThirdClose);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-cia-snapshot-flag-ack.
    /// Verify the immediate MOS6526 and delayed MOS6526A acknowledgement, including a new
    /// FLAG at the acknowledgement clock before the old acknowledgement stage is processed.
    /// Use case: Compare scripted MOS6526 and MOS6526A FLAG observations around an ICR acknowledgement.
    /// Acceptance: The snapshot probe reflects the due acknowledgement and preserves a new FLAG edge at that boundary.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Mock_snapshot_FLAG_acknowledgement_keeps_only_a_new_edge(bool fast, bool newEdge)
    {
        var beforeRead = new FlagObservation(100, 0x10, 0);
        var afterRead = fast ? new FlagObservation(100, 0x10, 0x90) : new FlagObservation(100, 0, 0);
        var beforeAckProbe = afterRead with { Clock = 101 };
        var afterEdge = newEdge ? new FlagObservation(102, 0x10, fast ? (byte)0x80 : (byte)0) : null;
        var ackProbe = new FlagObservation(102, newEdge ? (byte)0x10 : (byte)0, 0);
        var nextProbe = ackProbe with { Clock = 103 };
        var observed = new FlagTimeline(beforeRead, 0x10, afterRead, beforeAckProbe, afterEdge, ackProbe, nextProbe);
        AssertFlagTimeline(fast, newEdge, observed);

        Reject(observed with { BeforeRead = beforeRead with { Flags = 0 } });
        Reject(observed with { ReadValue = 0 });
        Reject(observed with { AfterRead = fast ? new FlagObservation(100, 0, 0) : new FlagObservation(100, 0x10, 0x90) });
        Reject(observed with { AfterRead = afterRead with { AckFlags = (byte)(afterRead.AckFlags ^ 0x10) } });
        Reject(observed with { BeforeAckProbe = beforeAckProbe with { Flags = (byte)(beforeAckProbe.Flags ^ 0x10) } });
        Reject(observed with { AfterNewEdge = newEdge ? null : new FlagObservation(102, 0x10, 0) });
        if (afterEdge is not null)
        {
            Reject(observed with { AfterNewEdge = afterEdge with { Clock = 103 } });
            Reject(observed with { AfterNewEdge = afterEdge with { AckFlags = (byte)(afterEdge.AckFlags | 0x10) } });
        }

        Reject(observed with { AckProbe = ackProbe with { Clock = 101 } });
        Reject(observed with { AckProbe = ackProbe with { Flags = (byte)(ackProbe.Flags ^ 0x10) } });
        Reject(observed with { AckProbe = ackProbe with { AckFlags = 0x90 } });
        Reject(observed with { NextProbe = nextProbe with { Flags = (byte)(nextProbe.Flags ^ 0x10) } });

        void Reject(FlagTimeline wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertFlagTimeline(fast, newEdge, wrong));
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01.
    /// Verify the saved serial force-finish bit causes the first input-to-output write to
    /// schedule completion and produces the SDR interrupt flag two source clocks later.
    /// TR-LOCKSTEP-VSF-001/ac-04.
    /// Use case: Compare scripted serial direction changes with the saved force-finish bit set and clear.
    /// Acceptance: Only the set bit schedules completion, and the SDR flag appears only at the due clock.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mock_snapshot_serial_force_finish_sets_SDR_flag_only_at_due_clock(bool savedForceFinish)
    {
        var applied = new SerialObservation(199, false, savedForceFinish, 0xF000, null, 0);
        var afterWrite = new SerialObservation(200, true, false, 0xF000, null, 0);
        var firstClose = afterWrite;
        var secondClose = afterWrite with { Clock = 201 };
        var thirdClose = afterWrite with { Clock = 202 };
        if (savedForceFinish)
        {
            afterWrite = afterWrite with { Delay = 0xF200, Alarm = 200 };
            firstClose = firstClose with { Delay = 0xF400, Alarm = 201 };
            secondClose = secondClose with { Delay = 0xF800, Alarm = 202 };
            thirdClose = thirdClose with { Flags = 0x08 };
        }

        var observed = new SerialTimeline(applied, afterWrite, firstClose, secondClose, thirdClose);
        AssertSerialTimeline(savedForceFinish, observed);

        Reject(observed with { Applied = applied with { ForceFinish = !savedForceFinish } });
        Reject(observed with { Applied = applied with { OutputMode = true } });
        Reject(observed with { AfterWrite = afterWrite with { OutputMode = false } });
        Reject(observed with { AfterWrite = afterWrite with { ForceFinish = true } });
        Reject(observed with { AfterWrite = afterWrite with { Alarm = savedForceFinish ? null : 200 } });
        Reject(observed with { FirstClose = firstClose with { Delay = firstClose.Delay ^ 0x0200 } });
        Reject(observed with { SecondClose = secondClose with { Flags = 0x08 } });
        Reject(observed with { SecondClose = secondClose with { Alarm = savedForceFinish ? 203 : 202 } });
        Reject(observed with { ThirdClose = thirdClose with { Flags = (byte)(thirdClose.Flags ^ 0x08) } });
        Reject(observed with { ThirdClose = thirdClose with { Alarm = 203 } });

        void Reject(SerialTimeline wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertSerialTimeline(savedForceFinish, wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-cia-snapshot-flag-ack.
    /// Bind the mock-validated FLAG timeline to the clocked chip and native snapshot probe.
    /// Use case: Sample the clocked CIA snapshot probe after an ICR read, with and without a new FLAG edge.
    /// Acceptance: The probe matches the immediate or delayed acknowledgement timeline for the chip revision and retains a new edge.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Chip_snapshot_FLAG_acknowledgement_keeps_only_a_new_edge(bool fast, bool newEdge)
    {
        const ushort icr = 0xDC0D;
        var cia = CreateCia(fast ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526);
        for (int cycle = 0; cycle < 98; cycle++)
            cia.Tick();
        cia.TriggerFlagPin();
        cia.Tick();
        cia.Tick();
        var beforeRead = Observe(cia.Peek(icr));
        byte readValue = cia.Read(icr);
        var afterRead = Observe(cia.Peek(icr));

        cia.Tick();
        var beforeAckProbe = Probe();
        cia.Tick();
        FlagObservation? afterNewEdge = null;
        if (newEdge)
        {
            cia.TriggerFlagPin();
            afterNewEdge = Observe(cia.Peek(icr));
        }

        var ackProbe = Probe();
        cia.Tick();
        var nextProbe = Probe();
        AssertFlagTimeline(fast, newEdge,
            new FlagTimeline(beforeRead, readValue, afterRead, beforeAckProbe, afterNewEdge, ackProbe, nextProbe));

        FlagObservation Probe() => Observe(cia.ReadNativeSnapshotInterruptFlags());

        FlagObservation Observe(byte flags)
        {
            var pipeline = cia.CaptureIrqPipeline();
            return new FlagObservation(checked((int)pipeline.Clock), flags, pipeline.AckFlags);
        }
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01.
    /// Transfer the saved serial state through native apply, then clock the actual CRA write
    /// and SDR alarm with the mock-validated timeline.
    /// TR-LOCKSTEP-VSF-001/ac-04.
    /// Use case: Apply the saved serial state to the CIA and clock the first CRA direction change.
    /// Acceptance: The live alarm and SDR flag follow the scripted due-clock timeline for both values of the saved force-finish bit.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Chip_snapshot_serial_force_finish_sets_SDR_flag_only_at_due_clock(bool savedForceFinish)
    {
        const ushort cra = 0xDC0E;
        var cia = CreateCia(Mos6526.ChipRevision.Mos6526);
        for (int cycle = 0; cycle < 199; cycle++)
            cia.Tick();

        var saved = new C64NativeCiaSerialContinuation(AlarmClock: null, Delay: 0xF000, HalfEdges: 0,
            Shifter: 0, Sdr: 0, Buffered: false, CntOutput: true, ForceFinish: savedForceFinish,
            SpInput: true, CntInput: true);
        C64ViceSnapshotStateBridge.ApplyCiaSerial(cia, cra: 0, saved, savedClock: 199);
        var applied = Observe(closed: false);

        cia.Tick();
        cia.Write(cra, 0x40);
        var afterWrite = Observe(closed: false);
        cia.Tick();
        var firstClose = Observe(closed: true);
        cia.Tick();
        var secondClose = Observe(closed: true);
        cia.Tick();
        var thirdClose = Observe(closed: true);
        AssertSerialTimeline(savedForceFinish, new SerialTimeline(applied, afterWrite, firstClose, secondClose, thirdClose));

        SerialObservation Observe(bool closed)
        {
            var serial = cia.CaptureSerialOutput();
            var pipeline = cia.CaptureIrqPipeline();
            // After Tick, the next chip clock differs from the source clock of the close.
            int clock = checked((int)pipeline.Clock) - (closed ? 1 : 0);
            int? alarm = serial.NativeAlarm is { } deadline ? checked((int)deadline) : null;
            return new SerialObservation(clock, (cia.Peek(cra) & 0x40) != 0, serial.ForceFinish,
                serial.Delay, alarm, pipeline.Flags);
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-cia-snapshot-flag-ack and TEST-SNP-002/ac-01.
    /// Create the isolated production chip with no external timers, memory files, or devices.
    /// </summary>
    private static Mos6526 CreateCia(Mos6526.ChipRevision revision) =>
        new(new BasicBus(), new InterruptLine(InterruptType.Irq)) { BaseAddress = 0xDC00, Revision = revision };

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-cia-snapshot-flag-ack.
    /// Compare the raw latch and pending acknowledgement before and after the stock writer's
    /// current-slot update. Pinned ciacore.c lines 374-393, 594-599, 1327-1358 and 2221-2230.
    /// </summary>
    private static void AssertFlagTimeline(bool fast, bool newEdge, FlagTimeline observed)
    {
        Assert.Equal(new FlagObservation(100, 0x10, 0), observed.BeforeRead);
        Assert.Equal(0x10, observed.ReadValue);
        Assert.Equal(fast ? new FlagObservation(100, 0x10, 0x90) : new FlagObservation(100, 0, 0),
            observed.AfterRead);
        Assert.Equal(fast ? new FlagObservation(101, 0x10, 0x90) : new FlagObservation(101, 0, 0),
            observed.BeforeAckProbe);
        Assert.Equal(newEdge ? new FlagObservation(102, 0x10, fast ? (byte)0x80 : (byte)0) : null,
            observed.AfterNewEdge);
        Assert.Equal(new FlagObservation(102, newEdge ? (byte)0x10 : (byte)0, 0), observed.AckProbe);
        Assert.Equal(new FlagObservation(103, newEdge ? (byte)0x10 : (byte)0, 0), observed.NextProbe);
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Compare the input-mode restore, the write before
    /// alarm dispatch, and each alarm close. Pinned ciacore.c lines 690-735, 1020-1034,
    /// 1709-1713, 1804-1829, 2327-2331 and 2523-2526.
    /// </summary>
    private static void AssertSerialTimeline(bool savedForceFinish, SerialTimeline observed)
    {
        Assert.Equal(new SerialObservation(199, false, savedForceFinish, 0xF000, null, 0), observed.Applied);
        Assert.Equal(savedForceFinish
            ? new SerialObservation(200, true, false, 0xF200, 200, 0)
            : new SerialObservation(200, true, false, 0xF000, null, 0), observed.AfterWrite);
        Assert.Equal(savedForceFinish
            ? new SerialObservation(200, true, false, 0xF400, 201, 0)
            : new SerialObservation(200, true, false, 0xF000, null, 0), observed.FirstClose);
        Assert.Equal(savedForceFinish
            ? new SerialObservation(201, true, false, 0xF800, 202, 0)
            : new SerialObservation(201, true, false, 0xF000, null, 0), observed.SecondClose);
        Assert.Equal(new SerialObservation(202, true, false, 0xF000, null,
            savedForceFinish ? (byte)0x08 : (byte)0), observed.ThirdClose);
    }
}
