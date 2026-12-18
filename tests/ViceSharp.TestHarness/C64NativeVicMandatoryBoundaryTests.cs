using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TEST-SNP-002/ac-01. Specify the mandatory stock PAL VIC-II register, memory,
/// fetch, bus and IRQ state observable after installation and before the next clock.
/// </summary>
/// <remarks>
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075.
/// viciisc/vicii-snapshot.c:83-133 writes these VIC-II v1.3 fields, 201-256 restores them,
/// and 282-286 restores the VIC-owned interrupt level. viciisc/vicii-mem.c:742-745 exposes
/// the separate IRQ status with read-high bits 4-6 set. The managed chip stores that status
/// in slot $19 after copying the original register bank (Mos6569.State.cs:215-225).
/// Covered elsewhere are canvas, draw/scanline, sprite continuation, late-scroll,
/// collision and light-pen resume behavior. No selected stock row has bad_line set.
/// </remarks>
public sealed class C64NativeVicMandatoryBoundaryTests
{
    private const int BankLength = 64;
    private const int IrqSlot = 0x19;
    private const int MatrixLength = 40;
    private const int ColorRamLength = 1024;
    private const int SavedClockLength = 8;
    private const int VicPrefixLength = 1785;

    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    private readonly record struct Fetch(
        int Line, int Cycle, bool AllowBadLines, bool BadLine, bool Idle, int VideoCounter,
        int VideoCounterBase, int RowCounter, int MatrixIndex, byte Refresh, int Prefetch,
        byte SpriteDma, int SpriteDisplay, byte Phi1, byte Phi2);

    private readonly record struct Irq(
        int Compare, bool Triggered, byte Status, byte PeekD019,
        bool ChipHeld, bool BoardSourceAsserted, bool AssertPending);

    private sealed record Boundary(
        ulong Clock, int Model, byte[] InstalledBank, byte[] Matrix, byte[] Color, byte[] ColorRam,
        Fetch Fetch, Irq Irq);

    private sealed record Fixture(
        string SnapshotSha256, string WireGzip, ulong Clock, int Model, string RawBankHash,
        string InstalledBankHash, string MatrixHash, string ColorHash, string ColorRamHash,
        Fetch Fetch, Irq Irq);

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Accept pinned stock state at the pre-clock boundary
    /// and reject independently damaged readouts at the same boundary.
    /// TR-LOCKSTEP-VSF-001/ac-04.
    /// Use case: Compare scripted VIC-II state at the pinned PAL pre-clock boundary.
    /// Acceptance: The stock register bank, memory, fetch, and IRQ observations pass. Independent corruption at the boundary fails.
    /// </summary>
    [Theory]
    [InlineData("DrawBottom")]
    [InlineData("CollisionBus")]
    [InlineData("LatchedIrq")]
    [InlineData("SpriteFetch")]
    [InlineData("Ready")]
    public void Mock_pre_clock_vic_restore_matches_stock_mandatory_state(string stockRow)
    {
        Fixture fixture = StockFixture(stockRow);
        byte[] bytes = ExpandWire(fixture);
        byte[] rawBank = bytes.AsSpan(SavedClockLength + 1, BankLength).ToArray();
        AssertRawBank(fixture, rawBank);
        Assert.ThrowsAny<XunitException>(() => AssertRawBank(fixture, FlipLastByte(rawBank)));

        Boundary correct = ScriptRestore(bytes, rawBank);
        AssertBoundary(fixture, correct);

        Reject(correct with { Clock = correct.Clock + 1 });
        Reject(correct with { Model = correct.Model ^ 1 });
        Reject(correct with { InstalledBank = correct.InstalledBank[..^1] });
        Reject(correct with { InstalledBank = FlipLastByte(correct.InstalledBank) });
        Reject(correct with { InstalledBank = rawBank });
        byte[] bankWithGuestReadBits = (byte[])correct.InstalledBank.Clone();
        bankWithGuestReadBits[IrqSlot] = correct.Irq.PeekD019;
        Reject(correct with { InstalledBank = bankWithGuestReadBits });

        Reject(correct with { Matrix = correct.Matrix[..^1] });
        Reject(correct with { Matrix = FlipLastByte(correct.Matrix) });
        Reject(correct with { Color = FlipLastByte(correct.Color) });
        Reject(correct with { Color = correct.Color[..^1] });
        Reject(correct with { ColorRam = new byte[ColorRamLength] });
        Reject(correct with { ColorRam = correct.ColorRam[..^1] });
        Reject(correct with { ColorRam = FlipLastByte(correct.ColorRam) });
        if (!string.Equals(fixture.MatrixHash, fixture.ColorHash, StringComparison.Ordinal))
            Reject(correct with { Matrix = correct.Color, Color = correct.Matrix });

        AssertCorruptPipelineRejected(fixture, correct, rawBank[IrqSlot]);

        void Reject(Boundary candidate) =>
            Assert.ThrowsAny<XunitException>(() => AssertBoundary(fixture, candidate));
    }

