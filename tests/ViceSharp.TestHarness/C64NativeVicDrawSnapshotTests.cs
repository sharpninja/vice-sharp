using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-draw-continuation and TEST-SNP-002.
/// Compare restored VIC-II graphics, borders, and frame start with pinned stock instruction boundaries.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-vertical-scroll. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeVicDrawSnapshotTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native vertical scroll is independent of control register.2026-11-28, ac-c64-native-vic-vertical-scroll. Keep the comparator, register and delayed mode independent.</summary>
    /// Acceptance:
    /// <param name="profile">The original profile test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-vertical-scroll. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_vertical_scroll_is_independent_of_control_register(string profile)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"active-sid-{profile}.vsf");
        byte[] image = await File.ReadAllBytesAsync(path, cancellation);
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var snapshot = new ViceVsfEnvelopeValidator().Validate(image, ViceMachineKind.C64Sc, rules);
        var video = Assert.Single(snapshot.Modules, module => string.Equals(module.Name, "VIC-II", global::System.StringComparison.Ordinal));
        Assert.Equal((1, 3), ((int)video.Major, (int)video.Minor));
        int payload = video.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength;
        image[payload + 1 + 0x11] = 0x13;
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(payload + 73), 0x32); // Raster line.
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(payload + 689), 2); // ysmooth.
        image[payload + 693] = 1; // allow_bad_lines.
        image[payload + 743] = 0x35; // reg11_delay.

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var session = new EmulatorRuntimeSession("c64-vic-ysmooth", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, image)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(((byte)2, 3, (byte)0x35, true), Observe());
        var rollback = new C64NativeSnapshotRollback(board);
        vic.Write(0xd011, 0x13);
        Assert.Equal(((byte)3, 3, (byte)0x35, false), Observe());
        rollback.Restore();
        Assert.Equal(((byte)2, 3, (byte)0x35, true), Observe());

        (byte Scroll, int Register, byte Delay, bool BadLine) Observe() =>
            (vic.YScroll, vic.Peek(0xd011) & 7, vic.CaptureReg11Delay().Delay, vic.IsBadLine);
    }

    private const string ReceiptHash = "3A2B5EECBCA56BE34BAF5EFF81FB8E4D41BBDFA97FB912C67A860640A23BEE2F";
    private const string Pin = "cc67418cba58e71d8e70fd353e9de47199ad2075";

    private sealed record Frame(long Clock, ushort Pc, ushort Line, byte Cycle, bool FrameStart, bool Vertical,
        bool NextVertical, bool MainBorder, int DrawBorder, int Cursor, string BufferHash, string Tail,
        string Graphics, string Render, string Priority, string Pixel, string Lookup, string DrawColor,
        string PendingColor, string LightPen);

    /// <summary>2026-11-27, TEST-SNP-002. The two PAL models each have five stock draw windows.</summary>
    public static TheoryData<string, string> StockWindows => new()
    {
        { "c64", "left" }, { "c64", "palette" }, { "c64", "right" }, { "c64", "bottom" }, { "c64", "frame" },
        { "c64c", "left" }, { "c64c", "palette" }, { "c64c", "right" }, { "c64c", "bottom" }, { "c64c", "frame" }
    };

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock draw pipeline rejects wrong state or missing boundaries.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-vic-draw-continuation.
    /// An independent scripted provider decodes original stock observations and then spoils one field at a time.
    /// </summary>
    [Theory]
    [MemberData(nameof(StockWindows))]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Mock_draw_pipeline_rejects_wrong_state_or_missing_boundaries(string model, string window)
    {
        var (expected, source, resumed) = await LoadStockAsync(model, window);
        var scripted = resumed.Select(data => ReadScriptedState(data)).ToArray();
        Assert.Equal(scripted[0], ReadScriptedState(source));
        AssertTrace(expected, scripted);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(expected, scripted[1..]));

        var sample = scripted[^1];
        Reject(sample with { Clock = sample.Clock + 1 });
        Reject(sample with { Pc = (ushort)(sample.Pc ^ 1) });
        Reject(sample with { Line = (ushort)(sample.Line ^ 1) });
        Reject(sample with { Cycle = (byte)(sample.Cycle ^ 1) });
        Reject(sample with { FrameStart = !sample.FrameStart });
        Reject(sample with { Vertical = !sample.Vertical });
        Reject(sample with { NextVertical = !sample.NextVertical });
        Reject(sample with { MainBorder = !sample.MainBorder });
        Reject(sample with { DrawBorder = sample.DrawBorder ^ 1 });
        Reject(sample with { Cursor = sample.Cursor + 8 });
        Reject(sample with { BufferHash = ChangeFirstDigit(sample.BufferHash) });
        Reject(sample with { Tail = ChangeFirstDigit(sample.Tail) });
        Reject(sample with { Graphics = ChangeFirstDigit(sample.Graphics) });
        Reject(sample with { Render = ChangeFirstDigit(sample.Render) });
        Reject(sample with { Priority = ChangeFirstDigit(sample.Priority) });
        Reject(sample with { Pixel = ChangeFirstDigit(sample.Pixel) });
        Reject(sample with { Lookup = ChangeFirstDigit(sample.Lookup) });
        Reject(sample with { DrawColor = ChangeFirstDigit(sample.DrawColor) });
        Reject(sample with { PendingColor = ChangeFirstDigit(sample.PendingColor) });
        Reject(sample with { LightPen = ChangeFirstDigit(sample.LightPen) });

        void Reject(Frame wrong)
        {
            var changed = scripted.ToArray();
            changed[^1] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertTrace(expected, changed));
        }

        static string ChangeFirstDigit(string field) => (field[0] == '0' ? '1' : '0') + field[1..];
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore continues stock draw pipeline.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-vic-draw-continuation.
    /// Restore an untouched native snapshot, advance the real C64, and repeat the same observations after rollback.
    /// </summary>
    [Theory]
    [MemberData(nameof(StockWindows))]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_continues_stock_draw_pipeline(string model, string window)
    {
        var (expected, source, _) = await LoadStockAsync(model, window);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-draw", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, source)), TestContext.Current.CancellationToken);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var rollback = new C64NativeSnapshotRollback(board);
        AssertTrace(expected, Observe());
        rollback.Restore();
        AssertTrace(expected, Observe());

        Frame[] Observe()
        {
            var frames = new Frame[expected.Length];
            for (int index = 0; index < frames.Length; index++)
            {
                if (index != 0)
                    board.StepInstruction();
                frames[index] = ReadBoardState(board.Clock.TotalCycles, cpu.PC, vic);
            }
            return frames;
        }
    }

    /// <summary>2026-11-27, TEST-SNP-002. Verify the raw fixtures and use the same input windows for both providers.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="window">The original window test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-vertical-scroll. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task<(Frame[] Expected, byte[] Source, byte[][] Resumed)> LoadStockAsync(string model, string window)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_DRAW_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "Supply the stock VIC-II draw checkpoint directory.");
        var bytes = await (File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation)).ConfigureAwait(true);
        Assert.Equal(ReceiptHash, Convert.ToHexString(SHA256.HashData(bytes)));
        using var receipt = JsonDocument.Parse(bytes);
        Assert.Equal(Pin, receipt.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && string.Equals(row.GetProperty("name").GetString(), window, global::System.StringComparison.Ordinal));
        var samples = item.GetProperty("sequence").EnumerateArray().ToArray();
        Assert.Equal(window switch { "left" => 5, "palette" => 6, "right" => 8, "bottom" => 9, _ => 4 }, samples.Length);
        byte[] source = await (ReadSnapshotAsync(item.GetProperty("source"))).ConfigureAwait(true);
        var resumed = new byte[samples.Length][];
        for (int index = 0; index < samples.Length; index++)
            resumed[index] = await (ReadSnapshotAsync(samples[index].GetProperty("file"))).ConfigureAwait(true);
        return (samples.Select(ReadExpected).ToArray(), source, resumed);

        async Task<byte[]> ReadSnapshotAsync(JsonElement file)
        {
            byte[] data = await (File.ReadAllBytesAsync(file.GetProperty("Path").GetString()!, cancellation)).ConfigureAwait(true);
            Assert.Equal(file.GetProperty("Hash").GetString(), Convert.ToHexString(SHA256.HashData(data)));
            return data;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-vic-draw-continuation. Read the independently compared stock receipt.</summary>
    private static Frame ReadExpected(JsonElement sample)
    {
        var vic = sample.GetProperty("vic");
        byte ReadByte(string name) => vic.GetProperty(name).GetByte();
        string ReadHex(string name) => vic.GetProperty(name).GetString()!;
        return new(sample.GetProperty("clock").GetInt64(), sample.GetProperty("pc").GetUInt16(),
            vic.GetProperty("line").GetUInt16(), ReadByte("rasterCycle"), ReadByte("startOfFrame") != 0,
            ReadByte("border") != 0, ReadByte("next") != 0, ReadByte("main") != 0, ReadByte("drawBorder"),
            vic.GetProperty("dbufOffset").GetInt32(), Convert.ToHexString(SHA256.HashData(Convert.FromHexString(ReadHex("dbuf")))),
            ReadHex("lastPixels"), ReadHex("graphics"), ReadHex("render"), ReadHex("priority"), ReadHex("pixel"),
            ReadHex("cregs"), ReadHex("drawColor"), ReadHex("pendingColor"), ReadHex("pen"));
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-vic-draw-continuation. Script the mock provider from independent stock bytes.
    /// The framing and fields follow pinned snapshot.c, viciisc/vicii-snapshot.c, and viciisc/vicii-draw-cycle.c.
    /// </summary>
    /// <param name="fixture">The original fixture test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-vertical-scroll. This source maintenance does not authorize acceptance.</para></remarks>
    private static Frame ReadScriptedState(byte[] fixture)
    {
        var cpu = FindModule("MAINCPU");
        var vic = FindModule("VIC-II");
        var draw = vic[1881..];
        int cursor = BinaryPrimitives.ReadInt32LittleEndian(vic[165..]);
        var buffer = vic.Slice(169, 520);
        return new(BinaryPrimitives.ReadInt64LittleEndian(cpu), BinaryPrimitives.ReadUInt16LittleEndian(cpu[12..]),
            checked((ushort)BinaryPrimitives.ReadUInt32LittleEndian(vic[73..])),
            checked((byte)BinaryPrimitives.ReadUInt32LittleEndian(vic[65..])),
            vic[77] != 0, vic[757] != 0, vic[758] != 0, vic[759] != 0, draw[96], cursor,
            Convert.ToHexString(SHA256.HashData(buffer)), Convert.ToHexString(buffer.Slice(cursor - 8, 8)),
            Convert.ToHexString(draw[..16]), Convert.ToHexString(draw.Slice(97, 8)),
            Convert.ToHexString(draw.Slice(105, 8)), Convert.ToHexString(draw.Slice(113, 8)),
            Convert.ToHexString(draw.Slice(121, 47)), Convert.ToHexString(draw.Slice(168, 2)),
            Convert.ToHexString(vic.Slice(753, 2)), Convert.ToHexString(vic.Slice(721, 22)));

        ReadOnlySpan<byte> FindModule(string name)
        {
            for (int offset = 58; offset < fixture.Length;)
            {
                var module = fixture.AsSpan(offset);
                int size = BinaryPrimitives.ReadInt32LittleEndian(module[18..]);
                Assert.InRange(size, 22, module.Length);
                if (string.Equals(Encoding.ASCII.GetString(module[..16]).TrimEnd('\0'), name, global::System.StringComparison.Ordinal))
                    return module[22..size];
                offset += size;
            }
            throw new InvalidDataException($"Missing stock module {name}.");
        }
    }

    /// <summary>2026-11-27, ac-c64-native-vic-draw-continuation. Project only fields the pinned snapshot serializes.</summary>
    private static Frame ReadBoardState(long clock, ushort pc, Mos6569 vic)
    {
        var video = vic.CaptureSnapshotState();
        var border = vic.CaptureBorder();
        var draw = vic.CaptureRendering().Draw;
        var pen = vic.CaptureEventLatches();
        Span<byte> penBytes = stackalloc byte[22];
        penBytes[0] = (byte)(pen.LightPenState ? 1 : 0);
        penBytes[1] = (byte)(pen.LightPenTriggered ? 1 : 0);
        BinaryPrimitives.WriteUInt32LittleEndian(penBytes[2..], pen.LightPenX);
        BinaryPrimitives.WriteUInt32LittleEndian(penBytes[6..], pen.LightPenY);
        BinaryPrimitives.WriteUInt32LittleEndian(penBytes[10..], pen.LightPenExtraBits);
        ulong trigger = pen.LightPenCountdown == 0 ? ulong.MaxValue : (ulong)(clock + pen.LightPenCountdown);
        BinaryPrimitives.WriteUInt64LittleEndian(penBytes[14..], trigger);
        ReadOnlySpan<byte> graphics =
        [
            draw.GbufPipe0Reg, draw.CbufPipe0Reg, draw.VbufPipe0Reg, draw.GbufPipe1Reg, draw.CbufPipe1Reg,
            draw.VbufPipe1Reg, draw.XscrollPipe, draw.Vmode11Pipe, draw.Vmode16Pipe, draw.Vmode16Pipe2,
            draw.GbufReg, draw.GbufMcFlop, draw.GbufPixelReg, draw.CbufReg, draw.VbufReg, draw.Dmli
        ];
        string tail = draw.DbufOffset < 8 ? string.Empty :
            Convert.ToHexString(draw.LineIndices.AsSpan(draw.DbufOffset - 8, 8));
        return new(clock, pc, video.RasterLine, video.InLineCycle, vic.CaptureFrameStart().StartOfFrame,
            border.VerticalBorder, border.VerticalBorderNext, border.MainBorder, draw.BorderState, draw.DbufOffset,
            Convert.ToHexString(SHA256.HashData(draw.LineIndices)), tail, Convert.ToHexString(graphics),
            Convert.ToHexString(draw.RenderBuffer), Convert.ToHexString(draw.PriBuffer), Convert.ToHexString(draw.PixelBuffer),
            Convert.ToHexString(draw.Cregs), Convert.ToHexString([draw.LastColorReg, draw.LastColorValue]),
            Convert.ToHexString([vic.VicLastColorRegWrite, vic.VicLastColorValueWrite]), Convert.ToHexString(penBytes));
    }

    /// <summary>2026-11-27, ac-c64-native-vic-draw-continuation. Exercise the same assertions for mock, board and rollback.</summary>
    private static void AssertTrace(Frame[] expected, Frame[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (int index = 0; index < expected.Length; index++)
        {
            var want = expected[index];
            var have = actual[index];
            Assert.True(want == have, $"Boundary {index + 1}, clock {want.Clock}.{Environment.NewLine}"
                + $"Expected {want}{Environment.NewLine}Actual   {have}");
        }
    }
}
