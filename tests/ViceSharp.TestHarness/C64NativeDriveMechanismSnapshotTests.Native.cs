using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

    /// <summary>Retains the original C64NativeDriveMechanismSnapshotTests evidence contract.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-live-rotation-export, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-export. This source maintenance does not authorize acceptance.</para></remarks>
public sealed partial class C64NativeDriveMechanismSnapshotTests
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export and TEST-SNP-002.
    /// Copy the paired observations from the actual runtime leases for the shared assertions.
    /// </summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-live-rotation-export, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-export. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task<PausedLoad[]> ReadStockNativeLoadsAsync()
    {
        const string active = "active-1541-pending-irq-c64c.vsf";
        const string activeHash = "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375";
        const string disabled = "active-sid-c64c.vsf";
        const string disabledHash = "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B";
        var cancellation = TestContext.Current.CancellationToken;

        return
        [
            .. await (ReadLease(active, activeHash)).ConfigureAwait(true),
            .. await (ReadLease(disabled, disabledHash)).ConfigureAwait(true),
            .. await (ReadLease(active, activeHash)).ConfigureAwait(true)
        ];

        Task<PausedLoad[]> ReadLease(string fixture, string hash) =>
            InspectPausedFixtureAsync<PausedLoad[]>(fixture, hash,
                (native, runtime) => [ReadMechanism(native, runtime), ReadMechanism(native, runtime)], cancellation);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export. Project one paused observation.</summary>
    private static PausedLoad ReadMechanism(IViceNative native, IC64NativeSnapshotRuntime runtime)
    {
        var drives = runtime.ReadSnapshotDevices().DriveCpus;
        MechanismSample? sample = null;
        if (!drives.IsEmpty)
        {
            var drive = Assert.Single(drives);
            var state = Assert.IsType<C64Native1541MechanismContinuation>(drive.Mechanism);
            sample = new MechanismSample(drive.Unit, drive.Clock, state.HalfTrack, state.Side, state.LedOn,
                state.ByteReadyMask, state.ByteReadyLevel, state.ByteReadyEdge, state.HeadOffset,
                state.HasGcrImage, state.HasP64Image, state.ReadMode, state.GcrRead,
                state.SavedRotationClock, state.SavedRotationAccumulator, state.HasImage, state.TrackLength);
        }
        return new PausedLoad(native.GetCpuPipelineState().Clk, sample);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
    /// Verify and load the stock C64C fixture, then inspect its real paused lease.
    /// </summary>
    /// <param name="fixture">The original fixture test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="hash">The original hash test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="inspect">The original inspect test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="cancellation">The original cancellation test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-live-rotation-export, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-export. This source maintenance does not authorize acceptance.</para></remarks>
    internal static async Task<T> InspectPausedFixtureAsync<T>(string fixture, string hash,
        Func<IViceNative, IC64NativeSnapshotRuntime, T> inspect, CancellationToken cancellation)
    {
        var factory = new ViceNativeFactory();
        var reader = new C64ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", fixture);
        var image = await (File.ReadAllBytesAsync(path, cancellation)).ConfigureAwait(true);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        var prepared = reader.Prepare(image, rules);

        var lease = await (factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64CPal,
            TimeSpan.FromSeconds(10), cancellation)).ConfigureAwait(true);
        await using var leaseDisposal = global::System.Threading.Tasks.TaskAsyncEnumerableExtensions.ConfigureAwait(lease, true);
        var runtime = Assert.IsAssignableFrom<IC64NativeSnapshotRuntime>(lease.Native);
        runtime.PrepareSnapshot(prepared.ViciiModel, prepared.DriveNoneMask);
        Assert.Equal(0, lease.Native.ReadSnapshot(path));
        return inspect(lease.Native, runtime);
    }
}