    private static void AssertCorruptPipelineRejected(Fixture fixture, Boundary correct, byte rawD019)
    {
        Fetch fetch = correct.Fetch;
        Fetch[] alteredFetch =
        [
            fetch with { Line = fetch.Line ^ 1 },
            fetch with { Cycle = fetch.Cycle ^ 1 },
            fetch with { AllowBadLines = !fetch.AllowBadLines },
            fetch with { BadLine = !fetch.BadLine },
            fetch with { Idle = !fetch.Idle },
            fetch with { VideoCounter = fetch.VideoCounter ^ 1 },
            fetch with { VideoCounterBase = fetch.VideoCounterBase ^ 1 },
            fetch with { RowCounter = fetch.RowCounter ^ 1 },
            fetch with { MatrixIndex = fetch.MatrixIndex ^ 1 },
            fetch with { Refresh = (byte)(fetch.Refresh ^ 1) },
            fetch with { Prefetch = fetch.Prefetch ^ 1 },
            fetch with { SpriteDma = (byte)(fetch.SpriteDma ^ 1) },
            fetch with { SpriteDisplay = fetch.SpriteDisplay ^ 1 },
            fetch with { Phi1 = (byte)(fetch.Phi1 ^ 1) },
            fetch with { Phi2 = (byte)(fetch.Phi2 ^ 1) }
        ];
        foreach (Fetch staleFetch in alteredFetch)
            Reject(correct with { Fetch = staleFetch });

        Irq irq = correct.Irq;
        Reject(correct with { Irq = irq with { Compare = irq.Compare ^ 0x100 } });
        Reject(correct with { Irq = irq with { Triggered = !irq.Triggered } });
        Reject(correct with { Irq = irq with { Status = rawD019 } });
        Reject(correct with { Irq = irq with { PeekD019 = irq.Status } });
        Reject(correct with { Irq = irq with { ChipHeld = !irq.ChipHeld } });
        Reject(correct with { Irq = irq with { BoardSourceAsserted = !irq.BoardSourceAsserted } });
        Reject(correct with { Irq = irq with { AssertPending = true } });

        void Reject(Boundary candidate) =>
            Assert.ThrowsAny<XunitException>(() => AssertBoundary(fixture, candidate));
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Bind the pinned observations to the paused native
    /// export and to the synchronous managed VIC-II completion before another guest clock.
    /// TR-LOCKSTEP-VSF-001/ac-04.
    /// Use case: Restore the hash-pinned PAL fixture through the paused native export and managed apply.
    /// Acceptance: Native export and synchronous managed completion match their pinned VIC-II observations before another guest clock.
    /// </summary>
    /// <param name="stockRow">The identity of the existing hash-pinned PAL observation.</param>
    /// <returns>The task that loads the snapshot and checks both boundaries.</returns>
    [Theory]
    [InlineData("DrawBottom")]
    [InlineData("CollisionBus")]
    [InlineData("LatchedIrq")]
    [InlineData("SpriteFetch")]
    [InlineData("Ready")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_bridge_installs_stock_mandatory_vic_state_before_next_clock(string stockRow)
    {
        Fixture fixture = StockFixture(stockRow);
        var cancellation = TestContext.Current.CancellationToken;
        byte[] bytes = await File.ReadAllBytesAsync(StockPath(stockRow), cancellation).ConfigureAwait(true);
        Assert.Equal(fixture.SnapshotSha256, Convert.ToHexString(SHA256.HashData(bytes)));

        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes, Rules);
        Assert.Equal(fixture.Model, (int)input.ViciiModel);
        var model = fixture.Model == 0 ? ViceMachineModel.C64Pal : ViceMachineModel.C64CPal;
        var native = await reader.ReadReadyAsync(input, model, cancellation).ConfigureAwait(true);
        AssertNativeExport(fixture, native);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: fixture.Model == 0 ? "c64" : "c64c");
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var memory = Assert.IsAssignableFrom<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var line = Assert.IsType<InterruptLine>(Assert.Single(vic.ConnectedLines));
        int observed = 0;
        C64ViceSnapshotStateBridge.Apply(board, native, preserveDestinationPowerContext: true, onModuleApplied: stage =>
        {
            if (string.Equals(stage, "VIC-II", StringComparison.Ordinal))
            {
                observed++;
                AssertBoundary(fixture, CaptureManaged(board.Clock.TotalCycles, vic, memory, line));
            }
        });
        Assert.Equal(1, observed);
        AssertBoundary(fixture, CaptureManaged(board.Clock.TotalCycles, vic, memory, line));
    }

