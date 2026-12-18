using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule and TEST-SNP-002.
/// Check the coordinated drive clock, including instruction overshoot and its saved fraction.
/// </summary>
public sealed class C64NativeDriveClockScheduleTests
{
    private sealed record ClockAt(long Host, long Drive, long Stop, ushort Fraction);
    private sealed record Trace(ClockAt Loaded, ClockAt HostOnly, ClockAt FirstSync, ClockAt Ahead,
        ClockAt NativeSync, ClockAt Repeated, ClockAt SavedAgain, ClockAt RolledBack);

    // Pinned drivecpu.c:376-393 and native-1541-clock-schedule-debug-r3.
    // The first two extra requests split the native delta; the guest loops in a
    // three-cycle JMP, so the first split finishes the jump beyond its stop.
    private static readonly ClockAt Loaded = new(3360, 3407, 3407, 13474);
    private static readonly ClockAt HostOnly = Loaded with { Host = 3361 };
    private static readonly ClockAt FirstSync = new(3361, 3410, 3408, 14455);
    private static readonly ClockAt Ahead = new(3362, 3410, 3409, 15436);
    private static readonly ClockAt NativeSync = new(5391, 5468, 5468, 39805);

    /// <summary>Verify the clock, explicit synchronization, repeat and restore results.</summary>
    private static void AssertTrace(Trace actual) =>
        Assert.Equal(new Trace(Loaded, HostOnly, FirstSync, Ahead, NativeSync, NativeSync, FirstSync, Loaded), actual);

    /// <summary>
    /// Use case: Clock schedule mock rejects rebased stop lost fraction and early drive work.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Reject absolute scaling, premature work, truncated instructions and lost replay state.
    /// </summary>
    [Fact]
    public void Clock_schedule_mock_rejects_rebased_stop_lost_fraction_and_early_drive_work()
    {
        var scripted = new Trace(Loaded with { }, HostOnly with { }, FirstSync with { },
            Ahead with { }, NativeSync with { }, NativeSync with { }, FirstSync with { }, Loaded with { });
        AssertTrace(scripted);
        foreach (var wrong in new[]
        {
            scripted with { Loaded = Loaded with { Fraction = 0 } },
            scripted with { HostOnly = FirstSync },
            scripted with { FirstSync = FirstSync with { Drive = 3408 } },
            scripted with { FirstSync = FirstSync with { Stop = 3410 } },
            scripted with { Ahead = Ahead with { Drive = 3413 } },
            scripted with { NativeSync = NativeSync with { Drive = 5471, Stop = 5471 } },
            scripted with { NativeSync = NativeSync with { Fraction = 0 } },
            scripted with { Repeated = NativeSync with { Drive = 5471 } },
            scripted with { SavedAgain = FirstSync with { Fraction = 0 } },
            scripted with { RolledBack = Loaded with { Stop = 3409 } }
        })
            Assert.Throws<EqualException>(() => AssertTrace(wrong));
    }

    /// <summary>
    /// Use case: Native schedule resumes at the stock stop and fraction.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Exercise the coordinator and clocked drive CPU with the paused stock drive state.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_schedule_resumes_at_the_stock_stop_and_fraction()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "active-1541-via2-c64c.vsf");
        var image = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal("B866AFD2679BD03404EA14BC2948BEC939CF7C556E406B0BB3075EA0FB0C20D5",
            Convert.ToHexString(SHA256.HashData(image)));
        var native = await reader.ReadReadyAsync(reader.Prepare(image, rules), ViceMachineModel.C64CPal, cancellation);
        var savedDrive = Assert.Single(native.Continuation!.DriveCpus);
        AssertOriginalSavedDriveClock(savedDrive);
        var (hostClock, driveClock, drive, coordinator) = CreateOriginalClockScheduleRig(savedDrive);

        byte[] ordinary = coordinator.CaptureClockSnapshot();
        Assert.Equal((byte)1, ordinary[0]);
        hostClock.AdoptElapsedCycles((long)native.Port.Clk);
        coordinator.RestorePeripheralClock(drive, (long)savedDrive.Clock,
            new((long)savedDrive.LastHost, (long)savedDrive.StopClock, savedDrive.Fraction, savedDrive.SyncFactor));
        var loaded = Observe();
        var rollback = coordinator.CaptureClockRollback();
        coordinator.Step();
        var hostOnly = Observe();
        coordinator.SynchronizePeripheralSystemsToHost();
        var firstSync = Observe();
        byte[] captured = coordinator.CaptureClockSnapshot();
        Assert.Equal((byte)2, captured[0]);
        coordinator.Step();
        coordinator.SynchronizePeripheralSystemsToHost();
        var ahead = Observe();
        coordinator.Step(5391 - 3362);
        coordinator.SynchronizePeripheralSystemsToHost();
        var nativeSync = Observe();
        coordinator.SynchronizePeripheralSystemsToHost();
        var repeated = Observe();

