using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Security.Cryptography;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-tracks and TEST-SNP-002.
/// Compare every ordered GCR buffer without clocking or modifying the drive.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-gcr-tracks). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64Native1541GcrTrackTests
{
    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-tracks. Fingerprint every populated slot and count the empty ones.</summary>
    private sealed record TrackSignature(int Slots, int Populated, int ByteCount, string Sha256);

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-tracks. The paused observations before and after a complete paired export.</summary>
    private sealed record Readout(bool EmptyBefore, bool HostUnchanged, bool DriveUnchanged, bool HeadUnchanged,
        bool RotationUnchanged, ImmutableArray<ImmutableArray<byte>> First, ImmutableArray<ImmutableArray<byte>> Second);

    /// <summary>2026-11-27, ac-c64-native-c1541-write-protect-export. The direct mount observations in read-only and writable order.</summary>
    private sealed record ProtectionReadout(bool? Protected, bool? Writable, bool HostUnchanged, bool DriveUnchanged);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock write protect export rejects inverted missing or fabricated bits and live mutations.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-c1541-write-protect-export. Verify discrimination of the two disk modes, legacy availability and clock changes.
    /// </summary>
    [Fact]
    public void Mock_write_protect_export_rejects_inverted_missing_or_fabricated_bits_and_live_mutations()
    {
        var current = new ProtectionReadout(true, false, true, true);
        var legacy = new ProtectionReadout(null, null, true, true);
        AssertProtectionReadout(current, current);
        AssertProtectionReadout(legacy, legacy);

        foreach (var wrong in new[]
        {
            current with { Protected = false },
            current with { Writable = true },
            current with { Protected = null },
            current with { Writable = null },
            current with { HostUnchanged = false },
            current with { DriveUnchanged = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertProtectionReadout(current, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertProtectionReadout(legacy, legacy with { Protected = false }));
        Assert.ThrowsAny<XunitException>(() => AssertProtectionReadout(legacy, legacy with { Writable = false }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-write-protect-export. Use the same assertions in the scripted and mounted cases.</summary>
    private static void AssertProtectionReadout(ProtectionReadout expected, ProtectionReadout actual) =>
        Assert.Equal(expected, actual);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native drive exports the read only d64 as exact gcr tracks.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-c1541-gcr-tracks. Compare all stock buffers on a direct read-only attachment.
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Bind the held raw half-track to the reference clock assertions.
    /// 2026-11-27, ac-c64-native-c1541-write-protect-export. Compare both media modes without advancing either clock.
    /// </summary>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-gcr-tracks, ac-c64-native-c1541-gcr-read-circuit, ac-c64-native-c1541-write-protect-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_drive_exports_the_read_only_d64_as_exact_gcr_tracks()
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("The pinned read-only 1541 probe uses the Linux VICE runtime.");

        const string diskHash = "33D8CD0D3E1C7D7D75F73B1265D2A7FC12EEC50F85E63983EC0BE9BEA4ADCECD";
        string source = Path.Combine(AppContext.BaseDirectory, "Fixtures", "D64", "frostpoint.d64");
        Assert.Equal(diskHash, HashFile(source));
        var scratch = Directory.CreateTempSubdirectory("vice-sharp-gcr-");
        try
        {
            string disk = Path.Combine(scratch.FullName, "frostpoint.d64");
            File.Copy(source, disk);
            File.SetUnixFileMode(disk, UnixFileMode.UserRead);
            string writableDisk = Path.Combine(scratch.FullName, "frostpoint-writable.d64");
            File.Copy(source, writableDisk);
            File.SetUnixFileMode(writableDisk, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            var (projected, protection) = await C64NativeDriveMechanismSnapshotTests.InspectPausedFixtureAsync(
                "active-1541-pending-irq-c64c.vsf",
                "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375",
                (native, runtime) =>
                BanachObserveGcrTracks(native, runtime, disk, writableDisk), TestContext.Current.CancellationToken);
            AssertTrackReadout(new TrackSignature(168, 84, 591508, "FF7EEB87711E9BD043688F56FE9E9B758FB2DCD3E8D0000A19F88B2E1D8169CB"), projected);
            C64Native1541GcrReadCircuitTests.AssertStockTrack(projected.First[36 - 2].AsSpan());
            bool legacyProtection = string.Equals(Environment.GetEnvironmentVariable("VICESHARP_TEST_LEGACY_1541_PROTECTION"), "1", global::System.StringComparison.Ordinal);
            AssertProtectionReadout(legacyProtection ? new(null, null, true, true) : new(true, false, true, true), protection);
            Assert.Equal(diskHash, HashFile(disk));
            Assert.Equal(diskHash, HashFile(writableDisk));
            Assert.Equal(diskHash, HashFile(source));
        }
        finally
        {
            scratch.Delete(recursive: true);
        }

        static string HashFile(string path)
        {
            using var file = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(file));
        }
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock gcr track export rejects missing or corrupted bytes and live mutations.2026-11-27, ac-c64-native-c1541-gcr-tracks. Accept independent raw track bytes and reject errors in each observed field.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_gcr_track_export_rejects_missing_or_corrupted_bytes_and_live_mutations()
    {
        var tracks = Enumerable.Repeat(ImmutableArray<byte>.Empty, 168).ToImmutableArray()
            .SetItem(0, [0x99, 0x2e, 0xdd]).SetItem(34, [0x55, 0xff]);
        var pinned = new TrackSignature(168, 2, 5, "5891736F67F8FFF7C88CA90974484CE7DEF3A84FFD2791E0B029A7A94A2433B6");
        var good = new Readout(true, true, true, true, true, tracks, tracks);
        AssertTrackReadout(pinned, good);

        foreach (var wrong in new[]
        {
            good with { EmptyBefore = false },
            good with { HostUnchanged = false },
            good with { DriveUnchanged = false },
            good with { HeadUnchanged = false },
            good with { RotationUnchanged = false },
            good with { First = tracks.RemoveAt(167) },
            good with { First = tracks.SetItem(34, tracks[0]).SetItem(0, tracks[34]) },
            good with { First = tracks.SetItem(35, tracks[34]).SetItem(34, []) },
            good with { First = tracks.SetItem(0, [0x99, 0x2e, 0x00]) },
            good with { First = tracks.SetItem(34, [0x55]) },
            good with { Second = tracks.SetItem(34, [0x55, 0xf0]) }
        })
            Assert.ThrowsAny<XunitException>(() => AssertTrackReadout(pinned, wrong));
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-tracks. Use the same observations for the mock and the paused stock runtime.
    /// </summary>
    private static void AssertTrackReadout(TrackSignature expected, Readout actual)
    {
        Assert.True(actual.EmptyBefore);
        Assert.True(actual.HostUnchanged);
        Assert.True(actual.DriveUnchanged);
        Assert.True(actual.HeadUnchanged);
        Assert.True(actual.RotationUnchanged);
        Assert.Equal(expected, Fingerprint(actual.First));
        Assert.Equal(expected, Fingerprint(actual.Second));
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-tracks. The independent stock diagnostic hashes LE index and length with every track.
    /// </summary>
    private static TrackSignature Fingerprint(ImmutableArray<ImmutableArray<byte>> tracks)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> metadata = stackalloc byte[8];
        int populated = 0;
        int bytes = 0;
        for (int index = 0; index < tracks.Length; index++)
        {
            var track = tracks[index];
            if (track.IsDefaultOrEmpty)
                continue;

            BinaryPrimitives.WriteInt32LittleEndian(metadata, index);
            BinaryPrimitives.WriteInt32LittleEndian(metadata[4..], track.Length);
            hash.AppendData(metadata);
            hash.AppendData(track.AsSpan());
            populated++;
            bytes += track.Length;
        }

        return new TrackSignature(tracks.Length, populated, bytes, Convert.ToHexString(hash.GetHashAndReset()));
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="native">The existing native input.</param>
    /// <param name="runtime">The existing runtime input.</param>
    /// <param name="disk">The existing disk input.</param>
    /// <param name="writableDisk">The existing writableDisk input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-c1541-gcr-tracks, ac-c64-native-c1541-gcr-read-circuit, ac-c64-native-c1541-write-protect-export). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static (Readout, ProtectionReadout) BanachObserveGcrTracks(global::ViceSharp.Abstractions.IViceNative native, IC64NativeSnapshotRuntime runtime, string disk, string writableDisk) {

                    var empty = Assert.Single(runtime.ReadSnapshotDevices().DriveCpus);
                    var mechanism = Assert.IsType<C64Native1541MechanismContinuation>(empty.Mechanism);
                    bool emptyBefore = !mechanism.HasGcrImage && mechanism.GcrTracks.IsDefaultOrEmpty;

                    native.AttachDisk(8, 0, disk);
                    ulong hostBefore = native.GetCpuPipelineState().Clk;
                    var first = Assert.Single(runtime.ReadSnapshotDevices().DriveCpus);
                    var second = Assert.Single(runtime.ReadSnapshotDevices().DriveCpus);
                    ulong hostAfter = native.GetCpuPipelineState().Clk;
                    var a = Assert.IsType<C64Native1541MechanismContinuation>(first.Mechanism);
                    var b = Assert.IsType<C64Native1541MechanismContinuation>(second.Mechanism);
                    Assert.Equal((8, true, false), (first.Unit, a.HasGcrImage, a.HasP64Image));
                    Assert.Equal(a.ReadOnly, b.ReadOnly);
                    var trackReadout = new Readout(emptyBefore, hostBefore == hostAfter, first.Clock == second.Clock,
                        (a.HalfTrack, a.Side, a.HeadOffset, a.TrackLength) == (b.HalfTrack, b.Side, b.HeadOffset, b.TrackLength),
                        a.Rotation == b.Rotation, a.GcrTracks, b.GcrTracks);

                    native.AttachDisk(8, 0, writableDisk);
                    ulong writableBefore = native.GetCpuPipelineState().Clk;
                    var writable = Assert.Single(runtime.ReadSnapshotDevices().DriveCpus);
                    var repeated = Assert.Single(runtime.ReadSnapshotDevices().DriveCpus);
                    var writableState = Assert.IsType<C64Native1541MechanismContinuation>(writable.Mechanism);
                    Assert.True(writableState.HasGcrImage);
                    Assert.Equal(writableState.ReadOnly, repeated.Mechanism?.ReadOnly);
                    return (trackReadout, new ProtectionReadout(a.ReadOnly, writableState.ReadOnly,
                        hostBefore == hostAfter && writableBefore == native.GetCpuPipelineState().Clk,
                        first.Clock == second.Clock && writable.Clock == repeated.Clock));
                
    }
}