    private static string StockPath(string stockRow) => stockRow switch
    {
        "DrawBottom" => Path.Combine(RequiredPath("VICESHARP_C64_VIC_DRAW_VSF_DIR"), "c64-bottom", "step-22.vsf"),
        "CollisionBus" => Path.Combine(RequiredPath("VICESHARP_C64_VIC_COLLISION_VSF_DIR"), "c64c-sprite-clear-armed", "before.vsf"),
        "LatchedIrq" => Path.Combine(RequiredPath("VICESHARP_C64_LIGHT_PEN_VSF_DIR"), "c64-latched", "before.vsf"),
        "SpriteFetch" => Path.Combine(RequiredPath("VICESHARP_C64_VIC_SPRITE_VSF_DIR"), "c64c-sprite0-shifting", "step-18.vsf"),
        "Ready" => RequiredPath("VICESHARP_C64_MOS6569_READY_VSF"),
        _ => throw new ArgumentOutOfRangeException(nameof(stockRow))
    };

    private static string RequiredPath(string variable) =>
        Environment.GetEnvironmentVariable(variable)
        ?? throw new InvalidOperationException($"Set {variable} to the pinned stock PAL snapshot input.");

    private static void AssertNativeExport(Fixture fixture, C64ViceSnapshotStateBridge.State exported)
    {
        Assert.Equal(fixture.Clock, exported.Port.Clk);
        AssertRawBank(fixture, exported.VicRegisters.ToArray());
        var devices = Assert.IsType<C64NativeSnapshotDevices>(exported.Continuation);
        var video = devices.Video;
        var fetch = new Fetch(
            video.RasterLine, video.RasterCycle, video.AllowBadLines, video.BadLine, video.Idle,
            video.VideoCounter, video.VideoCounterBase, video.RowCounter, video.MatrixIndex, video.RefreshCounter,
            video.PrefetchCycles, video.SpriteDma, video.SpriteDisplay, video.LastPhi1, video.LastPhi2);
        AssertFetchAndMemory(fixture, fetch, video.VideoBuffer.ToArray(), video.ColorBuffer.ToArray(), devices.ColorRam.ToArray());

        // The detached native IRQ export carries the three serialized fields. Its status bit 7 is
        // the native reader's source-restoration input. The managed chip and wiring are read below.
        var irq = Assert.IsType<C64NativeRasterIrq>(video.RasterIrq);
        Assert.Equal((fixture.Irq.Compare, fixture.Irq.Triggered, fixture.Irq.Status),
            ((int)irq.CompareLine, irq.Triggered, irq.Status));
    }

