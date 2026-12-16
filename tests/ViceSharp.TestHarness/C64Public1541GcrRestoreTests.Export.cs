using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64Public1541GcrRestoreTests
{
    private const long SavedHostClock = 5391;
    private const long SavedDriveClock = 5468;
    private const ushort RamWitness = 0x0200;
    private const byte SavedRam = 0x77;

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Capture the public result and frozen disk after applying a native export.</summary>
    private sealed record AppliedRaw(RpcStatusCode Status, long? ReportedClock, long HostClock,
        long DriveClock, int HalfTrack, uint HeadOffset, bool? ReadOnly, ulong GenerationDelta,
        byte Ram, int TrackCount, byte TrackByte, int PopulatedSlots);

    private static readonly AppliedRaw ExpectedApply =
        new(RpcStatusCode.Ok, SavedHostClock, SavedHostClock, SavedDriveClock, 2, 3, true, 1, SavedRam, 168, 0xA5, 1);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock export assertions reject wrong drive state and commit.2026-11-27, ac-c64-native-public-1541-gcr. Check that wrong clocks, raw data or transaction effects fail the assertions.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_export_assertions_reject_wrong_drive_state_and_commit()
    {
        var witnessed = new AppliedRaw(RpcStatusCode.Ok, 5391, 5391, 5468, 2, 3, true, 1, 0x77, 168, 0xA5, 1);
        AssertRawApply(witnessed);
        Reject(witnessed with { ReportedClock = 0 });
        Reject(witnessed with { HostClock = 5392 });
        Reject(witnessed with { DriveClock = 5469 });
        Reject(witnessed with { GenerationDelta = 0 });
        Reject(witnessed with { HeadOffset = 4 });
        Reject(witnessed with { HalfTrack = 3 });
        Reject(witnessed with { ReadOnly = false });
        Reject(witnessed with { Ram = 0 });
        Reject(witnessed with { TrackCount = 167 });
        Reject(witnessed with { TrackByte = 0 });
        Reject(witnessed with { PopulatedSlots = 2 });

        static void Reject(AppliedRaw wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertRawApply(wrong));
    }

    /// <summary>
    /// Use case: Public restore installs the exported surface and rejects an omitted disk.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-gcr and TEST-SNP-002.
    /// Apply the complete scripted native export through the public coordinator, then prove rejection
    /// of a second successful native decode whose export lacks the declared mounted disk.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-public-1541-gcr). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task Public_restore_installs_the_exported_surface_and_rejects_an_omitted_disk()
    {
        var session = CreateRawMediaTarget();
        var registered = new EmulatorRuntimeRegistry();
        registered.Add(session);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        var ram = Assert.IsAssignableFrom<IMemory>(rig.Devices.GetByRole(DeviceRole.SystemRam));
        var payload = MakeEnvelope(Layouts[0]);
        ulong generation = session.SnapshotMutationGeneration;

        var applied = await RestoreAsync(includeRaw: true);
        var installed = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(
            mechanism.CaptureCheckpoint().NativeRotation);
        AssertRawApply(new(applied.Status.Code, applied.EmulatorStatus?.Cycle, rig.Clock.TotalCycles,
            drive.Clock.TotalCycles, installed.HalfTrack, installed.HeadOffset, installed.ReadOnly,
            session.SnapshotMutationGeneration - generation, ram.Span[RamWitness], installed.GcrTracks.Length,
            Assert.Single(installed.GcrTracks[0]), installed.GcrTracks.Count(track => !track.IsEmpty)));

        var previousDisk = mechanism.CaptureCheckpoint();
        ram.Span[RamWitness] = 0x19;
        var previousRam = ram.Span.ToArray();
        generation = session.SnapshotMutationGeneration;
        var rejected = await RestoreAsync(includeRaw: false);
        Assert.Equal(RpcStatusCode.Internal, rejected.Status.Code);
        Assert.Contains("did not export the embedded raw drive-8 image", rejected.Status.Message, StringComparison.Ordinal);
        Assert.Null(rejected.EmulatorStatus);
        Assert.Equal((SavedHostClock, SavedDriveClock, generation),
            (rig.Clock.TotalCycles, drive.Clock.TotalCycles, session.SnapshotMutationGeneration));
        Assert.True(previousRam.AsSpan().SequenceEqual(ram.Span));
        var afterRejection = mechanism.CaptureCheckpoint();
        Assert.True(previousDisk.Head.GcrTrack.AsSpan().SequenceEqual(afterRejection.Head.GcrTrack.AsSpan()));
        // CaptureCheckpoint copies the head buffer, so compare its contents separately.
        Assert.Equal(previousDisk, afterRejection with
        {
            Head = afterRejection.Head with { GcrTrack = previousDisk.Head.GcrTrack }
        });

        async Task<RestoreSnapshotResponse> RestoreAsync(bool includeRaw)
        {
            var native = new ScriptedRawReader(payload, includeRaw);
            ISnapshotService service = new SnapshotServiceHost(registered, native);
            var response = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, payload)),
                TestContext.Current.CancellationToken).ConfigureAwait(true);
            Assert.Equal((1, 1, 1), (native.Acquisitions, native.Loads, native.Releases));
            return response;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Apply the same verification to mock and real public observations.</summary>
    private static void AssertRawApply(AppliedRaw candidate) => Assert.Equal(ExpectedApply, candidate);

    /// <summary>
    /// 2026-11-27, ac-c64-native-public-1541-gcr. Use the pinned single-sided slot order and the
    /// paused host and 1541 clocks. An independent byte marks the installed first half-track.
    /// </summary>
    private static C64NativeSnapshotDevices ScriptedDevices(bool includeRaw)
    {
        var track = ImmutableArray.Create((byte)0xA5);
        var raw = Enumerable.Repeat(ImmutableArray<byte>.Empty, 168).ToImmutableArray().SetItem(0, track);
        var circuit = new C64Native1541ReferenceCircuit(0, 0, 200, 0x1234abcd, 0, 0, 0, 0, 39, 0, 0, 0);
        var rotation = new C64Native1541RotationContinuation(SavedDriveClock, 0, 0, 0, 0, 0, 0,
            true, 0, 0, 0, 30000, 0, 0, circuit);
        var mechanism = new C64Native1541MechanismContinuation(2, 0, false, 0, true, false, 3, true, false,
            true, 0xA5, SavedDriveClock, 0, false, 1, rotation, raw, ReadOnly: true);
        var via = new NativeViaContinuation(SavedDriveClock, 0, null, 0, 0, null, null, null, null,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, false, 0, 0, 0, 0, 16, 0, 0);
        var drive = new C64Native1541CpuContinuation(8, SavedDriveClock, 0xEAA0, 0, 0, 0, 0xFD, 0x24, 0,
            SavedHostClock, SavedDriveClock, 0, 0, 0, 65536, 0, 0, 0,
            ImmutableArray.Create(new byte[2048]), [via, via], includeRaw ? mechanism : null);
        var pixels = ImmutableArray.Create(new byte[40]);
        var vic = new C64NativeVicContinuation(85, 36, false, false, true, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            pixels, pixels);
        return new C64NativeSnapshotDevices(vic, [SavedHostClock, SavedHostClock, SavedHostClock, SavedHostClock],
            [0, 0, 0, 0], 0, 0, ImmutableArray.Create(new byte[1024]), DriveCpus: [drive]);
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Script a successful VICE decode and an independent export.</summary>
    private sealed class ScriptedRawReader(byte[] payload, bool includeRaw) :
        IViceNativeFactory, IViceNativeLease, IC64NativeSnapshotRuntime, IViceNative
    {
        public int Acquisitions { get; private set; }
        public int Loads { get; private set; }
        public int Releases { get; private set; }
        private bool _prepared;
        public IViceNative Native => this;

        /// <inheritdoc />
        public ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            Assert.Equal((ViceMachineKind.C64Sc, ViceMachineModel.C64CPal), (machine, model));
            Acquisitions++;
            return ValueTask.FromResult<IViceNativeLease>(this);
        }

        /// <inheritdoc />
        public void PrepareSnapshot(int viciiModel, uint driveNoneMask)
        {
            Assert.Equal((1, 14u), (viciiModel, driveNoneMask));
            _prepared = true;
        }

        /// <inheritdoc />
        public int ReadSnapshot(string path)
        {
            Assert.True(_prepared);
            Assert.Equal(payload, File.ReadAllBytes(path));
            Loads++;
            return 0;
        }

        /// <inheritdoc />
        public C64NativeSnapshotDevices ReadSnapshotDevices()
        {
            Assert.Equal(1, Loads);
            return ScriptedDevices(includeRaw);
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Releases++;
            return ValueTask.CompletedTask;
        }

        /// <inheritdoc />
        public MachineState GetState() => new() { PC = 0xA474, P = 0x24, S = 0xFD };
        /// <inheritdoc />
        public NativeCpuPipelineState GetCpuPipelineState() => new() { Clk = SavedHostClock, PportDir = 0x2F, PportData = 0x37 };
        /// <inheritdoc />
        public NativeVicState GetVicState() => new() { Registers = new byte[64] };
        /// <inheritdoc />
        public NativeCiaState GetCiaState(int ciaIndex) => default;
        /// <inheritdoc />
        public byte PeekRam(ushort address) => address == RamWitness ? SavedRam : (byte)0;

        public void Dispose() => throw new NotSupportedException();
        public void Reset() => throw new NotSupportedException();
        public void Step() => throw new NotSupportedException();
        public void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode) => throw new NotSupportedException();
        public void AttachDisk(uint unit, uint drive, string path) => throw new NotSupportedException();
        public void DetachDisk(uint unit, uint drive) => throw new NotSupportedException();
        public void SetKeyboardMatrixKey(int row, int column, bool pressed) => throw new NotSupportedException();
        public int FeedKeyboardBuffer(ReadOnlySpan<byte> petscii) => throw new NotSupportedException();
        public void FlushKeyboardBuffer() => throw new NotSupportedException();
        public int Autostart(string path) => throw new NotSupportedException();
        public bool AutostartInProgress() => throw new NotSupportedException();
        public void StepCycles(uint cycles) => throw new NotSupportedException();
        public byte PeekBus(ushort address) => throw new NotSupportedException();
        public void WriteBus(ushort address, byte value) => throw new NotSupportedException();
        public int WriteSnapshot(string path) => throw new NotSupportedException();
        public Vic20VideoLockstepState GetVic20VideoState() => throw new NotSupportedException();
        public bool TryCaptureVisibleFrame(byte[] bgraBuffer, out int width, out int height) => throw new NotSupportedException();
        public bool TryCaptureFrameIndices(byte[] indexBuffer, out int width, out int height) => throw new NotSupportedException();
        public int RenderVic20Samples(short[] buffer, int sampleRate, int cyclesPerSec, int deltaTCycles) => throw new NotSupportedException();
    }
}