        byte[] malformed = (byte[])captured.Clone();
        Array.Clear(malformed, malformed.Length - sizeof(uint), sizeof(uint));
        Assert.Throws<ArgumentException>(() => coordinator.RestoreClockSnapshot(malformed));
        Assert.Equal(repeated, Observe());
        coordinator.RestoreClockSnapshot(captured);
        var savedAgain = Observe();
        rollback();
        AssertTrace(new Trace(loaded, hostOnly, firstSync, ahead, nativeSync, repeated, savedAgain, Observe()));
        AssertOriginalOrdinaryClockRestore(coordinator, drive, ordinary, driveClock);

        ClockAt Observe()
        {
            return ObserveOriginalDriveSchedule(coordinator, drive, hostClock, driveClock, savedDrive);
        }
    }

    /// <summary>Constructs the same host, drive and coordinator in the same order and returns their original reference aliases.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-clock-schedule. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="savedDrive">Original savedDrive value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>The unchanged original result or reference aliases, preserving their construction and evaluation order.</returns>
    private static (SystemClock hostClock, SystemClock driveClock, Machine drive, SystemCoordinator coordinator) CreateOriginalClockScheduleRig(C64Native1541CpuContinuation savedDrive)
    {

        var hostBoard = new C64Descriptor();
        var hostBus = new BasicBus();
        var hostClock = new SystemClock(hostBoard.MasterClockHz);
        var host = new Machine(hostBoard, hostBus, hostClock, new DeviceRegistry(), new Mos6502(hostBus));
        var driveBus = new BasicBus();
        driveBus.RegisterDevice(new RamDevice(0, 0x07FF, savedDrive.Ram.ToArray()));
        var cpu = new Mos6502(driveBus)
        {
            A = savedDrive.A, X = savedDrive.X, Y = savedDrive.Y, S = savedDrive.S, P = savedDrive.P, PC = savedDrive.Pc
        };
        var driveBoard = new C1541Descriptor();
        var driveClock = new SystemClock(driveBoard.MasterClockHz, cpu, new InterruptLine(InterruptType.Irq));
        driveClock.Register(cpu);
        var drive = new Machine(driveBoard, driveBus, driveClock, new DeviceRegistry(), cpu);
        var coordinator = new SystemCoordinator();
        coordinator.AttachSystem(host);
        coordinator.AttachSystem(drive);
        return (hostClock, driveClock, drive, coordinator);
    }

    /// <summary>Checks the original paused native drive launch fields before constructing the schedule rig.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-clock-schedule. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="savedDrive">Original savedDrive value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalSavedDriveClock(C64Native1541CpuContinuation savedDrive)
    {
        Assert.Equal(8, savedDrive.Unit);
        Assert.Equal(66517u, savedDrive.SyncFactor);
        Assert.Equal(3360ul, savedDrive.LastHost);
        Assert.Equal((ushort)0x030F, savedDrive.Pc);
        Assert.Equal(new byte[] { 0x4C, 0x0F, 0x03 }, savedDrive.Ram.AsSpan().Slice(savedDrive.Pc, 3).ToArray());
    }

    /// <summary>Restores and steps the same ordinary clock snapshot after the original native scheduling checks.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-clock-schedule. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="coordinator">Original coordinator value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="drive">Original drive value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ordinary">Original ordinary value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="driveClock">Original driveClock value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalOrdinaryClockRestore(SystemCoordinator coordinator, Machine drive, byte[] ordinary, SystemClock driveClock)
    {

        coordinator.RestoreClockSnapshot(ordinary);
        Assert.Null(coordinator.ReadPeripheralClock(drive));
        Assert.Equal(ordinary, coordinator.CaptureClockSnapshot());
        coordinator.Step(3);
        Assert.Equal(3, driveClock.TotalCycles);
    }

    /// <summary>Keeps the local observer capture set and checks the same coordinator clocks before constructing its original observation.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-clock-schedule. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="coordinator">Original coordinator value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="drive">Original drive value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="hostClock">Original hostClock value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="driveClock">Original driveClock value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="savedDrive">Original savedDrive value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static ClockAt ObserveOriginalDriveSchedule(SystemCoordinator coordinator, Machine drive, SystemClock hostClock, SystemClock driveClock, C64Native1541CpuContinuation savedDrive)
{
        var schedule = coordinator.ReadPeripheralClock(drive)!.Value;
        Assert.Equal(hostClock.TotalCycles, coordinator.TotalHostCycles);
        Assert.Equal(savedDrive.SyncFactor, schedule.Scale);
        return new ClockAt(hostClock.TotalCycles, driveClock.TotalCycles, schedule.Stop, schedule.Fraction);
}
}
