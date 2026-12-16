using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MountedPortBTests
{
    /// <summary>
    /// Use case: Native install reads the active gcr through via2 port b.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-b, TEST-SNP-002.
    /// Transfer the exact stock raw tracks under the same controlled state that pinned VICE used.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_install_reads_the_active_gcr_through_via2_port_b()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var stock = await CaptureMountedStateAsync(cancellation);

        var rawDrive = Assert.Single(stock.Continuation!.DriveCpus);
        var raw = Assert.IsType<C64Native1541MechanismContinuation>(rawDrive.Mechanism);
        Assert.True(raw.ReadOnly);
        Assert.Equal(7142, raw.GcrTracks[36 - 2].Length);

        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession();
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var hostRam = Assert.IsAssignableFrom<IMemory>(rig.Devices.GetByRole(DeviceRole.SystemRam));
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);

        foreach (var read in Cases)
        {
            var saved = SeedMappedRead(raw, rawDrive.Clock, read);
            var via = rawDrive.Vias[1] with { Ddrb = read.Ddrb, PortB = 0 };
            var input = WithDrive(rawDrive with { Mechanism = saved, Vias = rawDrive.Vias.SetItem(1, via) });
            transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(rig).Restore,
                () => C64ViceSnapshotStateBridge.Apply(rig, input), cancellation);
            AssertMountedPortRead(mechanism, rawDrive, raw, stock, rig, drive, bus, read);
        }

        var baseline = SeedMappedRead(raw, rawDrive.Clock, Cases[0]);
        // Direct bridge invocation leaves any premature reset visible. The
        // normal transaction would otherwise roll it back and mask it.
        hostRam.Span[0x0200] = 0x9a;
        bus.Write(0x0010, 0x35);
        foreach (var wrong in new[]
        {
            baseline with { Side = 1 },
            baseline with { HalfTrack = 85 },
            baseline with { TrackLength = 7141 },
            baseline with { HeadOffset = 57136 },
            baseline with { ReadOnly = null },
            baseline with { GcrTracks = baseline.GcrTracks.RemoveAt(167) },
            baseline with { GcrTracks = baseline.GcrTracks.SetItem(167, default) },
            baseline with { HasImage = true },
            baseline with { Rotation = baseline.Rotation with { ComplexMode = false } }
        })
        {
            long hostClock = rig.Clock.TotalCycles;
            long driveClock = drive.Clock.TotalCycles;
            var before = mechanism.CaptureCheckpoint().NativeRotation;
            var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
                C64ViceSnapshotStateBridge.Apply(rig, WithDrive(rawDrive with { Mechanism = wrong })));
            AssertRejected(new Rejected(error.Code, rig.Clock.TotalCycles == hostClock && hostRam.Span[0x0200] == 0x9a,
                drive.Clock.TotalCycles == driveClock && bus.LastBusValue == 0x35
                && mechanism.CaptureCheckpoint().NativeRotation == before));
        }

        C64ViceSnapshotStateBridge.State WithDrive(C64Native1541CpuContinuation source) =>
            stock with { Continuation = stock.Continuation! with { DriveCpus = [source] } };
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-a and ac-c64-native-c1541-gcr-port-b.
    /// Copy the same verified paused GCR state for both mapped port bindings.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-c1541-gcr-port-b, ac-c64-native-c1541-gcr-port-a). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    internal static async Task<C64ViceSnapshotStateBridge.State> CaptureMountedStateAsync(CancellationToken cancellation)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("The scoped pinned VICE GCR binding runs on Linux.");

        var scratch = Directory.CreateTempSubdirectory("vice-sharp-mounted-gcr-");
        C64ViceSnapshotStateBridge.State stock;
        try
        {
            const string diskHash = "33D8CD0D3E1C7D7D75F73B1265D2A7FC12EEC50F85E63983EC0BE9BEA4ADCECD";
            string source = Path.Combine(AppContext.BaseDirectory, "Fixtures", "D64", "frostpoint.d64");
            Assert.Equal(diskHash, HashFile(source));
            string disk = Path.Combine(scratch.FullName, "frostpoint.d64");
            File.Copy(source, disk);
            File.SetUnixFileMode(disk, UnixFileMode.UserRead);
            stock = await C64NativeDriveMechanismSnapshotTests.InspectPausedFixtureAsync(
                "active-1541-pending-irq-c64c.vsf",
                "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375",
                (native, _) =>
                {
                    native.AttachDisk(8, 0, disk);
                    return C64ViceSnapshotStateBridge.CaptureReadyContinuation(native);
                }, cancellation).ConfigureAwait(true);
            Assert.Equal(diskHash, HashFile(disk));
            Assert.Equal(diskHash, HashFile(source));
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
        return stock;

        static string HashFile(string path)
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Apply the pinned GDB inputs to the raw attachment that the stock runtime exported.
    /// </summary>
    private static C64Native1541MechanismContinuation SeedMappedRead(
        C64Native1541MechanismContinuation raw, ulong clock, Case read)
    {
        // The GCRIMAGE reader clears the file reference and activates complex GCR.
        var circuit = new C64Native1541ReferenceCircuit(13, 0, 200, 0x1234abcd, 0, 0, 0, 0, 60, 0, 0, 0);
        return raw with
        {
            HalfTrack = 36, HasImage = false, Side = 0, HeadOffset = read.HeadBit, TrackLength = 7142,
            ReadMode = true, ReadOnly = read.ReadOnly, ByteReadyMask = 6, ByteReadyLevel = true, ByteReadyEdge = true,
            Rotation = new C64Native1541RotationContinuation(clock, 3142864, 0, 0, 0, read.ReadShift, 0,
                true, 0, 0, 0, 30000, 0, 0, circuit)
        };
    }

    /// <summary>Reads the same mounted VIA port and checks the original installed and rotated state.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-port-b. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="mechanism">Original mechanism value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="rawDrive">Original rawDrive value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="raw">Original raw value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="stock">Original stock value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="rig">Original rig value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="drive">Original drive value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="read">Original read value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertMountedPortRead(C1541DriveMechanismDevice mechanism, C64Native1541CpuContinuation rawDrive, C64Native1541MechanismContinuation raw, C64ViceSnapshotStateBridge.State stock, CoordinatorMachine rig, IMachine drive, BasicBus bus, Case read)
{

        var checkpoint = mechanism.CaptureCheckpoint();
        var before = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(checkpoint.NativeRotation);
        var installed = new Installed((ulong)rig.Clock.TotalCycles == stock.Port.Clk &&
            (ulong)drive.Clock.TotalCycles == rawDrive.Clock && before.Phase.Clock == rawDrive.Clock,
            checkpoint.Head.HalfTrack, before.HeadOffset, before.ReadOnly,
            before.GcrTracks.SequenceEqual(raw.GcrTracks));
        var port = bus.Read(0x1c00);
        var after = mechanism.CaptureCheckpoint();
        var rotated = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(after.NativeRotation);
        var phase = rotated.Phase;
        AssertMountedRead(read, installed, new Read(port, bus.LastBusValue, rotated.HeadOffset, phase.Accumulator,
            phase.Circuit.FilterCounter, phase.Circuit.FilterState, phase.Circuit.PreviousFilterState,
            after.ByteReadyLevel, after.ByteReadyEdge, phase.Circuit.Lead));
        Assert.Equal(rawDrive.Clock, (ulong)drive.Clock.TotalCycles);
        Assert.Equal(stock.Port.Clk, (ulong)rig.Clock.TotalCycles);
}
}
