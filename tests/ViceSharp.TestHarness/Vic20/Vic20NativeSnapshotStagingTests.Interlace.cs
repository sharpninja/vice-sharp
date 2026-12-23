using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-interlace-raster-resume.
    /// Prove that the observation check rejects individual raster, geometry and rollover errors.
    /// </summary>
    [Fact]
    public void Interlace_resume_observations_reject_wrong_raster_geometry_and_rollover()
    {
        var expected = new InterlaceResumeObservation(77, 32, 261, 33930, 262, 84, 12);
        var correctMock = new InterlaceResumeObservation(77, 32, 261, 33930, 262, 84, 12);

        AssertInterlaceResume(expected, correctMock);
        foreach (var wrong in new[]
        {
            correctMock with { RestoredLine = 76 },
            correctMock with { RestoredCycle = 31 },
            correctMock with { RestoredHeight = 263 },
            correctMock with { FirstRollover = 34060 },
            correctMock with { ContinuedHeight = 263 },
            correctMock with { ContinuedLine = 83 },
            correctMock with { ContinuedCycle = 11 }
        })
            Assert.Throws<EqualException>(() => AssertInterlaceResume(expected, wrong));
    }

    /// <summary>
    /// 2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-interlace-raster-resume.
    /// Observe native PAL control and both NTSC interlace fields through the public snapshot service.
    /// </summary>
    [Theory]
    [InlineData("vic20", 22000)]
    [InlineData("vic20", 39000)]
    [InlineData("vic20ntsc", 22000)]
    [InlineData("vic20ntsc", 39000)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Restored_interlace_fields_continue_at_the_pinned_xvic_raster(string model, int trigger)
    {
        var (savedClock, endClock, hash, expected) = (model, trigger) switch
        {
            ("vic20", 22000) => (22002, 39402, "D3294E67736EB4F904CA1840F660A70E43AB93D4621E4494243D420442EA9CD3",
                new InterlaceResumeObservation(309, 63, 312, 22152, 312, 242, 68)),
            ("vic20", 39000) => (39000, 56400, "C0767B49FDDA6EA4251E1CDC6225A38C62A2A580D5B1ADD92EB20EE52DCF5037",
                new InterlaceResumeObservation(237, 21, 312, 44304, 312, 170, 26)),
            ("vic20ntsc", 22000) => (22002, 39402, "E4984FF0FFB29361D82E34E43CDE489E907269C5B26B3F11D43483CC2481C6D5",
                new InterlaceResumeObservation(77, 32, 261, 33930, 262, 84, 12)),
            ("vic20ntsc", 39000) => (39000, 56400, "44E1AD171EA8FAB7A7CD31AC30D6A5A5947FC27B982D70D0FE9A3E374469DFAA",
                new InterlaceResumeObservation(76, 0, 261, 51025, 263, 82, 45)),
            _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "No pinned VIC-I checkpoint.")
        };

        var cancellation = TestContext.Current.CancellationToken;
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_INTERLACE_VSF_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root), "Set the directory containing the pinned VIC-I interlace fixtures.");
        var bytes = await File.ReadAllBytesAsync(Path.Combine(root, $"{model}-{trigger}.vsf"), cancellation);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(bytes)));
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var (registry, _, session, rig, _, _, service) = CreateReadyRestoreSessions(builder, model, bytes);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, (ulong)savedClock, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(savedClock, rig.Clock.TotalCycles);

        var video = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
        var before = video.CaptureVideoLockstepState();
        var height = video.TotalLines;
        long? firstRollover = null;
        video.FrameCompleted += (_, _) => firstRollover ??= rig.Clock.TotalCycles;
        while (rig.Clock.TotalCycles < endClock)
        {
            cancellation.ThrowIfCancellationRequested();
            rig.Coordinator.Step();
        }
        Assert.Equal(endClock, rig.Clock.TotalCycles);
        var after = video.CaptureVideoLockstepState();
        var observed = new InterlaceResumeObservation(before.RasterLine, before.RasterCycle, height,
            firstRollover, video.TotalLines, after.RasterLine, after.RasterCycle);
        AssertInterlaceResume(expected, observed);

        await AssertInterlaceRollback(registry, session, rig, video, bytes, endClock, after, observed.ContinuedHeight, cancellation);
    }

    /// <summary>2026-12-22, ac-vic20-native-interlace-raster-resume. Preserve the pre-apply raster after a transaction failure.</summary>
    private static async Task AssertInterlaceRollback(EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session,
        CoordinatorMachine rig, Mos6561 video, byte[] bytes, long endClock, Vic20VideoLockstepState after, int expectedHeight,
        CancellationToken cancellation)
    {
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes);
        var nativeModel = video.IsNtsc ? ViceMachineModel.Vic20Ntsc : ViceMachineModel.Vic20Pal;
        var staged = await reader.ReadAsync(input, nativeModel, cancellation).ConfigureAwait(false);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var priorRegisters = ObserveRasterRegisters(rig.Bus);
        var context = transaction.Begin(session);
        Vic20NativeBoardRestore.PreparedBoard transfer = default;
        bool applied = false;
        var failure = Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Commit(context, () =>
        {
            transfer = Vic20NativeBoardRestore.Prepare(rig, staged.Board, input.Memory, input.KeyboardRows, input.KeyboardColumns,
                input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort, input.StandardCartridge);
            return transfer.Rollback;
        }, () =>
        {
            transfer.Apply();
            applied = true;
            throw new InvalidOperationException("Simulated failure after applying the saved VIC-I state.");
        }, cancellation));
        Assert.True(applied);
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, failure.Code);
        var rollback = video.CaptureVideoLockstepState();
        Assert.Equal((endClock, after.RasterLine, after.RasterCycle, expectedHeight),
            (rig.Clock.TotalCycles, rollback.RasterLine, rollback.RasterCycle, video.TotalLines));
        AssertRasterRegisters(priorRegisters, ObserveRasterRegisters(rig.Bus));
    }

    /// <summary>2026-12-22, ac-vic20-native-interlace-raster-resume. Values compared from a single restored run.</summary>
    private sealed record InterlaceResumeObservation(int RestoredLine, int RestoredCycle, int RestoredHeight,
        long? FirstRollover, int ContinuedHeight, int ContinuedLine, int ContinuedCycle);

    /// <summary>2026-12-22, ac-vic20-native-interlace-raster-resume. Use the same assertions for mocks and the real public restore.</summary>
    private static void AssertInterlaceResume(InterlaceResumeObservation expected, InterlaceResumeObservation actual) =>
        Assert.Equal(expected, actual);
}