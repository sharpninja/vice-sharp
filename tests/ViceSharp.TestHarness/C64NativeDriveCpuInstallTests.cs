using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install and TEST-SNP-002.
/// Check the managed drive's initial CPU boundary and its first stock catch-up windows.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-install). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeDriveCpuInstallTests
{
    private sealed record Boundary(long Host, long Drive, long LastHost, long Stop, ushort Fraction, uint Scale,
        ushort Pc, byte A, byte X, byte Y, byte S, byte P, byte LastData, string RamSha256);
    private sealed record Trace(Boundary Loaded, Boundary FirstCatchUp, Boundary SecondCatchUp,
        bool MissingRejected, bool WrongUnitRejected, bool ClockRejected, bool TruncatedRamRejected);

    // The register and clock rows come from native-1541-first-resume-r1/receipt.json.
    // DRIVECPU0 at offset 66862 supplies a separate SHA-256 over all 2048 physical bytes.
    private static readonly Boundary Loaded = new(3360, 3407, 3360, 3407, 13474, 66517,
        0x030F, 0x02, 0x00, 0x20, 0x00, 0x20, 0x03,
        "636F18D3B00A3E2E6E41B911AA2F45976FBBE516AB95D35D8A05B163B474A2E1");
    private static readonly Boundary First = Loaded with { Host = 3363, Drive = 3410, LastHost = 3363, Stop = 3410, Fraction = 16417 };
    private static readonly Boundary Second = Loaded with { Host = 3367, Drive = 3416, LastHost = 3367, Stop = 3414, Fraction = 20341 };

    /// <summary>Require stock boundary equality and preflight rejection without mutation.</summary>
    private static void AssertTrace(Trace actual) => Assert.Equal(new Trace(Loaded, First, Second,
        MissingRejected: true, WrongUnitRejected: true, ClockRejected: true, TruncatedRamRejected: true), actual);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order, TEST-SNP-002.
    /// The stock drive state must be present at its stage and still present when FSDRIVE finishes.
    /// </summary>
    private static void AssertDriveStage(Boundary? drive, Boundary? fsDrive)
    {
        Assert.Equal(Loaded, drive);
        Assert.Equal(Loaded, fsDrive);
    }

    /// <summary>
    /// Use case: Drive cpu install mock rejects reset vector bootstrap and lost ram.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Challenge all register and physical-state fields, the bootstrap, and incomplete staging.
    /// </summary>
    [Fact]
    public void Drive_cpu_install_mock_rejects_reset_vector_bootstrap_and_lost_ram()
    {
        var correct = new Trace(Loaded with { }, First with { }, Second with { }, true, true, true, true);
        AssertTrace(correct);
        foreach (var incorrect in new[]
        {
            correct with { Loaded = Loaded with { Pc = 0xEAA0 } },
            correct with { Loaded = Loaded with { A = 0 } },
            correct with { Loaded = Loaded with { X = 1 } },
            correct with { Loaded = Loaded with { Y = 0 } },
            correct with { Loaded = Loaded with { S = 0xFF } },
            correct with { Loaded = Loaded with { P = 0x24 } },
            correct with { Loaded = Loaded with { LastData = 0xFF } },
            correct with { Loaded = Loaded with { Drive = 3410 } },
            correct with { Loaded = Loaded with { LastHost = 3407 } },
            correct with { Loaded = Loaded with { Scale = 65536 } },
            correct with { Loaded = Loaded with { RamSha256 = "00" } },
            correct with { FirstCatchUp = First with { Drive = 3411 } },
            correct with { FirstCatchUp = First with { Pc = 0x0310 } },
            correct with { SecondCatchUp = Second with { Stop = 3416 } },
            correct with { SecondCatchUp = Second with { Fraction = 0 } },
            correct with { MissingRejected = false },
            correct with { WrongUnitRejected = false },
            correct with { ClockRejected = false },
            correct with { TruncatedRamRejected = false }
        })
            Assert.Throws<EqualException>(() => AssertTrace(incorrect));

        AssertDriveStage(Loaded with { }, Loaded with { });
        Assert.Throws<EqualException>(() => AssertDriveStage(Loaded with { Pc = 0xEAA0 }, Loaded));
        Assert.Throws<EqualException>(() => AssertDriveStage(Loaded with { RamSha256 = "00" }, Loaded));
        Assert.Throws<EqualException>(() => AssertDriveStage(Loaded, Loaded with { Drive = 3408 }));
    }

    /// <summary>
    /// Use case: Native cpu state installs on the registered coordinated drive.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Bind the paused stock state to the hardware drive in a registered C64C restore transaction.
    /// </summary>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-install). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-16: TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order. Check the live drive CPU, clock and RAM at the DRIVE and FSDRIVE notifications before catch-up.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_cpu_state_installs_on_the_registered_coordinated_drive()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var hostClock = Assert.IsType<SystemClock>(rig.Clock);
        rig.Coordinator.Step(37);
        ram.Span.Fill(0xA5);

        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var starting = transaction.Begin(session);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "active-1541-via2-irq-c64c.vsf");
        var image = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal("4E93DAEAF7398D4BE7DF87B884F289041949C76F6978405B5F5E487D8C57B832",
            Convert.ToHexString(SHA256.HashData(image)));
        var stock = await reader.ReadReadyAsync(reader.Prepare(image, rules), ViceMachineModel.C64CPal, cancellation);
        var source = Assert.Single(stock.Continuation!.DriveCpus);

        bool missingRejected = RejectedWithoutMutation(rig.Host, source);
        bool wrongUnitRejected = RejectedWithoutMutation(rig, source with { Unit = 9 });
        bool clockRejected = RejectedWithoutMutation(rig, source with { LastHost = stock.Port.Clk + 2 });
        bool truncatedRejected = RejectedWithoutMutation(rig, source with { Ram = source.Ram[..^1] });
        long clocksBeforeInstall = -1;
        Boundary? driveStage = null;
        Boundary? fsDriveStage = null;
        transaction.Commit(starting, () => new C64NativeSnapshotRollback(rig).Restore, () =>
        {
            C64ViceSnapshotStateBridge.Apply(rig, stock, onModuleApplied: ObserveDriveStage);
            clocksBeforeInstall = cpu.ExecutedCycles;
        }, cancellation);
        AssertDriveStage(driveStage, fsDriveStage);
        BanachVerifyInstalledDriveCpu(starting, session, clocksBeforeInstall, cpu, hostClock, rig, missingRejected, wrongUnitRejected, clockRejected, truncatedRejected, Observe);

        bool RejectedWithoutMutation(IMachine target, C64Native1541CpuContinuation input) => BanachRejectDriveCpuMutation(target, input, rig, cpu, ram, bus, stock, starting, session);

        Boundary Observe() => BanachObserveDriveCpu(rig, drive, hostClock, cpu, bus, ram);

        void ObserveDriveStage(string stage)
        {
            if (string.Equals(stage, "DRIVE", StringComparison.Ordinal))
                driveStage = Observe();
            if (string.Equals(stage, "FSDRIVE", StringComparison.Ordinal))
                fsDriveStage = Observe();
        }
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="target">The existing target input.</param>
    /// <param name="input">The existing input input.</param>
    /// <param name="rig">The existing rig input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="ram">The existing ram input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="stock">The existing stock input.</param>
    /// <param name="starting">The existing starting input.</param>
    /// <param name="session">The existing session input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-install). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static bool BanachRejectDriveCpuMutation(IMachine target, C64Native1541CpuContinuation input, CoordinatorMachine rig, Mos6502 cpu, IMemory ram, BasicBus bus, C64ViceSnapshotStateBridge.State stock, NativeSnapshotRestoreTransaction.Context starting, EmulatorRuntimeSession session) {

            var clocks = rig.Coordinator.CaptureClockSnapshot();
            var execution = cpu.CaptureExecutionImage();
            var memory = ram.Span.ToArray();
            byte data = bus.LastBusValue;
            var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
                C1541NativeCpuRestore.Prepare(target, stock.Port.Clk, input));
            Assert.Equal(clocks, rig.Coordinator.CaptureClockSnapshot());
            Assert.Equal(execution, cpu.CaptureExecutionImage());
            Assert.Equal(memory, ram.Span.ToArray());
            Assert.Equal(data, bus.LastBusValue);
            Assert.Equal(starting.Generation, session.SnapshotMutationGeneration);
            return error.Code == ViceSnapshotErrorCode.ManagedValidationFailed;
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="rig">The existing rig input.</param>
    /// <param name="drive">The existing drive input.</param>
    /// <param name="hostClock">The existing hostClock input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="ram">The existing ram input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-install). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static Boundary BanachObserveDriveCpu(CoordinatorMachine rig, IMachine drive, SystemClock hostClock, Mos6502 cpu, BasicBus bus, IMemory ram) {

            var current = rig.Coordinator.ReadPeripheralClock(drive)!.Value;
            return new Boundary(hostClock.TotalCycles, drive.Clock.TotalCycles, current.LastHost, current.Stop,
                current.Fraction, current.Scale, cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P, bus.LastBusValue,
                Convert.ToHexString(SHA256.HashData(ram.Span)));
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="starting">The existing starting input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="clocksBeforeInstall">The existing clocksBeforeInstall input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="hostClock">The existing hostClock input.</param>
    /// <param name="rig">The existing rig input.</param>
    /// <param name="missingRejected">The existing missingRejected input.</param>
    /// <param name="wrongUnitRejected">The existing wrongUnitRejected input.</param>
    /// <param name="clockRejected">The existing clockRejected input.</param>
    /// <param name="truncatedRejected">The existing truncatedRejected input.</param>
    /// <param name="Observe">The existing Observe input.</param>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-install). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachVerifyInstalledDriveCpu(NativeSnapshotRestoreTransaction.Context starting, EmulatorRuntimeSession session, long clocksBeforeInstall, Mos6502 cpu, SystemClock hostClock, CoordinatorMachine rig, bool missingRejected, bool wrongUnitRejected, bool clockRejected, bool truncatedRejected, Func<Boundary> Observe) {

        Assert.Equal(starting.Generation + 1, session.SnapshotMutationGeneration);
        Assert.Equal(0, clocksBeforeInstall);
        Assert.Equal(0, cpu.ExecutedCycles);
        Assert.True(cpu.IsInstructionBoundary);
        var loaded = Observe();
        hostClock.AdoptElapsedCycles(3363);
        rig.Coordinator.SynchronizePeripheralSystemsToHost();
        Assert.Equal(3, cpu.ExecutedCycles);
        var first = Observe();
        hostClock.AdoptElapsedCycles(3367);
        rig.Coordinator.SynchronizePeripheralSystemsToHost();
        Assert.Equal(9, cpu.ExecutedCycles);
        AssertTrace(new Trace(loaded, first, Observe(), missingRejected, wrongUnitRejected, clockRejected, truncatedRejected));

    }
}
