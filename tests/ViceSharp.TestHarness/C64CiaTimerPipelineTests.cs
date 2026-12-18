using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Snapshots;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-001. Validate cascade STEP, one-shot sampling, and writes
/// during LOAD against the transition in pinned VICE ciatimer.c and ciatimer.h.
/// </summary>
public sealed class C64CiaTimerPipelineTests
{
    private const ushort PortB = 0xdc01;
    private const ushort TimerA = 0xdc04;
    private const ushort TimerB = 0xdc06;
    private const ushort ControlA = 0xdc0e;
    private const ushort ControlB = 0xdc0f;

    private enum Window
    {
        Cascade,
        RestoredCascade,
        ZeroCascadePulse,
        ForceLoad,
        IntoPhi2,
        IntoCnt,
        OneShot,
        Latch
    }

    /// <summary>
    /// Use case: Timer pipeline mock rejects incorrect clock and register observations.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-b-clock-and-cascade-pipeline,
    /// ac-timer-one-shot-underflow-window, and ac-timer-latch-writes-during-load.
    /// Check all shared assertions against scripted inputs and reject an
    /// early count, a lost step, a late load, an early stop, and wrong writes.
    /// </summary>
    [Fact]
    public void Timer_pipeline_mock_rejects_incorrect_clock_and_register_observations()
    {
        CheckMock(Window.Cascade, [2, 2, 2, 2, 2, 2, 1, 1, 1, 0, 0, 2], 4, 1);
        CheckMock(Window.RestoredCascade, [2, 2, 1, 1, 1, 0, 0, 2], 2, 2);
        CheckMock(Window.ZeroCascadePulse, [0, 0, 0, 0, 0, 128, 0], 4, 128);
        CheckMock(Window.ForceLoad, [0x3412, 0x3412, 0x3456], 2, 0x3412);
        CheckMock(Window.IntoPhi2, [0x1234, 0x1234, 0x1234, 0x1233], 2, 0x1233);
        CheckMock(Window.IntoCnt, [0x1233, 0x1232, 0x1231, 0x1231], 2, 0x1232);
        CheckMock(Window.OneShot, [0x10001, 2, 0x10001, 2, 0x10001, 0x10002], 3, 0x10002);
        CheckMock(Window.Latch, [2, 0x34, 0x1234, 0x1234, 0x1234, 0x1234], 1, 2);
    }