    private static Boundary CaptureManaged(long clock, Mos6569 vic, C64MemoryMap memory, InterruptLine line)
    {
        var chip = vic.CaptureSnapshotState();
        var rendering = vic.CaptureRendering();
        var events = vic.CaptureEventLatches();
        var compare = vic.CaptureRasterCompare();
        var irq = vic.CaptureIrqPipeline();
        var fetch = new Fetch(
            chip.RasterLine, chip.InLineCycle, chip.AllowBadLines, rendering.BadLine, chip.IdleState,
            chip.VideoCounter, chip.VideoCounterBase, chip.RowCounter, chip.VideoMatrixLineIndex, chip.RefreshCounter,
            rendering.PrefetchCycles, chip.SpriteDmaActiveMask, rendering.SpriteDisplay, events.LastReadPhi1, events.LastBusPhi2);
        var irqState = new Irq(compare.Line, compare.Triggered, chip.Registers[IrqSlot], vic.Peek(0xD019),
            irq.LineHeld, line.CaptureSources().Contains(vic.SourceId.Value), irq.AssertPending);

        byte[] colorRam = new byte[ColorRamLength];
        for (int i = 0; i < colorRam.Length; i++)
            colorRam[i] = memory.ReadVideoMemory((ushort)(0xD800 + i));

        return new Boundary((ulong)clock, vic is Mos8565 ? 1 : 0, chip.Registers,
            rendering.Video, rendering.Color, colorRam, fetch, irqState);
    }

    private static void AssertRawBank(Fixture fixture, byte[] rawBank) =>
        AssertBytes(BankLength, fixture.RawBankHash, rawBank);

    // Reuse this comparator for the live VIC-II restore callback and immediate post-restore readout.
    private static void AssertBoundary(Fixture fixture, Boundary actual)
    {
        Assert.Equal(fixture.Clock, actual.Clock);
        Assert.Equal(fixture.Model, actual.Model);
        AssertBytes(BankLength, fixture.InstalledBankHash, actual.InstalledBank);
        AssertFetchAndMemory(fixture, actual.Fetch, actual.Matrix, actual.Color, actual.ColorRam);
        Assert.Equal(fixture.Irq, actual.Irq);
    }

    private static void AssertFetchAndMemory(Fixture fixture, Fetch fetch, byte[] matrix, byte[] color, byte[] colorRam)
    {
        AssertBytes(MatrixLength, fixture.MatrixHash, matrix);
        AssertBytes(MatrixLength, fixture.ColorHash, color);
        AssertBytes(ColorRamLength, fixture.ColorRamHash, colorRam);
        Assert.Equal(fixture.Fetch, fetch);
    }

    private static Boundary ScriptRestore(byte[] wire, byte[] rawBank)
    {
        ReadOnlySpan<byte> vic = wire.AsSpan(SavedClockLength);
        byte status = vic[78];
        bool irqSourceAsserted = (status & 0x80) != 0;
        byte[] installedBank = (byte[])rawBank.Clone();
        installedBank[IrqSlot] = status;
        var fetch = new Fetch(
            Word(vic, 73), Word(vic, 65), vic[693] != 0, Word(vic, 717) != 0, Word(vic, 697) != 0,
            Word(vic, 705), Word(vic, 701), Word(vic, 709), Word(vic, 713), vic[760], Word(vic, 744),
            vic[752], Word(vic, 748), vic[755], vic[756]);
        var irq = new Irq(
            Word(vic, 79), vic[83] != 0, status, (byte)(status | 0x70),
            ChipHeld: irqSourceAsserted, BoardSourceAsserted: irqSourceAsserted, AssertPending: false);
        return new Boundary(
            BinaryPrimitives.ReadUInt64LittleEndian(wire), vic[0], installedBank,
            vic.Slice(84, MatrixLength).ToArray(), vic.Slice(124, MatrixLength).ToArray(),
            vic.Slice(761, ColorRamLength).ToArray(), fetch, irq);
    }

