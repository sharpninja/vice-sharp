using System.Buffers.Binary;
using System.Runtime.InteropServices;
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
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-reset-cycle-flags and TEST-SNP-002.
/// Specify the two independent VIC-II flag words in stock PAL reset-window snapshots.
/// </summary>
/// <remarks>
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075.
/// viciisc/vicii.c:286-306 clears the current word at reset. The draw pipe is initialized
/// separately at viciisc/vicii-draw-cycle.c:691-710. At the first VIC clock, native code
/// uses the old current word for departing sprite PHI2, loads the next cycle's current
/// word, and draws using the old pipe before latching that new current word
/// (viciisc/vicii-cycle.c:383-411 and viciisc/vicii-draw-cycle.c:672-687).
/// Stock reload traces observe both old operands at the first call. The next word and
/// draw selection are derived from these source anchors and the pinned PAL table.
/// </remarks>
public sealed class C64NativeVicResetWindowTests
{
    private const uint RetainedDrawFlags = 0x00498500;
    private const uint NormalCycleSixFlags = 0x003866C0;
    private const uint FirstClockFlags = 0x003968C0;

    private static readonly ViceSnapshotManifest ResetWindowRules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)])]);

    private sealed record StockChunk(string Sha256, string WireHex);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Boundary(
        ulong Clock, int Model, uint Line, uint Cycle, uint CurrentFlags, uint DrawFlags);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Departure(uint Flags, int Sprite, int DataLane);

    private readonly record struct DrawInput(uint Flags, uint X, bool VisibleSlot);

    private readonly record struct FirstClose(Departure Phi2, DrawInput Draw, Boundary After);

    // Each literal contains original MAINCPU payload bytes 0..7, followed by VIC-II
    // payload byte 0, bytes 65..76, and bytes 2051..2054. The full VSFs and their
    // exact stock reader/writer commands are retained in the reset-window receipt.
    private static readonly StockChunk Warm6569 = new(
        "9A09EF9EA5111023537E099C23E7C4CAFCCCC164A533372AA2FD6C2D02F1AE6E",
        "06000000000000000006000000000000000000000000854900");

    private static readonly StockChunk Readback6569 = new(
        "4D5A4452A1E0E145EE7DCF3B9BED5B4534192D118E12B632FFDE9ECFA29129D2",
        "06000000000000000006000000000000000000000000854900");

    private static readonly StockChunk Warm8565 = new(
        "8FA0E2FE45EE1C62C7CB5B0361C9138FFB60A3B129C8A4796F682B5BE7EE9750",
        "06000000000000000106000000000000000000000000854900");

    private static readonly StockChunk Readback8565 = new(
        "642B30DD4FB2E8F7C5E101CE47629F57FE0A1F516212A762CFF91A926E45B6F3",
        "06000000000000000106000000000000000000000000854900");

    private static readonly StockChunk Cold6569 = new(
        "5BBB8B749F69C2991687C7B79280628DC3C210AF07EFB715E67A1CBCBFF78D3B",
        "06000000000000000006000000000000000000000000000000");

    /// <summary>
    /// 2026-12-16, TEST-SNP-002. Accept both warm stock captures and their independent
    /// same-clock re-dumps with the idle current word and the retained draw pipe.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-vic-reset-cycle-flags.
    /// Use case: Compare each scripted warm PAL reset capture with its same-clock re-dump.
    /// Acceptance: The idle current flag word and retained draw-pipe word are each preserved at the saved clock.
    /// </summary>
    /// <param name="model">The pinned MOS6569R3 (0) or MOS8565 (1) identifier.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Mock_warm_reset_snapshot_keeps_independent_flags_on_same_clock_readback(int model)
    {
        var (saved, redump) = model == 0 ? (Warm6569, Readback6569) : (Warm8565, Readback8565);
        var expected = new Boundary(6, model, 0, 6, 0, RetainedDrawFlags);
        Boundary loaded = DecodeStock(saved);
        Boundary readback = DecodeStock(redump);
        AssertSameClock(expected, loaded, readback);

        Reject(loaded with { CurrentFlags = NormalCycleSixFlags }, readback);
        Reject(loaded with { CurrentFlags = RetainedDrawFlags }, readback);
        Reject(loaded with { DrawFlags = 0 }, readback);
        Reject(loaded with { CurrentFlags = loaded.DrawFlags, DrawFlags = loaded.CurrentFlags }, readback);
        Reject(loaded, readback with { Clock = 7 });
        Reject(loaded, readback with { Cycle = 7 });
        Reject(loaded, readback with { Model = model ^ 1 });
        Reject(loaded, readback with { DrawFlags = NormalCycleSixFlags });

        void Reject(Boundary restored, Boundary emitted) =>
            Assert.ThrowsAny<XunitException>(() => AssertSameClock(expected, restored, emitted));
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002. Check the first departing PHI2 and draw inputs before
    /// the pipe latches the newly selected cycle. The cold capture supplies an empty-pipe control.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-vic-reset-cycle-flags.
    /// Use case: Compare the scripted first VIC-II close from warm and cold PAL reset captures.
    /// Acceptance: Current zero suppresses departing PHI2. The saved warm or cold draw word is consumed before the new cycle word is latched.
    /// </summary>
    /// <param name="model">The pinned VIC-II model identifier.</param>
    /// <param name="warm">Whether the stock source retains a pre-reset draw word.</param>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void Mock_first_reset_close_uses_zero_phi2_and_draws_before_relatching(int model, bool warm)
    {
        StockChunk saved = warm ? (model == 0 ? Warm6569 : Warm8565) : Cold6569;
        Boundary loaded = DecodeStock(saved);
        var expectedBefore = new Boundary(6, model, 0, 6, 0, warm ? RetainedDrawFlags : 0u);
        Assert.Equal(expectedBefore, loaded);

        var expected = new FirstClose(
            new Departure(0, -1, -1),
            warm ? new DrawInput(RetainedDrawFlags, 72, VisibleSlot: true) : new DrawInput(0, 0, VisibleSlot: false),
            new Boundary(7, model, 0, 7, FirstClockFlags, FirstClockFlags));
        FirstClose observed = ScriptFirstClose(loaded);
        AssertFirstClose(expected, observed);

        // Resampling either normal raster slot would clock sprite 6 in the first PHI2.
        Reject(ScriptFirstClose(loaded with { CurrentFlags = NormalCycleSixFlags }));
        Reject(ScriptFirstClose(loaded with { CurrentFlags = FirstClockFlags }));
        Reject(observed with { Phi2 = observed.Phi2 with { Flags = RetainedDrawFlags } });

        // A draw that consumes the new flags ahead of the latch ordering changes its input.
        Reject(observed with { Draw = SelectDrawInput(FirstClockFlags) });
        Reject(observed with { Draw = SelectDrawInput(warm ? 0u : RetainedDrawFlags) });
        Reject(observed with { After = observed.After with { Clock = 6 } });
        Reject(observed with { After = observed.After with { Cycle = 6 } });
        Reject(observed with { After = observed.After with { CurrentFlags = 0 } });
        Reject(observed with { After = observed.After with { DrawFlags = loaded.DrawFlags } });

        void Reject(FirstClose wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertFirstClose(expected, wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-reset-cycle-flags and TEST-SNP-002.
    /// Bind same-clock native readback, public restore, the first managed draw and rollback.
    /// Use case: Read back the pinned PAL reset captures and restore them through the public snapshot service.
    /// Acceptance: Same-clock readback preserves both flag words. The first managed clock preserves the PHI2 and draw order, including after rollback.
    /// </summary>
    /// <param name="model">The pinned VIC-II model identifier.</param>
    /// <param name="warm">Whether the stock source retains an independent pre-reset draw word.</param>
    /// <returns>The task that observes native and managed reset-window restores.</returns>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_preserves_reset_window_phi2_draw_and_rollback(int model, bool warm)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var (file, source) = (model, warm) switch
        {
            (0, true) => ("warm.vsf", Warm6569),
            (1, true) => ("warm8565.vsf", Warm8565),
            _ => ("cold.vsf", Cold6569)
        };
        string directory = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_RESET_WINDOW_DIR")
            ?? throw new InvalidOperationException("Supply the pinned stock VIC-II reset-window snapshots.");
        byte[] image = await ReadPinnedSnapshotAsync(directory, file, source, cancellation).ConfigureAwait(true);
        Boundary expected = DecodeStock(source);
        await VerifyNativeReadbackAsync(directory, image, expected, warm, cancellation).ConfigureAwait(true);
        await VerifyManagedRestoreAsync(image, expected, warm, cancellation).ConfigureAwait(true);
    }

    private static async Task VerifyNativeReadbackAsync(string directory, byte[] image, Boundary expected,
        bool warm, CancellationToken cancellation)
    {
        var factory = new ViceNativeFactory();
        var validator = new ViceVsfEnvelopeValidator();
        var reader = new C64ViceSnapshotReader(factory, validator);
        var input = reader.Prepare(image, ResetWindowRules);
        var model = expected.Model == 0 ? ViceMachineModel.C64Pal : ViceMachineModel.C64CPal;
        var stager = new NativeSnapshotStager(factory);
        byte[] redump = await stager.ReadAsync(ViceMachineKind.C64Sc, model, input.Bytes,
            native => Assert.IsAssignableFrom<IC64NativeSnapshotRuntime>(native)
                .PrepareSnapshot(input.ViciiModel, input.DriveNoneMask),
            RedumpPausedNative, cancellation).ConfigureAwait(true);
        AssertSameClock(expected, ReadBoundary(validator, image), ReadBoundary(validator, redump));

        if (warm)
        {
            var (file, stock) = expected.Model == 0
                ? ("reloaded6569.vsf", Readback6569)
                : ("reloaded8565.vsf", Readback8565);
            byte[] retained = await ReadPinnedSnapshotAsync(directory, file, stock, cancellation).ConfigureAwait(true);
            Assert.Equal(DecodeStock(stock), ReadBoundary(validator, retained));
            Assert.Equal(ReadBoundary(validator, retained), ReadBoundary(validator, redump));
        }
    }

    private static byte[] RedumpPausedNative(IViceNative native)
    {
        var directory = Directory.CreateTempSubdirectory("vice-sharp-reset-redump-");
        try
        {
            string path = Path.Combine(directory.FullName, "readback.vsf");
            Assert.Equal(0, native.WriteSnapshot(path));
            return File.ReadAllBytes(path);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static Boundary ReadBoundary(ViceVsfEnvelopeValidator validator, byte[] bytes)
    {
        var envelope = validator.Validate(bytes, ViceMachineKind.C64Sc, ResetWindowRules);
        var cpu = Assert.Single(envelope.Modules, entry => string.Equals(entry.Name, "MAINCPU", StringComparison.Ordinal));
        var vic = Assert.Single(envelope.Modules, entry => string.Equals(entry.Name, "VIC-II", StringComparison.Ordinal));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var payload = bytes.AsSpan(vic.Offset + header, vic.Length - header);
        return new Boundary(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(cpu.Offset + header)), payload[0],
            BinaryPrimitives.ReadUInt32LittleEndian(payload[73..]), BinaryPrimitives.ReadUInt32LittleEndian(payload[65..]),
            BinaryPrimitives.ReadUInt32LittleEndian(payload[69..]), BinaryPrimitives.ReadUInt32LittleEndian(payload[2051..]));
    }

    private static async Task<byte[]> ReadPinnedSnapshotAsync(string directory, string file, StockChunk expected,
        CancellationToken cancellation)
    {
        string path = Path.Combine(directory, file + ".evidence");
        if (!File.Exists(path))
            path = Path.Combine(directory, file);
        byte[] image = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
        Assert.Equal(expected.Sha256, Convert.ToHexString(SHA256.HashData(image)));
        return image;
    }

    private static async Task VerifyManagedRestoreAsync(byte[] image, Boundary expected, bool warm,
        CancellationToken cancellation)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: expected.Model == 0 ? "c64" : "c64c");
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-reset-window", board.Architecture, board);
        registry.Add(session);
        var snapshots = new SnapshotServiceHost(registry);
        var result = await snapshots.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, image)), cancellation).ConfigureAwait(true);
        Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
        AssertManagedPreClock(expected, clock, vic);
        Assert.Equal(warm ? 0x003400FFu : 0u, vic.CaptureSprites()[6].Data);
        Assert.Equal(warm ? (byte)0xFF : (byte)0, vic.LastBusPhi2);
        Assert.False(vic.IsSpriteDmaActive(6));

        // These test-side inputs make a wrong PHI2 lane or draw slot observable
        // without changing the restored clock, saved bus value or pending raw flags.
        SeedDrawWitness(vic, warm ? 79 : 7);
        byte highLane = warm ? (byte)0x34 : (byte)0x12;
        vic.MergeSpriteData(6, sAccessIndex: 0, highLane);
        vic.MergeSpriteData(6, sAccessIndex: 2, 0x56);
        var rollback = new C64NativeSnapshotRollback(board);
        VerifyManagedCloses(clock, vic, highLane);
        rollback.Restore();
        AssertManagedPreClock(expected, clock, vic);
        Assert.Equal((byte)3, vic.CaptureRendering().Draw.SpritePendingBits);
        VerifyManagedCloses(clock, vic, highLane);
    }

    private static void SeedDrawWitness(Mos6569 vic, int firstTriggerX)
    {
        var draw = vic.CaptureRendering().Draw;
        var sprites = vic.CaptureSprites();
        draw.SpritePendingBits = 3;
        draw.SpriteActiveBits = 0;
        draw.SpriteHaltBits = 0;
        draw.SpriteXPipe[0] = firstTriggerX;
        draw.SpriteXPipe[1] = 463;
        draw.SbufReg[0] = 0x00FFFFFF;
        draw.SbufReg[1] = 0x00FFFFFF;
        sprites[0].X = (ushort)firstTriggerX;
        sprites[1].X = 463;
        vic.InjectSprites(sprites);
        vic.PixelSequencer.InjectSpriteDraw(draw);
    }

    private static void AssertManagedPreClock(Boundary expected, SystemClock clock, Mos6569 vic)
    {
        var chip = vic.CaptureSnapshotState();
        var raster = vic.CaptureRendering();
        Assert.Equal((expected.Clock, expected.Model, expected.Line, expected.Cycle, -1, expected.DrawFlags),
            ((ulong)clock.TotalCycles, vic is Mos8565 ? 1 : 0, (uint)chip.RasterLine, (uint)chip.InLineCycle,
                raster.RasterXPipe, raster.ResetDrawCycleFlags));
    }

    private static void VerifyManagedCloses(SystemClock clock, Mos6569 vic, byte highLane)
    {
        // The first PHI1 may update the middle sprite byte. Only a spurious departing
        // DMA0 or early DMA2 can overwrite one of the outer lanes on this close.
        uint expectedOuterLanes = ((uint)highLane << 16) | 0x56u;
        Assert.Equal(expectedOuterLanes, vic.CaptureSprites()[6].Data & 0xFF00FFu);
        clock.Step();
        Assert.Equal(expectedOuterLanes, vic.CaptureSprites()[6].Data & 0xFF00FFu);
        var raster = vic.CaptureRendering();
        var chip = vic.CaptureSnapshotState();
        Assert.Equal(0u, raster.ResetDrawCycleFlags);
        Assert.Equal((7L, (ushort)0, (byte)7, 7, (byte)1),
            (clock.TotalCycles, chip.RasterLine, chip.InLineCycle, raster.RasterXPipe, raster.Draw.SpriteActiveBits));

        // The second draw uses slot 7 (X=456); its pixel-seven trigger is the decoy.
        // Normal departing slot-7 DMA2 also resumes and takes the now-idle PHI2 byte.
        clock.Step();
        Assert.Equal(8L, clock.TotalCycles);
        Assert.Equal((byte)0xFF, (byte)(vic.CaptureSprites()[6].Data & 0xFF));
        Assert.Equal(2, vic.CaptureRendering().Draw.SpriteActiveBits & 2);
    }

    // These assertions also serve the later binding. Verify the full input VSF hashes before
    // comparing native readback and the managed load. Observe the first close in execution order.
    private static void AssertSameClock(Boundary expected, Boundary loaded, Boundary readback)
    {
        Assert.Equal(expected, loaded);
        Assert.Equal(expected, readback);
    }

    private static void AssertFirstClose(FirstClose expected, FirstClose actual)
    {
        Assert.Equal(expected.Phi2, actual.Phi2);
        Assert.Equal(expected.Draw, actual.Draw);
        Assert.Equal(expected.After, actual.After);
    }

    private static Boundary DecodeStock(StockChunk fixture)
    {
        ReadOnlySpan<byte> wire = Convert.FromHexString(fixture.WireHex);
        Assert.True(wire.Length == 25, $"Unexpected VIC-II reset-window projection for {fixture.Sha256}.");
        return new Boundary(BinaryPrimitives.ReadUInt64LittleEndian(wire), wire[8],
            BinaryPrimitives.ReadUInt32LittleEndian(wire[17..]),
            BinaryPrimitives.ReadUInt32LittleEndian(wire[9..]),
            BinaryPrimitives.ReadUInt32LittleEndian(wire[13..]),
            BinaryPrimitives.ReadUInt32LittleEndian(wire[21..]));
    }

    private static FirstClose ScriptFirstClose(Boundary saved)
    {
        Departure phi2 = SelectDeparture(saved.CurrentFlags);
        uint nextCycle = (saved.Cycle + 1) % 63;
        // The only transition in this witness is PAL zero-based 6 to 7. The packed word
        // below comes from the pinned Phi1(8)/Phi2(8) row in the independently reconstructed table.
        uint nextFlags = nextCycle == 7
            ? 0x003968C0u
            : throw new ArgumentOutOfRangeException(nameof(saved));

        DrawInput draw = SelectDrawInput(saved.DrawFlags);
        return new FirstClose(phi2, draw,
            new Boundary(saved.Clock + 1, saved.Model, saved.Line, nextCycle, nextFlags, nextFlags));
    }

    // viciisc/vicii-chip-model.h:74-108 and viciisc/vicii-fetch.c:309-322.
    private static Departure SelectDeparture(uint flags)
    {
        int sprite = (int)((flags >> 12) & 7);
        return (flags & 0xE00) switch
        {
            0x600 => new Departure(flags, sprite, 0),
            0x800 => new Departure(flags, sprite, 2),
            _ => new Departure(flags, -1, -1)
        };
    }

    private static DrawInput SelectDrawInput(uint flags) =>
        new(flags, ((flags >> 16) & 0x3F) * 8, (flags & 0x00400000) != 0);
}
