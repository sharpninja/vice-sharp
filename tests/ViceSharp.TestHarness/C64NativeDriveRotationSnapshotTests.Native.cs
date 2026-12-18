using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeDriveRotationSnapshotTests
{
    private const string PendingFixture = "active-1541-pending-irq-c64c.vsf";
    private const string PendingFixtureHash = "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375";

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
    /// Read both active native fixtures and check disabled-lease isolation.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-c1541-live-rotation-export). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static async Task<LoadSample[]> ReadNativeRotationAsync() =>
        [
            .. await ReadFixture("active-1541-via2-c64c.vsf",
                "B866AFD2679BD03404EA14BC2948BEC939CF7C556E406B0BB3075EA0FB0C20D5").ConfigureAwait(true),
            .. await ReadFixture("active-sid-c64c.vsf",
                "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B").ConfigureAwait(true),
            .. await ReadFixture(PendingFixture, PendingFixtureHash).ConfigureAwait(true)
        ];

    /// <summary>2026-11-27, ac-c64-native-c1541-live-rotation-export. Sample each paused lease twice.</summary>
    private static Task<LoadSample[]> ReadFixture(string fixture, string hash) =>
        C64NativeDriveMechanismSnapshotTests.InspectPausedFixtureAsync<LoadSample[]>(fixture, hash,
            (native, runtime) => [Read(native, runtime), Read(native, runtime)], TestContext.Current.CancellationToken);

    /// <summary>2026-11-27, ac-c64-native-c1541-live-rotation-export. Copy the tested drive and rotation fields.</summary>
    private static LoadSample Read(IViceNative native, IC64NativeSnapshotRuntime runtime)
    {
        var drives = runtime.ReadSnapshotDevices().DriveCpus;
        var hostClock = native.GetCpuPipelineState().Clk;
        if (drives.IsEmpty)
            return new LoadSample(hostClock, null);

        var drive = Assert.Single(drives);
        var mechanism = Assert.IsType<C64Native1541MechanismContinuation>(drive.Mechanism);
        var live = mechanism.Rotation;
        var sample = new RotationSample(live.Clock, live.Accumulator, live.Frequency, live.SpeedZone,
            live.BitCount, live.ReadShift, live.WriteShift, live.ComplexMode,
            live.AttachClock, live.DetachClock, live.AttachDetachClock);
        return new LoadSample(hostClock, new DriveSample(drive.Unit, drive.Clock, mechanism.SavedRotationClock,
            mechanism.SavedRotationAccumulator, sample));
    }
}