    /// <summary>
    /// Use case: Timer B replays the native cascade windows.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-b-clock-and-cascade-pipeline and FR-SNP-003.
    /// Observe both cascade modes and restore with a STEP pending.
    /// Also exercise the PHI2 transition, a zero counter, and independent LOAD.
    /// </summary>
    [Theory]
    [InlineData("c64", Mos6526.ChipRevision.Mos6526, 0x41)]
    [InlineData("c64", Mos6526.ChipRevision.Mos6526, 0x61)]
    [InlineData("c64c", Mos6526.ChipRevision.Mos6526A, 0x41)]
    [InlineData("c64c", Mos6526.ChipRevision.Mos6526A, 0x61)]
    public void Timer_B_replays_the_native_cascade_windows(
        string model, Mos6526.ChipRevision revision, byte cascadeControl)
    {
        var board = C64ViceStartupTests.CreateMachine(model, 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var chip = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        Assert.Equal(revision, chip.Revision);
        var bus = board.Bus;
        SetLatch(bus, TimerA, 2);
        SetLatch(bus, TimerB, 2);
        bus.Write(ControlB, cascadeControl);
        bus.Write(ControlA, 1);
        var throughStep = Sample(() => ReadCounter(bus, TimerB), () => clock.Step(), 5);
        var image = C64ChipExecutionImage.Capture(board);
        var afterStep = Sample(() => ReadCounter(bus, TimerB), () => clock.Step(), 8);
        AssertWindow(Window.Cascade, [..throughStep, ..afterStep[1..]]);
        image.Restore(board);
        AssertWindow(Window.RestoredCascade, Sample(() => ReadCounter(bus, TimerB), () => clock.Step(), 8));

        var (zeroBus, zeroChip) = SetUp(revision);
        SetLatch(zeroBus, TimerA, 2);
        SetLatch(zeroBus, TimerB, 0);
        zeroBus.Write(ControlB, (byte)(cascadeControl | 2));
        zeroBus.Write(ControlA, 1);
        AssertWindow(Window.ZeroCascadePulse, Sample(() => zeroBus.Read(PortB) & 128, zeroChip.Tick, 7));

        var (loadBus, loadChip) = SetUp(revision);
        SetLatch(loadBus, TimerB, 0x3412);
        loadBus.Write(ControlB, cascadeControl);
        loadBus.Write(TimerB, 0x56);
        loadBus.Write(ControlB, (byte)(cascadeControl | 0x10));
        AssertWindow(Window.ForceLoad, Sample(() => ReadCounter(loadBus, TimerB), loadChip.Tick, 3));

        var (phiBus, phiChip) = SetUp(revision);
        SetLatch(phiBus, TimerB, 0x1234);
        phiBus.Write(ControlB, 0x21);
        phiBus.Write(ControlB, 1);
        AssertWindow(Window.IntoPhi2, Sample(() => ReadCounter(phiBus, TimerB), phiChip.Tick, 4));
        phiBus.Write(ControlB, 0x21);
        AssertWindow(Window.IntoCnt, Sample(() => ReadCounter(phiBus, TimerB), phiChip.Tick, 4));
    }

    /// <summary>
    /// Use case: One shot changes obey the underflow window.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-timer-one-shot-underflow-window.
    /// Sample readable START and the counter around the same underflow.
    /// </summary>
    [Theory]
    [InlineData(Mos6526.ChipRevision.Mos6526, TimerA, ControlA)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, TimerA, ControlA)]
    [InlineData(Mos6526.ChipRevision.Mos6526, TimerB, ControlB)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, TimerB, ControlB)]
    public void One_shot_changes_obey_the_underflow_window(
        Mos6526.ChipRevision revision, ushort timer, ushort control)
    {
        AssertWindow(Window.OneShot, [..Observe(1, 9, 3), ..Observe(9, 1, 3), ..Observe(9, 1, 2)]);

        int[] Observe(byte start, byte next, int writeAfter)
        {
            var (bus, chip) = SetUp(revision);
            SetLatch(bus, timer, 2);
            bus.Write(control, start);
            for (int gate = 1; gate <= 3; gate++)
            {
                chip.Tick();
                if (gate == writeAfter)
                    bus.Write(control, next);
            }
            return Sample(() => ((bus.Read(control) & 1) << 16) | ReadCounter(bus, timer), chip.Tick, 2);
        }
    }

    /// <summary>
    /// Use case: Latch writes follow the active load gate.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-001 ac-03, ac-06, and ac-timer-latch-writes-during-load.
    /// Verify the underflow clock, both LOAD write effects, and the same writes
    /// after the window closes.
    /// </summary>
    [Theory]
    [InlineData(Mos6526.ChipRevision.Mos6526, TimerA, ControlA)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, TimerA, ControlA)]
    [InlineData(Mos6526.ChipRevision.Mos6526, TimerB, ControlB)]
    [InlineData(Mos6526.ChipRevision.Mos6526A, TimerB, ControlB)]
    public void Latch_writes_follow_the_active_load_gate(
        Mos6526.ChipRevision revision, ushort timer, ushort control)
    {
        var (bus, chip) = SetUp(revision);
        SetLatch(bus, timer, 2);
        bus.Write(control, 1);
        for (int gate = 0; gate < 4; gate++)
            chip.Tick();

        int reloaded = ReadCounter(bus, timer);
        bus.Write(timer, 0x34);
        int lowDuringLoad = ReadCounter(bus, timer);
        bus.Write((ushort)(timer + 1), 0x12);
        int highDuringLoad = ReadCounter(bus, timer);
        chip.Tick();
        int afterLoad = ReadCounter(bus, timer);
        bus.Write(timer, 0x56);
        int lowAfterLoad = ReadCounter(bus, timer);
        bus.Write((ushort)(timer + 1), 0x78);
        AssertWindow(Window.Latch, [reloaded, lowDuringLoad, highDuringLoad, afterLoad, lowAfterLoad, ReadCounter(bus, timer)]);
    }

    /// <summary>2026-11-26, FR-CIA-001. Create a standalone CIA bus at reset.</summary>
    private static (BasicBus Bus, Mos6526 Chip) SetUp(Mos6526.ChipRevision revision)
    {
        var bus = new BasicBus();
        var chip = new Mos6526(bus, new InterruptLine(InterruptType.Irq)) { BaseAddress = 0xdc00, Revision = revision };
        chip.Reset();
        bus.RegisterDevice(chip);
        return (bus, chip);
    }

    /// <summary>2026-11-26, FR-CIA-001. Set initial latch bytes through the mapped bus.</summary>
    private static void SetLatch(IBus bus, ushort timer, ushort value)
    {
        bus.Write(timer, (byte)value);
        bus.Write((ushort)(timer + 1), (byte)(value >> 8));
    }

    /// <summary>2026-11-26, FR-CIA-001. Read both current counter bytes at the same gate.</summary>
    private static int ReadCounter(IBus bus, ushort timer) => bus.Read(timer) | (bus.Read((ushort)(timer + 1)) << 8);

    /// <summary>2026-11-26, FR-CIA-001. Sample the initial state and each following gate.</summary>
    private static int[] Sample(Func<int> observe, Action tick, int length)
    {
        var result = new int[length];
        result[0] = observe();
        for (int index = 1; index < length; index++)
        {
            tick();
            result[index] = observe();
        }
        return result;
    }

    /// <summary>2026-11-26, FR-CIA-001. Run the same gate sampler and assertion with scripted register values.</summary>
    private static void CheckMock(Window window, int[] correct, int wrongGate, int wrongValue)
    {
        int gate = 0;
        AssertWindow(window, Sample(() => correct[gate], () => gate++, correct.Length));
        Assert.ThrowsAny<XunitException>(() => AssertWindow(window, correct[..^1]));
        int[] wrong = (int[])correct.Clone();
        wrong[wrongGate] = wrongValue;
        gate = 0;
        Assert.ThrowsAny<XunitException>(() => AssertWindow(window, Sample(() => wrong[gate], () => gate++, wrong.Length)));
    }

    /// <summary>2026-11-26, FR-CIA-001. Exact expected states transcribed from pinned VICE timer transitions.</summary>
    private static void AssertWindow(Window window, int[] actual)
    {
        int[] expected = window switch
        {
            Window.Cascade => [2, 2, 2, 2, 2, 2, 1, 1, 1, 0, 0, 2],
            Window.RestoredCascade => [2, 2, 1, 1, 1, 0, 0, 2],
            Window.ZeroCascadePulse => [0, 0, 0, 0, 0, 128, 0],
            Window.ForceLoad => [0x3412, 0x3412, 0x3456],
            Window.IntoPhi2 => [0x1234, 0x1234, 0x1234, 0x1233],
            Window.IntoCnt => [0x1233, 0x1232, 0x1231, 0x1231],
            Window.OneShot => [0x10001, 2, 0x10001, 2, 0x10001, 0x10002],
            Window.Latch => [2, 0x34, 0x1234, 0x1234, 0x1234, 0x1234],
            _ => throw new ArgumentOutOfRangeException(nameof(window))
        };
        Assert.Equal(expected, actual);
    }
}
