using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export and TEST-SNP-002.
/// Verify the independence of both 1541 VIA contexts at the paused native load boundary.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-via-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeDriveViaSnapshotTests
{
    private sealed record ViaSample(ulong Clock, ushort Timer1Latch, ulong? Timer1Alarm, ulong Timer1Reload,
        ulong Timer2Zero, ulong? Timer2LowAlarm, ulong? Timer2UnderflowAlarm, ulong? Timer2ShiftAlarm,
        ulong? Phi2ShiftAlarm, string Signals);

    private static readonly ViaSample Via1 = new(3407, 65535, null, 65543, 65542, null, null, null, null,
        "0002FF1A0000000000FFFFFFFF000000E70000108011");
    private static readonly ViaSample Via2 = new(3407, 576, 3806, 3808, 65542, null, null, null, null,
        "000000000000000040FFFFFFFF0000FFFF0000100011");

    /// <summary>Match stock post-load GDB observations and the saved VIA2 Timer 2 latch bytes.</summary>
    private static void AssertVias(ViaSample[] actual, bool active)
    {
        if (active)
            Assert.Equal(new[] { Via1, Via2 }, actual);
        else
            Assert.Empty(actual);
    }

    /// <summary>
    /// Use case: Via pair mock rejects wrong chip clock alarm and latch.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
    /// Detect swapped VIAs, a shifted reload, a missing alarm, and altered register or pin state.
    /// </summary>
    [Fact]
    public void Via_pair_mock_rejects_wrong_chip_clock_alarm_and_latch()
    {
        var native = new[] { Via1 with { }, Via2 with { } };
        AssertVias(native, active: true);
        AssertVias([], active: false);
        Assert.Throws<EqualException>(() => AssertVias([native[1], native[0]], active: true));
        Assert.Throws<EqualException>(() => AssertVias([native[0]], active: true));
        Assert.Throws<EmptyException>(() => AssertVias(native, active: false));

        foreach (var wrong in new[]
        {
            Via2 with { Clock = 3360 },
            Via2 with { Timer1Latch = 0 },
            Via2 with { Timer1Alarm = null },
            Via2 with { Timer1Alarm = 3807 },
            Via2 with { Timer1Reload = 3807 },
            Via2 with { Timer2Zero = 0 },
            Via2 with { Timer2LowAlarm = 3806 },
            Via2 with { Timer2UnderflowAlarm = 3806 },
            Via2 with { Timer2ShiftAlarm = 3806 },
            Via2 with { Phi2ShiftAlarm = 3806 },
            Via2 with { Signals = Via2.Signals[..^2] + "10" }
        })
            Assert.Throws<EqualException>(() => AssertVias([native[0], wrong], active: true));
    }

    /// <summary>
    /// Use case: Native lease keeps both drive vias paused.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
    /// Check both actual VIA contexts repeatedly, including an absent-drive load between active leases.
    /// </summary>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-via-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_lease_keeps_both_drive_vias_paused()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var factory = new ViceNativeFactory();
        var reader = new C64ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

        const string activeHash = "B866AFD2679BD03404EA14BC2948BEC939CF7C556E406B0BB3075EA0FB0C20D5";
        await Verify("active-1541-via2-c64c.vsf", activeHash, 3360, active: true);
        await Verify("active-sid-c64c.vsf", "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B",
            1003, active: false);
        await Verify("active-1541-via2-c64c.vsf", activeHash, 3360, active: true);

        async Task Verify(string fixture, string hash, ulong hostClock, bool active)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", fixture);
            var image = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
            var prepared = reader.Prepare(image, rules);

            var lease = await factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64CPal,
                TimeSpan.FromSeconds(10), cancellation).ConfigureAwait(true);
            await using var leaseDisposal = lease.ConfigureAwait(true);
            var runtime = Assert.IsAssignableFrom<IC64NativeSnapshotRuntime>(lease.Native);
            runtime.PrepareSnapshot(prepared.ViciiModel, prepared.DriveNoneMask);
            Assert.Equal(0, lease.Native.ReadSnapshot(path));

            for (int repeat = 0; repeat < 2; repeat++)
            {
                var drives = runtime.ReadSnapshotDevices().DriveCpus;
                if (active)
                    Assert.Equal(8, Assert.Single(drives).Unit);
                else
                    Assert.Empty(drives);
                AssertVias([.. drives.SelectMany(drive => drive.Vias).Select(Sample)], active);
                Assert.Equal(hostClock, lease.Native.GetCpuPipelineState().Clk);
            }
        }
    }

    /// <summary>Serialize latch and pin values in stock observation order for diagnostics.</summary>
    private static ViaSample Sample(NativeViaContinuation via)
    {
        string signals = Convert.ToHexString(
        [
            via.PortA, via.PortB, via.Ddra, via.Ddrb, via.ShiftRegister, via.Acr, via.Pcr, via.Ifr, via.Ier,
            via.Timer2LatchLow, via.Timer2LatchHigh, via.Timer2Low, via.Timer2High,
            (byte)(via.Timer2LowActive ? 1 : 0), (byte)(via.Timer2IrqAllowed ? 1 : 0), via.OldPa, via.OldPb,
            via.InputLatchA, via.InputLatchB, via.ShiftState, via.Timer1Pb7, via.Pins
        ]);
        return new ViaSample(via.Clock, via.Timer1Latch, via.Timer1Alarm, via.Timer1Reload, via.Timer2Zero,
            via.Timer2LowAlarm, via.Timer2UnderflowAlarm, via.Timer2ShiftAlarm, via.Phi2ShiftAlarm, signals);
    }
}
