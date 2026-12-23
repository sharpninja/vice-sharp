using System.Collections.Immutable;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Vic20;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-gcr-media-restore. Restore an actual expanded
    /// VIC-20 snapshot containing ROM and both embedded media streams through the public API.
    /// </summary>
    [Theory]
    [InlineData("vic20", ViceMachineModel.Vic20Pal, "786716A0F5ADF6C1724462678FF27D2EF7FC978FBB3479ECA61E089778958542")]
    [InlineData("vic20ntsc", ViceMachineModel.Vic20Ntsc, "EF602A38BEC3C4B0ACBC7658C9AB2EE0143D0F702DFAB4D090ABD86F6E1CC090")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_restore_installs_expansion_cartridge_and_embedded_media(
        string model, ViceMachineModel nativeModel, string sha256)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_COMBINED_MEDIA_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root), "Set the directory containing the pinned combined VIC-20 media fixtures.");
        var bytes = await File.ReadAllBytesAsync(Path.Combine(root, $"{model}-media.vsf"), cancellation);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(bytes)));
        var tapeImage = await File.ReadAllBytesAsync(Path.Combine(root, $"{model}.tap"), cancellation);
        var transfers = new List<CheckpointTransfer>();
        var builder = new CheckpointBusBuilder(new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider()), transfers.Add);
        var (registry, _, session, rig, drive, _, _) = CreateReadyRestoreSessions(builder, model, bytes);
        var probe = new CombinedMediaNativeProbe();
        var service = new SnapshotServiceHost(registry, probe);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 16001, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(nativeModel, probe.Model);
        AssertRestoredCombinedMedia(rig, drive, Assert.IsType<Vic20NativeSnapshotState>(probe.Board), tapeImage);
        CompareResumedCombinedMediaBus(model, rig, transfers, cancellation);
    }

    /// <summary>2026-12-22, ac-vic20-native-gcr-paused-rotation. Compare the public transfer to its own paused native load.</summary>
    private static void AssertRestoredCombinedMedia(CoordinatorMachine rig, IMachine drive, Vic20NativeSnapshotState expected, byte[] tapeImage)
    {
        Assert.Equal(16001UL, expected.Pipeline.Clk);
        Assert.Equal(0x4B, (int)expected.PhysicalRam[0x6000]);
        Assert.Equal(16001L, rig.Clock.TotalCycles);
        Assert.Equal(expected.Cpu.PC, rig.GetState().PC);
        var port = Assert.Single(rig.Devices.GetAll<Vic20ExpansionCartPort>());
        Assert.Equal(Vic20ExpansionCartKind.StandardBlock, port.AttachedKind);
        var tape = Assert.Single(rig.Devices.GetAll<Datasette>());
        Assert.True(tape.HasTape);
        var expectedDrive = Assert.Single(expected.DriveCpus);
        Assert.Equal(expectedDrive.Pc, drive.GetState().PC);
        Assert.Equal(expectedDrive.Clock, (ulong)drive.Clock.TotalCycles);
        var nativeMechanism = Assert.IsType<C64Native1541MechanismContinuation>(expectedDrive.Mechanism);
        Assert.True(nativeMechanism.HasGcrImage);
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var managed = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(mechanism.CaptureCheckpoint().NativeRotation);
        Assert.Equal((nativeMechanism.HalfTrack, nativeMechanism.HeadOffset, nativeMechanism.ReadOnly),
            (managed.HalfTrack, managed.HeadOffset, managed.ReadOnly));
        AssertCombinedMedia(new(0x4B, 0x22, tapeImage, nativeMechanism.GcrTracks, nativeMechanism.Rotation),
            new(rig.Bus.Peek(0x6000), rig.Bus.Peek(0xA000), tape.CopyImage(), managed.GcrTracks, managed.Phase));
    }

    /// <summary>2026-12-22, ac-vic20-native-gcr-media-restore. Compare 100000 ordered mapped transfer gates after the public media restore.</summary>
    private static void CompareResumedCombinedMediaBus(string model, CoordinatorMachine rig, List<CheckpointTransfer> transfers,
        CancellationToken cancellation)
    {
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_COMBINED_MEDIA_TRACE_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root), "Set the directory containing the pinned combined-media resume traces.");
        using var native = OpenHashedTrace(Path.Combine(root, $"{model}.stderr"),
            "EF05FE894F883A655726135A3C3B29BF8D31E4E0749027CC6FA2FDE313D221A2");
        Assert.Equal("VICE_SNAP,resume,16001,75,255,0,0,517,36", native.ReadLine());
        var index = new ReadyHalfCycleIndex();
        var expected = new List<CheckpointTransfer>();
        for (var clock = 16002; clock <= 116001; clock++)
        {
            cancellation.ThrowIfCancellationRequested();
            ReadCheckpointGate(native, clock, expected, index.Observe);
            transfers.Clear();
            rig.Coordinator.Step();
            Assert.Equal(clock, rig.Clock.TotalCycles);
            var half = index.Close(clock, clock - 16001);
            if (!expected.SequenceEqual(transfers))
                Assert.Fail($"{model} restored half-cycle {half} at clock {clock}: VICE [{string.Join(", ", expected)}], managed [{string.Join(", ", transfers)}].");
            expected.Clear();
        }
    }

    /// <summary>2026-12-22, ac-vic20-native-gcr-media-restore. Reject missing or changed components of a scripted combined-media restore.</summary>
    [Fact]
    public void Combined_media_assertions_reject_dropped_ram_rom_tape_and_drive_tracks()
    {
        var phase = new C64Native1541RotationContinuation(8, 615384, 0, 3, 0, 0, 0, true,
            0, 0, 0, 30000, 2029, 0x55, new(0, 0, 0, 305441741, 3, 0, 0, 0, 0, 0, 0, 0));
        var expected = new CombinedMedia(0x4B, 0x22, [0x28, 0x29], [[0xA5, 0x5A], [0x33]], phase);
        var good = new CombinedMedia(0x4B, 0x22, [0x28, 0x29], [[0xA5, 0x5A], [0x33]], phase with { });
        AssertCombinedMedia(expected, good);
        foreach (var wrong in new[]
        {
            good with { Ram = 0 },
            good with { Rom = 0 },
            good with { Tape = null },
            good with { Tape = [0x28, 0x2A] },
            good with { Tracks = [] },
            good with { Tracks = [[0xA5, 0x5A], [0x34]] },
            good with { Phase = phase with { Accumulator = 1828352 } },
            good with { Phase = phase with { BitCount = 1 } },
            good with { Phase = phase with { Circuit = phase.Circuit with { Index = 32 } } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertCombinedMedia(expected, wrong));
    }

    /// <summary>2026-12-22, ac-vic20-native-gcr-media-restore. Data independently sourced from the loaded native board.</summary>
    private sealed record CombinedMedia(byte Ram, byte Rom, byte[]? Tape, ImmutableArray<ImmutableArray<byte>> Tracks,
        C64Native1541RotationContinuation Phase);

    /// <summary>2026-12-22, ac-vic20-native-gcr-media-restore. Compare the same observations for mock and real restore cases.</summary>
    private static void AssertCombinedMedia(CombinedMedia expected, CombinedMedia observed)
    {
        Assert.Equal(expected.Ram, observed.Ram);
        Assert.Equal(expected.Rom, observed.Rom);
        Assert.Equal(expected.Tape, observed.Tape);
        Assert.Equal(expected.Phase, observed.Phase);
        Assert.Equal(expected.Tracks.Length, observed.Tracks.Length);
        for (var track = 0; track < observed.Tracks.Length; track++)
            Assert.True(expected.Tracks[track].AsSpan().SequenceEqual(observed.Tracks[track].AsSpan()),
                $"Drive surface differs at GCR slot {track}.");
    }

    /// <summary>
    /// 2026-12-22, ac-vic20-native-gcr-paused-rotation. Capture the production xvic lease before disposal.
    /// The same native read supplies both the managed transfer and the independent paused observation.
    /// </summary>
    private sealed class CombinedMediaNativeProbe : IViceNativeFactory
    {
        private readonly ViceNativeFactory _factory = new();

        /// <summary>The exact model requested by the public restore.</summary>
        internal ViceMachineModel Model { get; private set; }
        /// <summary>The live pinned snapshot state exported before releasing the same native lease.</summary>
        internal Vic20NativeSnapshotState? Board { get; private set; }

        /// <inheritdoc />
        public async ValueTask<IViceNativeLease> AcquireAsync(
            ViceMachineKind machine, ViceMachineModel model, TimeSpan timeout, CancellationToken cancellationToken)
        {
            Model = model;
            var lease = await _factory.AcquireAsync(machine, model, timeout, cancellationToken).ConfigureAwait(false);
            return new ProbeLease(lease, this);
        }

        /// <summary>2026-12-22, ac-vic20-native-gcr-paused-rotation. Observe the true instance without loading another snapshot.</summary>
        private sealed class ProbeLease(IViceNativeLease lease, CombinedMediaNativeProbe owner) : IViceNativeLease
        {
            public IViceNative Native => lease.Native;

            public async ValueTask DisposeAsync()
            {
                try
                {
                    owner.Board = Assert.IsAssignableFrom<IVic20NativeSnapshotRuntime>(Native).ReadSnapshotBoard(includesRom: false);
                }
                finally
                {
                    await lease.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
    }
}