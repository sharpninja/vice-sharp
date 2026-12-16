using System.Collections.Immutable;
using System.IO.Compression;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-canvas and TEST-SNP-002/ac-01.
/// Specify the saved VIC-II canvas, its independent raster cursor, and restore-time cache invalidation.
/// </summary>
/// <remarks>
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075.
/// viciisc/vicii-snapshot.c:97-98,274-292 separates the chip scanline from the raster restore and
/// calls raster_force_repaint after raster_snapshot_read and before module close.
/// raster/raster-snapshot.c:84-105 loads cursor, geometry and all padded indices.
/// raster/raster.c:512-516 sets dont_cache and clears num_cached_lines. This witness ends at
/// the native reader return. The managed binding checks immediate frame service readout before
/// resuming and verifies that the first line close advances the separate presentation cursor.
/// </remarks>
public sealed class C64NativeVicRasterCanvasStateTests
{
    private const int CanvasWidth = 384;
    private const int CanvasHeight = 312;
    private const int Pitch = 384;
    private const int PaddedLength = 121344;
    private const int ScanlineLength = 520;
    private const long FrameWrapClock = 19656;

    // raster/raster.c:73-77,134-146 and viciisc/vicii-timing.h:68-69.
    // Two leading padding rows precede physical raster lines 16 through 287.
    private const int FirstVisibleIndex = (2 + 16) * Pitch;
    private const int VisibleLength = 272 * Pitch;

    // Both native-c64-vic-draw-stock-r4 frame/step-24.vsf files have identical selected bytes.
    // c64, model 0: 8E2F7AB5AF8C65393376FE80F723087525A75045E674F2CE22A0D17E046480BE.
    // c64c, model 1: 833EAAFFD29ADD89F32EC60955B309C1122BBD0BAD336680BBBB8A2478311077.
    // The gzip members contain the source VIC-II payload slices at 169 and 2071, respectively.
    private const string StockScanlineGzip = "H4sIAAAAAAACA2NjGwUjETCgAQAJrW3aCAIAAA==";
    private const string StockCanvasGzip = """
        H4sIAAAAAAACA+3VwQqCQBSG0WFuaqDk+79tY8zdtGhIWlScT/FHaCjOplIkSZIkSZIkSZKk
        /2mWJEmSJEmSJEmSJEmSJEmSJEmSpJMtsUS7F3tu+fPnz58/f/78+fPnz58/f/78+fPnz58/
        f/78+fPnz58/f/78+XPkz9/y52/587f8+Vv+/C1//pY/f8ufv+XP3/Lnb/nz58+fP3/+/Pnz
        58+fP3/+/Pnz58+fP3/+/Pnz58+fP3/+/Plz5M/f8udv+fO3/Plb/vwtf/6WP3/Ln7/lz9/y
        52/58+fPnz9//vz58+fPnz9//vz58+fPnz9//vz58+fPnz9//vz5c+TP3/Lnb/nzt/z5W/78
        LX/+lj9/y5+/5c/f8udv+fPnz58/f/78+fPnz58/f/78+fPnz58/f/78+fPnz58/f/78+XPk
        z9/y52/587f8+Vv+/C1//pY/f8ufv+XP3/Lnb/nz58+fP3/+/Pnz58+fP3/+/Pnz58+fP3/+
        /Pnz58//W/xr1Gh33WOPeDxed2nX8cjPP7+Pzpd2HY811mj3mufzfXR+atfx2GKLdm/8+X/S
        /9pbeqW390b+Uy8/n2633si/9vJ8fn/+Hv78+fPn7/+XP/9ZkiRJkiRJkiRJkiRJkiRJkiRJ
        kiS9XZEkSZIkSZIkSZIkSZIk6Qe7Ax8StKYA2gEA
        """;

    private enum Phase
    {
        RasterTailRead,
        CacheInvalidated,
        VicModuleReturning
    }