    private static int Word(ReadOnlySpan<byte> wire, int offset) =>
        BinaryPrimitives.ReadInt32LittleEndian(wire[offset..]);

    private static void AssertBytes(int length, string expectedHash, byte[] actual)
    {
        Assert.Equal(length, actual.Length);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(actual)));
    }

    private static byte[] FlipLastByte(byte[] source)
    {
        byte[] changed = (byte[])source.Clone();
        changed[^1] ^= 1;
        return changed;
    }

    private static byte[] ExpandWire(Fixture fixture)
    {
        using var compressed = new MemoryStream(Convert.FromBase64String(fixture.WireGzip));
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        byte[] bytes = new byte[SavedClockLength + VicPrefixLength];
        gzip.ReadExactly(bytes);
        Assert.True(gzip.ReadByte() == -1, fixture.SnapshotSha256);
        return bytes;
    }

    // Each gzip member holds the MAINCPU clock followed by VIC-II payload bytes 0..1784
    // extracted from the indicated whole-VSF SHA-256. Expected hashes and scalars were
    // captured separately from the stock files. The installed bank hash replaces only
    // raw index $19, using serialized status at VIC-II offset 78. Native raw index $19
    // is zero in all five rows and the saved status is nonzero.
    private static Fixture StockFixture(string stockRow) => stockRow switch
    {
        "DrawBottom" => DrawBottomFixture(),
        "CollisionBus" => CollisionBusFixture(),
        "LatchedIrq" => LatchedIrqFixture(),
        "SpriteFetch" => SpriteFetchFixture(),
        "Ready" => ReadyFixture(),
        _ => throw new ArgumentOutOfRangeException(nameof(stockRow))
    };

    // native-c64-vic-draw-stock-r4/c64-bottom/step-22.vsf
    private static Fixture DrawBottomFixture() => new(
            "3C8A5DB899FAE87E447382211DB656D2872F902498EC1BD76564F3A0EB4E1DB3",
            """
            H4sIAAAAAAACA+2VwQ3CMAxFTX5aV0pEOFJ1AcQCnFiCHdmBC/swAwfKT2kQFNqKEwj12f6OoziHyFKO
            W+mhilLIsi1zyCAbxkzWu7M0ixs1ec6X+rXVhEIlWFoWMBdnnQmimdcO+wPvzX8EAwO6CQhAI8NYWpR0
            vluP9QstioMD3aX+VI/1Z7QoHh50r1DQ9Vv50/fuDs3jOJ5YLJiVsXo7nXVLZe87kDiKpU5MTPw9fZ/M
            Fd4mHyUBBwAA
            """,
            15805UL, 0,
            "B61094901185A1583844B91BEEDC92AF2E8F41D814F1FB2FE78A53659F46F903",
            "032B05F85C7E217E55A2D5E089F6AF59D97303A91849FB79A801ED47F44F6CE6",
            "691849A9608A6876AD2F0E4F03307D778DA9613B30F1C4173ABAE97BD85122E6",
            "C57D1929500FE04EED0664FC296A33761C196013B5F1F2A1DEBC779D31CEB04B",
            "E82E719950A394E3471B8B486C990EDD85F5538C82614C031E4056873DEEFAAB",
            new Fetch(250, 55, false, false, false, 16, 1000, 7, 40, 0x19, 4, 0x00, 0x00, 0x00, 0xFF),
            new Irq(0, false, 0x01, 0x71, ChipHeld: false, BoardSourceAsserted: false, AssertPending: false));

    // native-c64-vic-collision-stock-r2/c64c-sprite-clear-armed/before.vsf
    private static Fixture CollisionBusFixture() => new(
            "562AA842849E5EE5574E9CA7D138358F1FC599F5016EA449B7C128055463BD87",
            """
            H4sIAAAAAAACA81UO44VQQy0u92/6Y8DEqSVSElJkPYEnOPdgTOQExJyLw7zKHt6QDyEFhFRq+l9Hvlb
            rp6Pb8nBz7fn2+cb/cSTHZVeuxELvYBXdnz6QF/t/4vevyAXnjRISWvmzCk2/C6SZBUNWlUiaVTR+xf6
            f5A3ygZvzI3Lb2xctm482nXjynvle7TTRtxoG3/Kf/UnG1f8Za+Ny++KDxuP/V32FX/18Vj/ev/o/9jf
            v8IKcixv7Pe7QPQeT6Lz+R33jSf58YbuluKbKHfqUWuH/FIcrHw0pUkLIsQjixv0rKFDpHgvE56FSl2s
            5iE4RfMKboXeNCOTdIsNZSjB6pZv8mE1YPc8KNeVSigZdaKGCRtS58lTEMcFuZtFhoJI5Ie92ozKqylG
            0LaoSw+4IIyTGx5cFEbdjD7YqmRYiwYqmD05ifWvmM2yK97j0kXsg4sUn9VODbFqxXwWj78myEurgqGT
            E1E557Y+wYqsBLsUijnFFHzCga6LZYONC914gZPp+QuvmXGpD5l5hkiCHMM71KWch7pPDx1VNdWsFRN7
            12C9uh8P7wCMga+FbsEFhcOY6uZl3oyTsRPstlh/NS37lNiHRaWNGZyl2BGY6NwO3kRwii37Ts0+ZkLG
            Y1pl6WIsrr/9WEGgxlupGRVLsBro2Xeqp3YENVMzb8uWnGcuWUMKq0JnfSbfIy2wUmzftsEQJVfP00xv
            DTtZqQ3E2MTku8HkPbNPZmxaZSixeR2ZA90MVxZPXENMiO4O1Ghp2X6cmygVedQ8U5do3WFGcB+MKeQM
            7BMdXEVHilAkZj4E2rLpwJzPEybiDrbbYrdqmYZGt21W1/Lhmjz7bL0dScPKvo+qbfq+XGfJVRdsQkTU
            5r+cgbhMp6hV4qmNedXx/jTO6pHBVO3qTRrP24OYNL4DaLEzswEHAAA=
            """,
            10099UL, 1,
            "B9454A5C73E97BDECB5FE3C6B60091DECF215E01CC5DFC3DC85C8AF65F27301A",
            "21DE569D03260F30382495F9B0C646E6E66A4A50284498EDDAD260E43C5DC891",
            "2C34CE1DF23B838C5ABF2A7F6437CCA3D3067ED509FF25F11DF6B11B582B51EB",
            "A55C92BA3B30FF8FA12212CAA780DA65693277B997FAF90097A3EC805C5974F2",
            "7B9A80820F75CC6E59A6F2A2751E161D81791409962E85DF7039A1166DAEF3B0",
            new Fetch(160, 19, true, false, false, 565, 560, 5, 5, 0xDB, 4, 0x00, 0x00, 0xFF, 0x03),
            new Irq(0, false, 0x07, 0x77, ChipHeld: false, BoardSourceAsserted: false, AssertPending: false));

    // native-c64-lightpen-stock-r1/c64-latched/before.vsf
    private static Fixture LatchedIrqFixture() => new(
            "B2417C56BD180B8B652846132201A50C7493BE88638375E680DCC714E8CE9533",
            """
            H4sIAAAAAAACA+1TTXJWQQgEhplhfjlCTpC9x/Ek7qzyzi604alluYmLrCwn+SbhfdB0N7xXevMY/c15
            jevzxyf4EhfTe58P7w/5//wj5+WPv8yffvv2249D+usJfpn5qzovWsVtkVstm53ncDp0yeOjlwd1cll8
            8OToQWanbpc9MhS3eruSkazhDUi6olb6dkK0Au/wjB6IV9vU7NYuvaFPcTmIXZwPH0Udd2CPqJSOSuAj
            vuMU5zscEnxcWrrkdrAXMMTHDVm6GnhwdGmILm10iPhw1eDv0BbojueHdlFHN+2pNW6XYm7QF/X4GQpc
            ugaHHk/U9dEdPOGK3oq4dyqtliqpcIN1DzTE3HjwhScn8Tvf08Rt6mlHCikwdjL069y2Z86Sha5erblB
            cbKG65Z5vJMBHINfF2zhBckMp1ZkRTbjZswEs+3Bz+qFvzZCoY59JF0qC4WVnungSYGnmHLONOJ5KhDn
            ic66NFy8rSNjB441aKslMLtWxSzQwbUAJzwq4ZJ1a+jYJXqAc87Un91R9KwjsgOtps/cm0uVa9izdWrO
            kS5c6THvmKAUbZY4I/ZtYCa3jo2aUEw5GyhfjVNZuBmdsYkj++jZYLNzs/g4hWdgN9Fj1BvzSW+KGnA8
            MuvSEuygEd5LOAVM4VQ02dR3LdhIaJ6K3Qp1cC71yEHd5Hhb4q26sUN7xTQtd3nmTj48xxqzutyW8zAf
            J+eVe1Zz6yQUosJG/pcOlBt7il69PLtxfvZJfl6OZaXEVuf2Vi/P24Oaur8DOI30EgEHAAA=
            """,
            45UL, 0,
            "D131B7F26B81998EC103602D4519D8CE666AB16B28DFC0BE3AC8905F89F5FCD8",
            "34D5825843C7E257F059816F642EE32280CDD84DF822DE27BEB909DA0C6689F0",
            "2C34CE1DF23B838C5ABF2A7F6437CCA3D3067ED509FF25F11DF6B11B582B51EB",
            "2C34CE1DF23B838C5ABF2A7F6437CCA3D3067ED509FF25F11DF6B11B582B51EB",
            "7B9A80820F75CC6E59A6F2A2751E161D81791409962E85DF7039A1166DAEF3B0",
            new Fetch(0, 45, false, false, false, 31, 0, 0, 31, 0xFB, 4, 0x00, 0x00, 0x00, 0xFF),
            new Irq(0, true, 0x88, 0xF8, ChipHeld: true, BoardSourceAsserted: true, AssertPending: false));

    // native-c64-vic-sprite-dma-stock-r2/c64c-sprite0-shifting/step-18.vsf
    private static Fixture SpriteFetchFixture() => new(
            "ABDC1FB301BB698DCB94D8051E9D0317787D9EF8CF9872145602373FA33F2C3B",
            """
            H4sIAAAAAAACA+1TS44VMQyMHSdxPo43gDgCSKw5C8vhhtxwKPu9WSJWs0Aio/Q8t+yyq1z98XPJQ99e
            4t+Pl/I8tPGYSh/wU7X89XyPGvnKP7O4vMv59U64/8+/d+qbT3G/PO/4Y/br8+wom3Ff8ZKIPonD6bu6
            7uLa6iGnNb1YucXjyqUJYOdNhjcmhsxRhl7yyBA8xfvljHhP70CSHbU8jhdEO/CMVvRAvPspXW8bPDr6
            VGdD7OxkZII6GsCeUckDlcBHfKdVpztdSvF5y5bNd2B6xoS4rsiS3TEHRZeO6JaDDhEbNYn5HdwC3fHe
            yqni6CYjucbTuaor+EU9/qYAt1yFQg9NxOXBO+aEKnIb4jFK7a02ToYHU49AQ0ydJl1oYok/6Fpn1yXW
            jWsRYJyc0K9TP545mze6etPuCsY5NVTXzKOTE0Ax6HUxLbQovEKpHVmRTXgSdoLdjphP24W+OoOhzGOc
            KtWNwlYe28GbCk2x5dxpxMsaEJdFZ9kSKt4+kHECRzu4tRqYQ5pgF+jgUoETGtVQSYd2dBwcPTBz7tQf
            3hH0bDOyA62lzjS6c+Or8Nm2lnssF6qM2HdskKt0TZwZfpvYyW3zoCYYl9wNmO9OySzUjM5w4sw+YgfT
            nHQWmZfQDNMt9Jjtxn5SmyoKHI/MtqXGdOAI7TmUAiZTMlqk4qdVOBKcl8BbwQ7KJR821C2KryW+qhse
            Oju2qenllZ58zDn3XM359tyH+rTcV/qspes4GKJCZ/5KBeoNn6LXqA9v2FufnM+raVZyuDrd27w+vh7U
            tPMbczbYlwEHAAA=
            """,
            6165UL, 1,
            "6695AA113B6A5B277556AB3BD2C8B44405E8037EA5D9E8673455368163033E9D",
            "657F3F4FB630F026133489210FD205EC2EF8AB85AC2C70F6764A9B7B3171ECE1",
            "2C34CE1DF23B838C5ABF2A7F6437CCA3D3067ED509FF25F11DF6B11B582B51EB",
            "2C34CE1DF23B838C5ABF2A7F6437CCA3D3067ED509FF25F11DF6B11B582B51EB",
            "7B9A80820F75CC6E59A6F2A2751E161D81791409962E85DF7039A1166DAEF3B0",
            new Fetch(97, 54, false, false, true, 40, 40, 7, 0, 0x16, 3, 0x09, 0x09, 0x00, 0xFF),
            new Irq(0, false, 0x01, 0x71, ChipHeld: false, BoardSourceAsserted: false, AssertPending: false));

    // native-c64-mos6569-ready-r1/ready-c64-mos6569.vsf
    private static Fixture ReadyFixture() => new(
            "04FA9D86827B91CA9C9156CB696B8054B975C8FCA65C5A6895BDB4A6214E0E28",
            """
            H4sIAAAAAAACA9PaqMCAHcw2BxIcDCJQLh8bIxMzCwOIYGVj58FQzgTEBm4mEA6jOSOQVCAS8BEJGARA
            7hgFIxKgpzdmKM2IJMbOgAv8h4LZLHARvv//GRkZ/4+G7CgYBcMfMPFzsDPwswAhKz8zHwM3CzcTPwM7
            Kw8AAZkcOwEHAAA=
            """,
            2142506UL, 0,
            "9EDEA2AAB427C76702CA9708907456A0147E7CE311633010D8D5D80FB97F4296",
            "8D0156BFE218CD2717C79716363B4A2130B5987C30F408434735BB130DBA433F",
            "7EA876D646AE9AC0DC26B5DADE35C8CA70498AAEF0464DB2247D0AFBE823D62D",
            "9B9C4AC554078716A5E6A7BC3B1C82726F4987785B6AD7FF02464BA369B230B1",
            "3A408B31A2F01D5EFDDAC0085CE2FD76DB5116CDE7119664133E35FB6E5683FB",
            new Fetch(0, 2, false, false, true, 0, 0, 7, 0, 0xFF, 4, 0x00, 0x00, 0xFF, 0xFF),
            new Irq(311, false, 0x01, 0x71, ChipHeld: false, BoardSourceAsserted: false, AssertPending: false));
}
