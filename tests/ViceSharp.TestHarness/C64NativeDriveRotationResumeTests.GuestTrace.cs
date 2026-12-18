using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Protocol;
using ViceSharp.ViceCompatibility.SnapshotFixtures;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64NativeDriveRotationResumeTests
{
    // Pinned drive_snapshot_write_gcrimage_module uses MAX_TRACKS_1571 * 2.
    private const int StockGcrArchiveSlots = 140;

    /// <summary>2026-11-27, TEST-SNP-002 and ac-c64-native-c1541-guest-via2-resume. One completed guest access.</summary>
    private sealed record FirmwareVia2(long HostClock, ulong DriveClock, string Direction, ushort Address, byte Value,
        int HalfTrack, uint HeadBit, byte DataLatch, bool ByteReadyLevel, bool ByteReadyEdge);

    private sealed record FirmwareAnchor(long HostClock, long DriveClock, bool RawGcr, bool Complex,
        int HalfTrack, bool ReadOnly, uint HeadBit, uint TrackLength);

    private sealed record FirmwareFile(string Path, string Hash);

    private sealed record FirmwareReceipt(FirmwareFile Snapshot, FirmwareAnchor Loaded, FirmwareVia2[] Accesses);

    private sealed record TrackDigest(int Index, int Length, string Sha256);

    private sealed record MountedCapture(FirmwareFile Snapshot, FirmwareFile MediaBefore, FirmwareFile MediaAfter,
        long HostClock, long DriveClock, TrackDigest[] Tracks);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// 2026-11-27, TEST-SNP-002 and ac-c64-native-public-1541-gcr.
    /// Use case: Validate the mounted fixture identity before accepting the guest trace.
    /// Acceptance: A no-media control, changed media, or a different snapshot or clock cannot satisfy the mounted lane.
    /// </summary>
    [Fact]
    public void Mock_mounted_fixture_requires_its_manifest_media_and_paused_clocks()
    {
        string mediaHash = new('A', 64);
        string vsfHash = new('B', 64);
        var fixture = new FirmwareFile("mounted.vsf", vsfHash);
        var media = new FirmwareFile("disk.d64", mediaHash);
        var trace = new FirmwareReceipt(fixture, new(5391, 5468, true, true, 36, true, 1, 7692), []);
        var capture = new MountedCapture(fixture, media, media, 5391, 5468, []);
        var manifest = new FixtureManifestEntry
        {
            Machine = "x64sc", Sha256 = vsfHash, Length = 542000, WriteClock = 5391, MediaHashes = [mediaHash]
        };
        AssertMountedIdentity(trace, capture, manifest, 542000);
        Reject(trace with { Loaded = trace.Loaded with { RawGcr = false } }, capture);
        Reject(trace with { Loaded = trace.Loaded with { ReadOnly = false } }, capture);
        Reject(trace, capture with { Snapshot = fixture with { Hash = mediaHash } });
        Reject(trace, capture with { MediaAfter = media with { Hash = vsfHash } });
        Reject(trace, capture with { HostClock = 5392 });
        Reject(trace, capture with { DriveClock = 5469 });
        Assert.ThrowsAny<XunitException>(() => AssertMountedIdentity(trace, capture, manifest, 542001));
        manifest.MediaHashes = [];
        Assert.ThrowsAny<XunitException>(() => AssertMountedIdentity(trace, capture, manifest, 542000));

        void Reject(FirmwareReceipt wrongTrace, MountedCapture wrongCapture) =>
            Assert.ThrowsAny<XunitException>(() => AssertMountedIdentity(wrongTrace, wrongCapture, manifest, 542000));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock firmware via2 trace rejects mutated accesses.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-c1541-guest-via2-resume. Prove that the port comparator rejects changed bus and mechanism state.
    /// 2026-11-28, ac-c64-native-gcr-archive-slot-count. Accept the empty runtime suffix and reject stale bytes there.
    /// </summary>
    [Fact]
    public void Mock_firmware_via2_trace_rejects_mutated_accesses()
    {
        FirmwareVia2 first = new(19656, 5500, "R", 0x1c0d, 0xc0, 36, 0, 0x11, true, false);
        FirmwareVia2 second = new(19656, 5519, "R", 0x1c04, 0x15, 36, 0, 0x11, true, false);
        FirmwareVia2[] witness = [first, second];
        AssertFirmwareVia2(witness, [first with { }, second with { }]);
        Reject(first with { HostClock = first.HostClock + 1 });
        Reject(first with { DriveClock = first.DriveClock + 1 });
        Reject(first with { Direction = "W" });
        Reject(first with { Address = 0x1c00 });
        Reject(first with { Value = 0x40 });
        Reject(first with { HeadBit = 1 });
        Reject(first with { ByteReadyEdge = true });
        Assert.ThrowsAny<XunitException>(() => AssertFirmwareVia2(witness, [second, first]));
        Assert.ThrowsAny<XunitException>(() => AssertFirmwareVia2(witness, [first]));

        TrackDigest[] capturedTracks =
        [
            new(0, 1, "6922E93E3827642CE4B883C756B31ABF80036649D3614BF5FCB3ADDA43B8EA32"),
            new(1, 0, "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855")
        ];
        AssertInstalledTracks(capturedTracks, [[0xA5], []]);
        AssertInstalledTracks(capturedTracks, [[0xA5], [], []]);
        Assert.ThrowsAny<XunitException>(() => AssertInstalledTracks(capturedTracks, [[0x37], []]));
        Assert.ThrowsAny<XunitException>(() => AssertInstalledTracks(capturedTracks, [[], [0xA5]]));
        Assert.ThrowsAny<XunitException>(() => AssertInstalledTracks(capturedTracks, [[0xA5]]));
        Assert.ThrowsAny<XunitException>(() => AssertInstalledTracks(capturedTracks, [[0xA5], [], [0x37]]));

        void Reject(FirmwareVia2 changed) => Assert.ThrowsAny<XunitException>(() => AssertFirmwareVia2(witness, [changed, second]));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore replays the stock guest via2 trace.
    /// Acceptance:
    /// 2026-11-27, TEST-SNP-002 and ac-c64-native-c1541-guest-via2-resume. Restore the exact stock-observed
    /// VSF through the registered service and record the first live VIA2 transfers driven by guest firmware.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public Task Native_public_restore_replays_the_stock_guest_via2_trace() =>
        ComparePublicGuestTrace(mountedRequired: false);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// 2026-11-27, TEST-SNP-002 and ac-c64-native-public-1541-gcr.
    /// Use case: Run the public restore from the stock mounted-media snapshot and its recorded guest bus trace.
    /// Acceptance: Require real GCR media, a matching original capture and a manifest entry for the same VSF.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public Task Native_public_restore_resumes_the_stock_mounted_1541_via2() =>
        ComparePublicGuestTrace(mountedRequired: true);

    /// <summary>
    /// 2026-11-27, TEST-SNP-002. Bind the same exact VIA2 assertions to the selected stock fixture.
    /// Report a missing mounted fixture through the gate's assertion message.
    /// </summary>
    /// <param name="mountedRequired">Whether the supplied fixture must contain the mounted raw-GCR drive state.</param>
    /// <returns>The asynchronous comparison of the registered guest trace.</returns>
    /// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume: Preserve the single async restore transaction, captured mechanism callback and try/finally device restoration. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    /// <remarks>2026-12-13, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume: Read the unchanged tracked manifest as a copied relative fixture in isolated native integration output. Preserve every snapshot hash, media identity and ordered guest-transfer assertion; no build-machine path metadata or emulator behavior changes.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume: Preserve the single async restore transaction, captured mechanism callback and try/finally device restoration.")]
    private static async Task ComparePublicGuestTrace(bool mountedRequired)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string? receiptPath = Environment.GetEnvironmentVariable("VICESHARP_1541_GUEST_VIA2_RECEIPT");
        Assert.False(string.IsNullOrWhiteSpace(receiptPath), mountedRequired
            ? "BLOCKED: Stock mounted 1541 requires VICESHARP_1541_GUEST_VIA2_RECEIPT."
            : "Provide the stock VICE guest VIA2 receipt.");
        var receipt = Assert.IsType<FirmwareReceipt>(JsonSerializer.Deserialize<FirmwareReceipt>(
            await File.ReadAllTextAsync(receiptPath, cancellation).ConfigureAwait(true), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.NotEmpty(receipt.Accesses);
        byte[] payload = await File.ReadAllBytesAsync(receipt.Snapshot.Path, cancellation).ConfigureAwait(true);
        Assert.Equal(receipt.Snapshot.Hash, Convert.ToHexString(SHA256.HashData(payload)));
        if (mountedRequired)
            Assert.True(receipt.Loaded.RawGcr, "BLOCKED: The supplied guest VIA2 receipt is the unmounted 1541 control.");

        MountedCapture? captured = null;
        if (receipt.Loaded.RawGcr)
        {
            string? capturePath = Environment.GetEnvironmentVariable("VICESHARP_1541_MOUNTED_CAPTURE_RECEIPT");
            Assert.False(string.IsNullOrWhiteSpace(capturePath),
                "BLOCKED: Provide the stock disk-bearing VSF capture receipt.");
            captured = Assert.IsType<MountedCapture>(JsonSerializer.Deserialize<MountedCapture>(
                await File.ReadAllTextAsync(capturePath, cancellation).ConfigureAwait(true), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            if (mountedRequired)
            {
                string manifestPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Fixtures", "C64",
                    "vice-vsf-state-transfer-manifest.json"));
                var manifest = FixtureManifest.LoadOrCreate(manifestPath);
                var entries = manifest.Fixtures.Where(entry => global::System.String.Equals(entry.Machine, "x64sc", global::System.StringComparison.Ordinal)
                    && global::System.String.Equals(entry.Sha256, receipt.Snapshot.Hash, global::System.StringComparison.Ordinal)).ToArray();
                Assert.True(entries.Length == 1, "BLOCKED: Record the exact stock mounted VSF in the fixture manifest.");
                AssertMountedIdentity(receipt, captured, entries[0], payload.Length);
            }
        }

        var session = C64NativeDriveViaInstallTests.CreateTrueDriveSession(useStagedHost: true);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), candidate => candidate.BaseAddress == 0x1c00);
        var mechanism = Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>());
        ulong generation = session.SnapshotMutationGeneration;

        var response = await RestorePublicDriveAsync(session, payload, cancellation).ConfigureAwait(true);
        Assert.True(response.Status.Code == RpcStatusCode.Ok, response.Status.Message);
        Assert.Equal(receipt.Loaded.HostClock, response.EmulatorStatus!.Cycle);
        Assert.Equal(generation + 1, session.SnapshotMutationGeneration);
        var checkpoint = mechanism.CaptureCheckpoint();
        var rotation = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(checkpoint.NativeRotation);
        uint activeLength = rotation.GcrTracks.IsDefaultOrEmpty ? 0 :
            (uint)rotation.GcrTracks[rotation.HalfTrack - C64Native1541MechanismContinuation.MinHalfTrack].Length;
        Assert.Equal(receipt.Loaded, new FirmwareAnchor(rig.Clock.TotalCycles, clock.TotalCycles,
            !rotation.GcrTracks.IsDefaultOrEmpty, rotation.Phase.ComplexMode, checkpoint.Head.HalfTrack,
            rotation.ReadOnly == true, rotation.HeadOffset, activeLength));
        if (captured is not null)
        {
            Assert.NotNull(rotation.ReadOnly);
            Assert.Equal(receipt.Snapshot.Hash, captured.Snapshot.Hash);
            Assert.Equal(captured.MediaBefore.Hash, captured.MediaAfter.Hash);
            Assert.Equal(receipt.Loaded.HostClock, captured.HostClock);
            Assert.Equal(StockGcrArchiveSlots, captured.Tracks.Length);
            Assert.Equal(C64Native1541MechanismContinuation.GcrSlotCount, rotation.GcrTracks.Length);
            AssertInstalledTracks(captured.Tracks, rotation.GcrTracks);
        }

        var actual = new List<FirmwareVia2>(receipt.Accesses.Length);
        var observer = new FirmwareVia2Tap(via, CaptureTransfer);
        drive.Bus.UnregisterDevice(via);
        drive.Bus.RegisterDevice(observer);
        try
        {
            rig.Coordinator.Step(receipt.Accesses[^1].HostClock - rig.Clock.TotalCycles);
        }
        finally
        {
            drive.Bus.UnregisterDevice(observer);
            drive.Bus.RegisterDevice(via);
        }
        AssertFirmwareVia2(receipt.Accesses, actual);

        void CaptureTransfer(string direction, ushort address, byte value)
        {
            if (actual.Count == receipt.Accesses.Length)
                return;
            var state = mechanism.CaptureCheckpoint();
            var raw = Assert.IsType<C1541DriveMechanismDevice.NativeRotationCheckpoint>(state.NativeRotation);
            actual.Add(new(rig.Clock.TotalCycles, clock.CpuBusSourceClock, direction, address, value,
                state.Head.HalfTrack, raw.HeadOffset, state.NativeGcrReadLatch!.Value,
                state.ByteReadyLevel, state.ByteReadyEdge));
        }
    }

    /// <summary>2026-11-27, TEST-SNP-002. Match the disk-bearing state to the exact manifest and native receipt.</summary>
    private static void AssertMountedIdentity(FirmwareReceipt trace, MountedCapture capture, FixtureManifestEntry manifest,
        int snapshotLength)
    {
        Assert.True(trace.Loaded.RawGcr);
        Assert.True(trace.Loaded.ReadOnly);
        Assert.Equal(trace.Snapshot.Hash, capture.Snapshot.Hash);
        Assert.Equal(capture.MediaBefore.Hash, capture.MediaAfter.Hash);
        Assert.Equal(trace.Loaded.HostClock, capture.HostClock);
        Assert.Equal(trace.Loaded.DriveClock, capture.DriveClock);
        Assert.Equal("x64sc", manifest.Machine);
        Assert.Equal(trace.Snapshot.Hash, manifest.Sha256);
        Assert.Equal(snapshotLength, manifest.Length);
        Assert.Equal((ulong)trace.Loaded.HostClock, manifest.WriteClock);
        Assert.Contains(capture.MediaBefore.Hash, manifest.MediaHashes, global::System.StringComparer.Ordinal);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-guest-via2-resume. Report the first differing transfer and preserve its exact order.</summary>
    private static void AssertFirmwareVia2(IReadOnlyList<FirmwareVia2> expected, IReadOnlyList<FirmwareVia2> actual)
    {
        for (int index = 0; index < Math.Min(expected.Count, actual.Count); index++)
            Assert.Equal(expected[index], actual[index]);
        Assert.Equal(expected.Count, actual.Count);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-public-1541-gcr. Compare every installed slot with the raw bytes from the stock VSF.
    /// 2026-11-28, ac-c64-native-gcr-archive-slot-count. VICE clears runtime slots beyond the serialized count.
    /// </summary>
    private static void AssertInstalledTracks(IReadOnlyList<TrackDigest> expected, ImmutableArray<ImmutableArray<byte>> actual)
    {
        Assert.InRange(expected.Count, 1, actual.Length);
        for (int index = 0; index < expected.Count; index++)
        {
            var contents = actual[index];
            string hash = Convert.ToHexString(SHA256.HashData(contents.AsSpan()));
            Assert.Equal(expected[index], new TrackDigest(index, contents.Length, hash));
        }
        for (int index = expected.Count; index < actual.Length; index++)
            Assert.Empty(actual[index]);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-guest-via2-resume. Observe a real mapped access after the VIA has handled it.</summary>
    private sealed class FirmwareVia2Tap(Via6522 via, Action<string, ushort, byte> record) : IAddressSpace
    {
        public DeviceId Id => via.Id;
        public string Name => via.Name;
        public bool HandlesAddress(ushort address) => via.HandlesAddress(address);
        public byte Peek(ushort address) => via.Peek(address);
        public void Reset() => via.Reset();

        /// <inheritdoc />
        public byte Read(ushort address)
        {
            byte value = via.Read(address);
            record("R", address, value);
            return value;
        }

        /// <inheritdoc />
        public void Write(ushort address, byte value)
        {
            via.Write(address, value);
            record("W", address, value);
        }
    }
}
