using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export, TEST-SNP-002.
/// Compare the paused drive CPU independently of its VIA pins and media state.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeDriveCpuSnapshotTests
{
    private sealed record CpuState(int Unit, ulong Clock, ushort Pc, byte A, byte X, byte Y, byte S, byte P,
        byte LastData, ulong LastHost, ulong StopClock, ushort Fraction, ulong Excess, uint LastOpcodeInfo,
        uint SyncFactor, ulong IrqClock, ulong NmiClock, uint PendingInterrupts, string RamHash);

    private sealed record Boundary(long HostClock, CpuState[] Drives);

    private static readonly CpuState Drive8 = new(8, 3212, 0xEABA, 0, 0, 0x20, 0, 0x65,
        0x20, 3170, 3212, 23692, 0, 200, 66517, 0, 0, 0,
        "4EC73464471E4AB906D30AAC538C8F06CDABDEF0BF536374BB7F3C99CAE04472");

    /// <summary>Use one comparison for scripted drive readouts and live paused leases.</summary>
    private static void AssertBoundary(Boundary actual, bool enabled)
    {
        Assert.Equal(enabled ? 3170 : 1003, actual.HostClock);
        if (enabled)
            Assert.Equal(new[] { Drive8 }, actual.Drives);
        else
            Assert.Empty(actual.Drives);
    }

    /// <summary>
    /// Use case: Drive cpu export mock gate rejects reset and projected values.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export.
    /// Reject host-clock projection, missing or stray units, bad latches and changes to the physical RAM.
    /// </summary>
    [Fact]
    public void Drive_cpu_export_mock_gate_rejects_reset_and_projected_values()
    {
        var active = new Boundary(3170, [Drive8 with { }]);
        var none = new Boundary(1003, []);
        AssertBoundary(active, enabled: true);
        AssertBoundary(new Boundary(3170, [Drive8 with { }]), enabled: true);
        AssertBoundary(none, enabled: false);

        foreach (var incorrect in new[]
        {
            Drive8 with { Unit = 9 },
            Drive8 with { Clock = 3211 },
            Drive8 with { Pc = 0xEAA0 },
            Drive8 with { Y = 0 },
            Drive8 with { P = 0x24 },
            Drive8 with { LastData = 0xFF },
            Drive8 with { LastHost = 3169 },
            Drive8 with { StopClock = 3211 },
            Drive8 with { Fraction = 0 },
            Drive8 with { Excess = 1 },
            Drive8 with { LastOpcodeInfo = 0 },
            Drive8 with { SyncFactor = 66518 },
            Drive8 with { IrqClock = 3212 },
            Drive8 with { PendingInterrupts = 1 },
            Drive8 with { RamHash = "00" }
        })
            Assert.Throws<EqualException>(() => AssertBoundary(active with { Drives = [incorrect] }, enabled: true));
        Assert.Throws<EqualException>(() => AssertBoundary(active with { HostClock = 3171 }, enabled: true));
        Assert.Throws<EqualException>(() => AssertBoundary(active with { Drives = [] }, enabled: true));
        Assert.Throws<EmptyException>(() => AssertBoundary(none with { Drives = [Drive8] }, enabled: false));
    }

    /// <summary>
    /// Use case: Native lease exports paused 1541 cpu.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export, TEST-SNP-002.
    /// Bind the same assertions to a stock active 1541, an absent drive, and a subsequent active lease.
    /// </summary>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-cpu-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_lease_exports_paused_1541_cpu()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var factory = new ViceNativeFactory();
        var reader = new C64ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

        const string hardwareHash = "E8FA3B90DBAA283D8B958BE7B73C3C283820982D30E6A0306F8D87CEB98D08FA";
        await Verify("active-1541-c64c.vsf", hardwareHash, enabled: true);
        await Verify("active-sid-c64c.vsf", "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B",
            enabled: false);
        await Verify("active-1541-c64c.vsf", hardwareHash, enabled: true);

        async Task Verify(string fixture, string hash, bool enabled)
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
            AssertBoundary(Read(), enabled);
            AssertBoundary(Read(), enabled);

            Boundary Read()
            {
                var drives = runtime.ReadSnapshotDevices().DriveCpus;
                var states = drives.Select(drive => new CpuState(drive.Unit, drive.Clock, drive.Pc, drive.A, drive.X,
                    drive.Y, drive.S, drive.P, drive.LastData, drive.LastHost, drive.StopClock, drive.Fraction,
                    drive.Excess, drive.LastOpcodeInfo, drive.SyncFactor, drive.IrqClock, drive.NmiClock,
                    drive.PendingInterrupts, Convert.ToHexString(SHA256.HashData(drive.Ram.AsSpan()))));
                return new Boundary((long)lease.Native.GetCpuPipelineState().Clk, [.. states]);
            }
        }
    }
}
