using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, TEST-SNP-002/ac-native-c64-managed-restore-order.
/// Verify the actual C64 state application against the stock x64sc reader's module order.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-native-c64-managed-restore-order. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeSnapshotApplicationOrderTests
{
    private static readonly ViceSnapshotManifest Manifest = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 0, 3)])]);

    /// <summary>2026-11-28, TEST-SNP-002/ac-native-c64-managed-restore-order. Selected state at the end of a module's apply.</summary>
    private readonly record struct StageReadout(string Stage, long First, long Second);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-native-c64-managed-restore-order.
    /// Use case: Compare a scripted C64 module application sequence with pinned reader order.
    /// Acceptance: Reject omissions, duplicate applications and every adjacent inversion.
    /// </summary>
    [Fact]
    public void Scripted_apply_order_rejects_omissions_duplicates_and_swaps()
    {
        string[] observed = """
            MAINCPU,C64,CIA1,CIA2,SID,DRIVE,FSDRIVE,VIC-II,GLUE,MEMHACKS,TAPEPORT,KEYBOARD,JOYPORT1,JOYPORT2,USERPORT
            """.Split(',');
        AssertNativeModuleOrder(observed);
        for (int i = 0; i < observed.Length; ++i)
        {
            Reject([.. observed[..i], .. observed[(i + 1)..]]);
            Reject([.. observed[..i], observed[i], .. observed[i..]]);
        }
        for (int i = 1; i < observed.Length; ++i)
        {
            var wrong = observed.ToArray();
            (wrong[i - 1], wrong[i]) = (wrong[i], wrong[i - 1]);
            Reject(wrong);
        }

        static void Reject(string[] wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertNativeModuleOrder(wrong));
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-native-c64-managed-restore-order.
    /// Use case: Compare device readouts at scripted C64 module boundaries.
    /// Acceptance: Reject a completed stage notification when its device state is still uninstalled.
    /// </summary>
    [Fact]
    public void Scripted_stage_readouts_reject_uninstalled_state()
    {
        StageReadout[] expected = [new("MAINCPU", 2_142_506, 0xe5cf), new("CIA1", 0x1234, 0x66),
            new("CIA2", 0x8765, 0x55), new("SID", 0x99, 0xa2000), new("FSDRIVE", 5, 0x41),
            new("VIC-II", 225, 3)];
        StageReadout[] scripted = [new("MAINCPU", 2142506, 58831), new("CIA1", 4660, 102),
            new("CIA2", 34661, 85), new("SID", 153, 663552), new("FSDRIVE", 5, 65),
            new("VIC-II", 225, 3)];
        AssertStageReadouts(expected, scripted);
        for (int i = 0; i < scripted.Length; ++i)
        {
            var row = scripted[i];
            Reject(row with { First = row.First ^ 1 });
            Reject(row with { Second = row.Second ^ 1 });
            void Reject(StageReadout wrong)
            {
                var changed = scripted.ToArray();
                changed[i] = wrong;
                Assert.ThrowsAny<XunitException>(() => AssertStageReadouts(expected, changed));
            }
        }
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-native-c64-managed-restore-order. Compare every selected stage observation.</summary>
    private static void AssertStageReadouts(StageReadout[] expected, StageReadout[] observed) =>
        Assert.Equal(expected, observed);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-native-c64-managed-restore-order.
    /// Use case: Apply native non-default FSDRIVE snapshots through the bridge used by public C64 restore.
    /// Acceptance: The module sequence and the installed state at six boundaries match the pinned VICE fixtures.
    /// </summary>
    [Theory]
    [InlineData("c64", "754840E28526B87412B63126F4065710D6351849792B44F8624B6B7F75C92A49")]
    [InlineData("c64c", "F16943F145C59CC6709984916EE04333B6CBF4F29D56AB4E0CE8C04AE85E3016")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Apply_follows_the_pinned_module_order(string model, string fixtureHash)
    {
        var root = Environment.GetEnvironmentVariable("VICESHARP_C64_ORDER_FIXTURES") ??
            throw new InvalidOperationException("Supply the pinned C64 FSDRIVE fixtures.");
        var cancellation = TestContext.Current.CancellationToken;
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(root, $"{model}-short", "original.vsf"), cancellation);
        Assert.Equal(fixtureHash, Convert.ToHexString(SHA256.HashData(bytes)));
        ViceMachineModel nativeModel = global::System.String.Equals(model, "c64", global::System.StringComparison.Ordinal) ? ViceMachineModel.C64Pal : ViceMachineModel.C64CPal;
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var source = await reader.ReadReadyAsync(reader.Prepare(bytes, Manifest), nativeModel, cancellation);
        var devices = Assert.IsType<C64NativeSnapshotDevices>(source.Continuation);
        var sourceFileDrive = Assert.IsType<VirtualDriveServer.FilenameState>(source.FsDrive);
        Assert.InRange(sourceFileDrive.Cursor, 1, 255);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model, trapDriveMask: 1 << 8);
        VerifyManagedApply(board, source, devices, sourceFileDrive);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-native-c64-managed-restore-order. Observe the applied module and its actual device.</summary>
    private static void VerifyManagedApply(IMachine board, C64ViceSnapshotStateBridge.State source,
        C64NativeSnapshotDevices devices, VirtualDriveServer.FilenameState sourceFileDrive)
    {
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var sid = Assert.IsAssignableFrom<Sid6581>(board.Devices.GetByRole(DeviceRole.AudioChip));
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var serial = Assert.IsType<VirtualDriveServer>(memory.SerialDrive);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        StageReadout[] expected =
        [
            new("MAINCPU", (long)source.Port.Clk, source.Cpu.PC),
            new("CIA1", source.Cia1.TimerA, source.Cia1.PortB),
            new("CIA2", source.Cia2.TimerA, source.Cia2.PortB),
            new("SID", devices.SidBusValue, devices.SidBusLifetime),
            new("FSDRIVE", sourceFileDrive.Cursor, sourceFileDrive.Buffer[0]),
            new("VIC-II", devices.Video.RasterLine, devices.Video.RasterCycle)
        ];
        List<string> stages = [];
        List<StageReadout> observed = [];
        C64ViceSnapshotStateBridge.Apply(board, source, preserveDestinationPowerContext: true, onModuleApplied: Observe);
        AssertNativeModuleOrder([..stages]);
        AssertStageReadouts(expected, [..observed]);
        Assert.Equal(((long)source.Port.Clk, source.Cpu.PC), (board.Clock.TotalCycles, cpu.PC));
        Assert.Equal(sourceFileDrive.Buffer.ToArray(), serial.CaptureFilename().Buffer.ToArray());

        void Observe(string stage)
        {
            stages.Add(stage);
            switch (stage)
            {
                case "MAINCPU": observed.Add(new(stage, board.Clock.TotalCycles, cpu.PC)); break;
                case "CIA1": observed.Add(ObserveCia(stage, cia1)); break;
                case "CIA2": observed.Add(ObserveCia(stage, cia2)); break;
                case "SID": observed.Add(new(stage, sid.DataBusValue, sid.DataBusValueTtl)); break;
                case "FSDRIVE":
                    var fileDrive = serial.CaptureFilename();
                    observed.Add(new(stage, fileDrive.Cursor, fileDrive.Buffer[0]));
                    break;
                case "VIC-II":
                    var video = vic.CaptureSnapshotState();
                    observed.Add(new(stage, video.RasterLine, video.InLineCycle));
                    break;
            }
        }

        static StageReadout ObserveCia(string stage, Mos6526 cia)
        {
            var registers = cia.CaptureSnapshotState();
            return new(stage, registers.TimerACounter, registers.PortB);
        }
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002/ac-native-c64-managed-restore-order.
    /// Enumerate c64/c64-snapshot.c:121-136 at cc67418cba58e71d8e70fd353e9de47199ad2075.
    /// DRIVE groups the native reader's per-unit loop and EVENT mode zero performs no state apply.
    /// </summary>
    private static void AssertNativeModuleOrder(string[] observed) =>
        Assert.Equal(
            ["MAINCPU", "C64", "CIA1", "CIA2", "SID", "DRIVE", "FSDRIVE", "VIC-II", "GLUE",
                "MEMHACKS", "TAPEPORT", "KEYBOARD", "JOYPORT1", "JOYPORT2", "USERPORT"],
            observed);
}
