using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-gcr-lease-isolation. Reject retained media from a preceding load.</summary>
    [Fact]
    public void Empty_drive_lease_assertions_reject_prior_raw_media()
    {
        var empty = new DriveMediaObservation(false, false, false, 0, false);
        AssertEmptyDriveLease(empty);
        foreach (var contaminated in new[]
        {
            empty with { Gcr = true },
            empty with { P64 = true },
            empty with { Image = true },
            empty with { TrackLength = 6120 },
            empty with { HasTracks = true }
        })
            Assert.ThrowsAny<XunitException>(() => AssertEmptyDriveLease(contaminated));
    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-gcr-lease-isolation. Load mounted and empty snapshots in consecutive xvic leases.</summary>
    [Theory]
    [InlineData("vic20", "pal", ViceMachineModel.Vic20Pal, 79936UL, "786716A0F5ADF6C1724462678FF27D2EF7FC978FBB3479ECA61E089778958542")]
    [InlineData("vic20ntsc", "ntsc", ViceMachineModel.Vic20Ntsc, 82934UL, "EF602A38BEC3C4B0ACBC7658C9AB2EE0143D0F702DFAB4D090ABD86F6E1CC090")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_lease_does_not_inherit_raw_tracks_from_prior_snapshot(
        string model, string standard, ViceMachineModel nativeModel, ulong readyDriveClock, string sha256)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string? mediaRoot = Environment.GetEnvironmentVariable("VICESHARP_VIC20_COMBINED_MEDIA_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(mediaRoot));
        byte[] mounted = await File.ReadAllBytesAsync(Path.Combine(mediaRoot, $"{model}-media.vsf"), cancellation);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(mounted)));
        byte[] ready = await File.ReadAllBytesAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"ready-xvic-{standard}-unexpanded.vsf"), cancellation);
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var withMedia = await reader.ReadAsync(reader.Prepare(mounted), nativeModel, cancellation);
        var initial = Assert.IsType<C64Native1541MechanismContinuation>(Assert.Single(withMedia.Board.DriveCpus).Mechanism);
        Assert.True(initial.HasGcrImage);
        Assert.Contains(initial.GcrTracks, track => !track.IsDefaultOrEmpty);

        var withoutMedia = await reader.ReadAsync(reader.Prepare(ready), nativeModel, cancellation);
        Assert.Equal(100002UL, withoutMedia.Board.Pipeline.Clk);
        var emptyDrive = Assert.Single(withoutMedia.Board.DriveCpus);
        Assert.Equal(readyDriveClock, emptyDrive.Clock);
        var final = Assert.IsType<C64Native1541MechanismContinuation>(emptyDrive.Mechanism);
        AssertEmptyDriveLease(new(final.HasImage, final.HasGcrImage, final.HasP64Image,
            final.TrackLength, !final.GcrTracks.IsDefaultOrEmpty && final.GcrTracks.Any(track => !track.IsDefaultOrEmpty)));
    }

    /// <summary>2026-12-22, ac-vic20-native-gcr-lease-isolation. Native image flags and raw surface data observed without clocking.</summary>
    private sealed record DriveMediaObservation(bool Image, bool Gcr, bool P64, uint TrackLength, bool HasTracks);

    /// <summary>2026-12-22, ac-vic20-native-gcr-lease-isolation. Apply identical empty checks to the mock and stock ordering cases.</summary>
    private static void AssertEmptyDriveLease(DriveMediaObservation empty)
    {
        Assert.False(empty.Image);
        Assert.False(empty.Gcr);
        Assert.False(empty.P64);
        Assert.Equal(0U, empty.TrackLength);
        Assert.False(empty.HasTracks);
    }
}