    private sealed record RasterState(int Model, int ChipLine, int ChipCycle, bool FrameStart,
        int CanvasLine, int ScanlineCursor, int Width, int Height, int RowPitch,
        byte[] Scanline, byte[] PaddedIndices, byte[] VisibleIndices);

    private readonly record struct Boundary(Phase Phase, RasterState Raster, bool DontCache, int CachedLines);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04 and TEST-SNP-002/ac-01.
    /// Accept each pinned PAL wrap projection and discriminate incomplete, stale, or misordered restores.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-canvas.
    /// Use case: Compare a scripted restore at each pinned PAL frame-wrap checkpoint.
    /// Acceptance: The expected canvas, scanline, and cursors pass. Stale state, incomplete state, and misordered cache invalidation fail.
    /// </summary>
    [Theory]
    [InlineData("c64", 0)]
    [InlineData("c64c", 1)]
    public void Scripted_canvas_restore_rejects_stale_state_and_misordered_repaint(string profile, int nativeModel)
    {
        byte[] padded = ExpandFixture(StockCanvasGzip, PaddedLength);
        byte[] scanline = ExpandFixture(StockScanlineGzip, ScanlineLength);
        var restored = new RasterState(nativeModel, 311, 0, true, 0, 504, CanvasWidth, CanvasHeight, Pitch,
            scanline, padded, padded.AsSpan(FirstVisibleIndex, VisibleLength).ToArray());

        // The two pre-invalidation cache values are deliberately seeded mock values.
        var tailRead = new Boundary(Phase.RasterTailRead, restored, DontCache: false, CachedLines: 17);
        var invalidate = new Boundary(Phase.CacheInvalidated, restored, DontCache: true, CachedLines: 0);
        var returning = new Boundary(Phase.VicModuleReturning, restored, DontCache: true, CachedLines: 0);
        AssertCanvasRestore(profile, [tailRead, invalidate, returning]);

        RejectState(restored with { PaddedIndices = [] });
        RejectState(restored with { PaddedIndices = new byte[PaddedLength] });
        RejectState(restored with { PaddedIndices = scanline });
        RejectState(restored with { Scanline = padded[..ScanlineLength] });
        RejectState(restored with { CanvasLine = restored.ChipLine });
        RejectState(restored with { VisibleIndices = padded.AsSpan(FirstVisibleIndex - Pitch, VisibleLength).ToArray() });
        RejectState(restored with { RowPitch = Pitch - 1 });

        Reject([tailRead, invalidate with { DontCache = false }, returning]);
        Reject([tailRead, invalidate with { CachedLines = 17 }, returning]);
        Reject([invalidate, tailRead, returning]);
        Reject([tailRead, returning, invalidate]);
        Reject([tailRead, returning]);

        void RejectState(RasterState incorrect) =>
            Reject([tailRead, invalidate with { Raster = incorrect }, returning]);

        void Reject(Boundary[] incorrect) =>
            Assert.ThrowsAny<XunitException>(() => AssertCanvasRestore(profile, incorrect));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-canvas and TEST-SNP-002/ac-01.
    /// Restore the stock frame-wrap image through the public PAL service and read the published BGRA immediately.
    /// Verify the independent cursor through the first resumed line close and restore the previous canvas on rollback.
    /// Use case: Load a pinned PAL frame-wrap snapshot through the public service.
    /// Acceptance: The published BGRA frame matches at restore, and the canvas cursor advances at the first resumed line close. Failed apply restores the prior canvas, cursor, and frame.
    /// </summary>
    /// <param name="profile">The PAL C64 machine profile.</param>
    /// <param name="fixtureSha256">SHA-256 of the original stock VSF, before any input adapter.</param>
    [Theory]
    [InlineData("c64", "8E2F7AB5AF8C65393376FE80F723087525A75045E674F2CE22A0D17E046480BE")]
    [InlineData("c64c", "833EAAFFD29ADD89F32EC60955B309C1122BBD0BAD336680BBBB8A2478311077")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_publishes_stock_raster_canvas_and_rolls_back(string profile,
        string fixtureSha256)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var fixture = await ReadStockWrapAsync(profile, fixtureSha256, cancellation).ConfigureAwait(true);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-raster-canvas", board.Architecture, board);
        registry.Add(session);
        ISnapshotService snapshots = new SnapshotServiceHost(registry);
        IVideoService video = new VideoServiceHost(registry);
        var frameRequest = new SessionRequest(session.SessionId);

        InstallControlledPalette(vic);
        var priorIndices = new byte[PaddedLength];
        Array.Fill(priorIndices, (byte)15);
        var sentinelCanvas = new VideoRenderer.RasterCanvas(17, CanvasWidth, CanvasHeight, Pitch,
            ImmutableArray.CreateRange(priorIndices));
        vic.InstallNativeRasterCanvas(sentinelCanvas);

        var generation = session.SnapshotMutationGeneration;
        var result = await snapshots.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, fixture)), cancellation).ConfigureAwait(true);
        Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
        var status = Assert.IsType<EmulatorStatusDto>(result.EmulatorStatus);
        Assert.Equal((FrameWrapClock, (ushort)0x8119, generation + 1),
            (status.Cycle, status.Pc, session.SnapshotMutationGeneration));

        AssertStockRaster(profile, CaptureRaster(vic));
        var stockPadded = ExpandFixture(StockCanvasGzip, PaddedLength);
        var expectedBgra = ToControlledBgra(stockPadded.AsSpan(FirstVisibleIndex, VisibleLength));
        var restoredFrame = await ReadFrameAsync(video, frameRequest, cancellation).ConfigureAwait(true);
        Assert.Equal((CanvasWidth, 272, FrameWrapClock), (restoredFrame.Width, restoredFrame.Height, restoredFrame.Cycle));
        Assert.Equal(expectedBgra, restoredFrame.Bgra);

        VerifyFirstResumedLine(board, vic);
        await VerifyFailedApplyRollbackAsync(new NativeSnapshotRestoreTransaction(registry), session, vic,
            sentinelCanvas, video, cancellation).ConfigureAwait(true);
    }

    /// <summary>Verify the runtime input directory receipt and exact bytes passed to the public service.</summary>
    private static async Task<byte[]> ReadStockWrapAsync(string profile, string fixtureSha256,
        CancellationToken cancellation)
    {
        string directory = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_DRAW_VSF_DIR") ??
            throw new InvalidOperationException("Supply the pinned stock VIC-II draw checkpoint directory.");
        byte[] receipt = await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation)
            .ConfigureAwait(true);
        Assert.Equal("3A2B5EECBCA56BE34BAF5EFF81FB8E4D41BBDFA97FB912C67A860640A23BEE2F",
            Convert.ToHexString(SHA256.HashData(receipt)));
        byte[] fixture = await File.ReadAllBytesAsync(Path.Combine(directory, $"{profile}-frame", "step-24.vsf"),
            cancellation).ConfigureAwait(true);
        Assert.Equal(fixtureSha256, Convert.ToHexString(SHA256.HashData(fixture)));
        return fixture;
    }

    /// <summary>Observe actual VIC-II latches and raster canvas without stepping or reading guest I/O.</summary>
    private static RasterState CaptureRaster(Mos6569 vic)
    {
        var canvas = Assert.IsType<VideoRenderer.RasterCanvas>(vic.CaptureNativeRasterCanvas());
        var chip = vic.CaptureSnapshotState();
        var draw = vic.CaptureRendering().Draw;
        var padded = canvas.PaddedIndices.ToArray();
        return new(vic is Mos8565 ? 1 : 0, chip.RasterLine, chip.InLineCycle, vic.CaptureFrameStart().StartOfFrame,
            canvas.Line, draw.DbufOffset, canvas.Width, canvas.Height, canvas.Pitch, draw.LineIndices,
            padded, padded.AsSpan(FirstVisibleIndex, VisibleLength).ToArray());
    }

    /// <summary>Exercise the same public frame endpoint on both sides of restore and rollback.</summary>
    private static async Task<VideoFrameDto> ReadFrameAsync(IVideoService video, SessionRequest request,
        CancellationToken cancellation)
    {
        var response = await video.GetFrameAsync(request, cancellation).ConfigureAwait(true);
        Assert.True(response.Status.Code == RpcStatusCode.Ok, response.Status.Message);
        return Assert.IsType<VideoFrameDto>(response.Frame);
    }

    /// <summary>Install deterministic, channel-distinct destination colors for all VIC-II indices.</summary>
    private static void InstallControlledPalette(Mos6569 vic)
    {
        for (int index = 0; index < 16; index++)
            vic.SetPaletteColor(index, (byte)(0x10 + index), (byte)(0x40 + index), (byte)(0x80 + index));
    }

    /// <summary>Project the independent stock visible indices to expected BGRA without the renderer.</summary>
    private static byte[] ToControlledBgra(ReadOnlySpan<byte> indices)
    {
        var bytes = new byte[indices.Length * 4];
        for (int index = 0; index < indices.Length; index++)
        {
            int color = indices[index] & 0x0F;
            int offset = index * 4;
            bytes[offset] = (byte)(0x80 + color);
            bytes[offset + 1] = (byte)(0x40 + color);
            bytes[offset + 2] = (byte)(0x10 + color);
            bytes[offset + 3] = 0xFF;
        }
        return bytes;
    }

    /// <summary>
    /// Match the saved stock step-25 phase, then the pinned PAL line close.
    /// VICE viciisc/vicii-cycle.c:447-461 and viciisc/vicii.c:436-445 advance the
    /// raster canvas cursor at line close and signal VSync only when that cursor wraps to zero.
    /// </summary>
    private static void VerifyFirstResumedLine(IMachine board, Mos6569 vic)
    {
        var clock = Assert.IsType<SystemClock>(board.Clock);
        int completedFrames = 0;
        void CountFrame(object? _, EventArgs __) => completedFrames++;
        vic.FrameCompleted += CountFrame;
        try
        {
            clock.Step(2);
            var resumed = CaptureRaster(vic);
            Assert.Equal((0, 2, false, 0), (resumed.ChipLine, resumed.ChipCycle, resumed.FrameStart, resumed.CanvasLine));
            clock.Step(60);
            Assert.Equal(0, Assert.IsType<VideoRenderer.RasterCanvas>(vic.CaptureNativeRasterCanvas()).Line);
            clock.Step();
            Assert.Equal(FrameWrapClock + 63, clock.TotalCycles);
            Assert.Equal(1, Assert.IsType<VideoRenderer.RasterCanvas>(vic.CaptureNativeRasterCanvas()).Line);
            Assert.Equal(0, completedFrames);
        }
        finally
        {
            vic.FrameCompleted -= CountFrame;
        }
    }

    /// <summary>Force an apply failure after changing the real presenter and observe transaction rollback.</summary>
    private static async Task VerifyFailedApplyRollbackAsync(NativeSnapshotRestoreTransaction transaction,
        EmulatorRuntimeSession session, Mos6569 vic, VideoRenderer.RasterCanvas sentinelCanvas, IVideoService video,
        CancellationToken cancellation)
    {
        var request = new SessionRequest(session.SessionId);
        var before = CaptureRaster(vic);
        var beforeFrame = await ReadFrameAsync(video, request, cancellation).ConfigureAwait(true);
        var starting = transaction.Begin(session);
        bool mutationReached = false;
        var failure = Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Commit(starting,
            () => new C64NativeSnapshotRollback(session.Machine).Restore, ApplyThenFail, cancellation));
        Assert.True(mutationReached);
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, failure.Code);
        Assert.Equal(starting.Generation, session.SnapshotMutationGeneration);
        var afterFrame = await ReadFrameAsync(video, request, cancellation).ConfigureAwait(true);
        AssertRollback(before, CaptureRaster(vic), beforeFrame, afterFrame);

        void ApplyThenFail()
        {
            vic.InstallNativeRasterCanvas(sentinelCanvas);
            mutationReached = true;
            throw new InvalidOperationException("Forced failure after the raster canvas and cursor were replaced.");
        }
    }

    /// <summary>Compare the original independent cursor, indexed canvas, chip draw state and displayed bytes.</summary>
    private static void AssertRollback(RasterState before, RasterState after, VideoFrameDto beforeFrame,
        VideoFrameDto afterFrame)
    {
        Assert.Equal((before.Model, before.ChipLine, before.ChipCycle, before.FrameStart, before.ScanlineCursor),
            (after.Model, after.ChipLine, after.ChipCycle, after.FrameStart, after.ScanlineCursor));
        Assert.Equal((before.CanvasLine, before.Width, before.Height, before.RowPitch),
            (after.CanvasLine, after.Width, after.Height, after.RowPitch));
        Assert.Equal(before.Scanline, after.Scanline);
        Assert.Equal(before.PaddedIndices, after.PaddedIndices);
        Assert.Equal((beforeFrame.Width, beforeFrame.Height, beforeFrame.Cycle),
            (afterFrame.Width, afterFrame.Height, afterFrame.Cycle));
        Assert.Equal(beforeFrame.Bgra, afterFrame.Bgra);
    }

    /// <summary>Compare the phase order and phase-local raster observations of the pinned native script.</summary>
    private static void AssertCanvasRestore(string profile, Boundary[] observed)
    {
        Assert.Equal<Phase>([Phase.RasterTailRead, Phase.CacheInvalidated, Phase.VicModuleReturning],
            observed.Select(boundary => boundary.Phase));

        foreach (var boundary in observed)
            AssertStockRaster(profile, boundary.Raster);

        Assert.Equal((true, 0), (observed[1].DontCache, observed[1].CachedLines));
        Assert.Equal((true, 0), (observed[2].DontCache, observed[2].CachedLines));
    }

    /// <summary>Share the independently pinned field and index assertions between stock script and managed capture.</summary>
    private static void AssertStockRaster(string profile, RasterState state)
    {
        int nativeModel = string.Equals(profile, "c64", StringComparison.Ordinal) ? 0 : 1;
        Assert.Equal((nativeModel, 311, 0, true), (state.Model, state.ChipLine, state.ChipCycle, state.FrameStart));
        Assert.Equal((0, 504), (state.CanvasLine, state.ScanlineCursor));
        Assert.Equal((384, 312, 384), (state.Width, state.Height, state.RowPitch));
        AssertBytes(state.Scanline, 520, "9AEAB81065FDF2D15383A3FB2A1C18B8713AF7AD343EF6DC62ED2C4BBCCD49C4");
        AssertBytes(state.PaddedIndices, 121344, "BC850715A984D06B657335621C020DC0375DD9DBA278956C6522321AD6A374A6");
        AssertBytes(state.VisibleIndices, 104448, "72D2B6F7B01435527DB4306678F50492D2C911B8A7F8163EC3FDFF7D8D10CF7E");
    }

    /// <summary>Assert the full byte count and content digest of one observed index buffer.</summary>
    private static void AssertBytes(byte[] bytes, int length, string sha256)
    {
        Assert.Equal(length, bytes.Length);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    /// <summary>Expand the retained fixture bytes without using any product snapshot parser.</summary>
    private static byte[] ExpandFixture(string gzipBase64, int length)
    {
        using var compressed = new MemoryStream(Convert.FromBase64String(gzipBase64));
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        var bytes = new byte[length];
        gzip.ReadExactly(bytes);
        Assert.Equal(-1, gzip.ReadByte());
        return bytes;
    }
}
