using System.Security.Cryptography;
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
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-sprite-continuation and TEST-SNP-002.
/// Compare sprite DMA and draw sequencers with independently reloaded stock snapshots.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeVicSpriteSnapshotTests
{
    private readonly record struct Sprite(uint Data, byte Mc, byte McBase, byte Pointer, bool YFlop, ushort X, byte Y);
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Draw(int XPipe, uint Shift, int Pixel);
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Masks(byte Dma, byte Display, byte ExpandedY, byte Priority, byte Multicolor,
        byte ExpandedX, byte Pending, byte Active, byte Halt, byte DrawExpandFlops, byte DrawMulticolorFlops);
    private sealed record Frame(long Clock, ushort Pc, ushort Line, byte Cycle, Masks Flags, Sprite[] Sprites, Draw[] Draws);

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-sprite-continuation and TEST-SNP-002.
    /// Use case: Compare independently scripted points before and during a stock sprite shift.
    /// Acceptance: Detect a missing boundary, wrong DMA, pointer, counter, coordinate, expansion state or pixel pipeline.
    /// </summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    public void Mock_sprite_pipeline_rejects_incomplete_state_and_wrong_transitions()
    {
        var (expected, scripted) = CreateScriptedSpriteFrames();
        AssertTrace(expected, scripted);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(expected, scripted[1..]));
        var sample = scripted[1];
        Reject(sample with { Clock = 6138 });
        Reject(sample with { Pc = 0x8103 });
        Reject(sample with { Line = 96 });
        Reject(sample with { Cycle = 25 });
        Reject(sample with { Flags = sample.Flags with { Dma = 1 } });
        Reject(sample with { Flags = sample.Flags with { Display = 8 } });
        Reject(sample with { Flags = sample.Flags with { ExpandedY = 0 } });
        Reject(sample with { Flags = sample.Flags with { Priority = 0 } });
        Reject(sample with { Flags = sample.Flags with { Multicolor = 0 } });
        Reject(sample with { Flags = sample.Flags with { ExpandedX = 0 } });
        Reject(sample with { Flags = sample.Flags with { Pending = 0 } });
        Reject(sample with { Flags = sample.Flags with { Active = 0 } });
        Reject(sample with { Flags = sample.Flags with { Halt = 1 } });
        Reject(sample with { Flags = sample.Flags with { DrawExpandFlops = 0 } });
        Reject(sample with { Flags = sample.Flags with { DrawMulticolorFlops = 0 } });
        Reject(sample with { Sprites = sample.Sprites[..7] });
        var sprite = sample.Sprites[0];
        RejectSprite(sprite with { Data = 0 });
        RejectSprite(sprite with { Mc = 6 });
        RejectSprite(sprite with { McBase = 3 });
        RejectSprite(sprite with { Pointer = 0x31 });
        RejectSprite(sprite with { YFlop = true });
        RejectSprite(sprite with { X = 44 });
        RejectSprite(sprite with { Y = 0 });
        Reject(sample with { Draws = sample.Draws[..7] });
        var draw = sample.Draws[3];
        RejectDraw(draw with { XPipe = 0 });
        RejectDraw(draw with { Shift = 0x37EE700 });
        RejectDraw(draw with { Pixel = 2 });

        void Reject(Frame wrong) => Assert.ThrowsAny<XunitException>(() => AssertTrace(expected, [scripted[0], wrong]));

        void RejectSprite(Sprite wrong)
        {
            var rows = sample.Sprites.ToArray();
            rows[0] = wrong;
            Reject(sample with { Sprites = rows });
        }

        void RejectDraw(Draw wrong)
        {
            var rows = sample.Draws.ToArray();
            rows[3] = wrong;
            Reject(sample with { Draws = rows });
        }
    }

    /// <summary>Performs the unchanged contiguous CreateScriptedSpriteFrames sequence for Mock_sprite_pipeline_rejects_incomplete_state_and_wrong_transitions.</summary>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private (Frame[] expected, Frame[] scripted) CreateScriptedSpriteFrames()
    {
        Frame[] expected = [MakeMock(6129, 0x8100, 18, 0, 0xC37EE7, 0, 0, 0),
            MakeMock(6137, 0x8104, 26, 8, 0xC37EE700, 3, 8, 8)];
        Sprite[] fetched = CreateFetchedMockSprites();
        var primed = new Frame(6129, 33024, 97, 18, new(9, 9, 1, 1, 8, 8, 9, 0, 0, 0, 0),
            fetched, fetched.Select(part => new Draw(part.X, part.Data, 0)).ToArray());
        var shifted = primed.Draws.ToArray();
        shifted[3] = new(88, 3279873792, 3);
        Frame[] scripted = [primed, new(6137, 33028, 97, 26, new(9, 9, 1, 1, 8, 8, 9, 8, 0, 8, 8),
            fetched, shifted)];
        return (expected, scripted);
    }

    /// <summary>Creates the unchanged fetched fixture for Mock_sprite_pipeline_rejects_incomplete_state_and_wrong_transitions.</summary>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private Sprite[] CreateFetchedMockSprites() =>
        [
            new(9853605, 3, 0, 48, false, 300, 96), new(6291711, 0, 0, 0, true, 0, 0),
            new(16711935, 0, 0, 0, true, 0, 0), new(12812007, 3, 3, 49, true, 88, 96),
            new(16711935, 0, 0, 0, true, 0, 0), new(16711935, 0, 0, 0, true, 0, 0),
            new(16711935, 0, 0, 0, true, 0, 0), new(16711935, 0, 0, 0, true, 0, 0)];

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-sprite-continuation and TEST-SNP-002.
    /// Use case: Resume four stock checkpoints across active shifts and a DMA raster wrap on each PAL model.
    /// Acceptance: Both restored sprite pipelines and rollback match every sequencer field at the retained boundaries.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="window">The original window test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", "primed")]
    [InlineData("c64", "sprite3-shifting")]
    [InlineData("c64", "sprite0-shifting")]
    [InlineData("c64", "dma-through-wrap")]
    [InlineData("c64c", "primed")]
    [InlineData("c64c", "sprite3-shifting")]
    [InlineData("c64c", "sprite0-shifting")]
    [InlineData("c64c", "dma-through-wrap")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_continues_stock_sprite_dma(string model, string window)
    {
        const string pin = "cc67418cba58e71d8e70fd353e9de47199ad2075";
        const string receiptHash = "F9FF3DB895051A34A58EE31A423E1A2F2B96453418ADF50DC943A760E6624642";
        var cancellation = TestContext.Current.CancellationToken;
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_SPRITE_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "BLOCKED: Supply the stock VIC-II sprite checkpoint directory.");
        var bytes = await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation);
        Assert.Equal(receiptHash, Convert.ToHexString(SHA256.HashData(bytes)));
        using var receipt = JsonDocument.Parse(bytes);
        Assert.Equal(pin, receipt.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && string.Equals(row.GetProperty("name").GetString(), window, global::System.StringComparison.Ordinal));
        var samples = item.GetProperty("sequence").EnumerateArray().ToArray();
        Assert.Equal(window switch { "primed" => 8, "sprite3-shifting" => 4, "sprite0-shifting" => 2, _ => 14 }, samples.Length);
        var expected = samples.Select(ReadFrame).ToArray();
        byte[] before = await ReadSnapshotAsync(item.GetProperty("source"));
        foreach (var sample in samples)
            await ReadSnapshotAsync(sample.GetProperty("file"));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-sprite", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, before)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var rollback = new C64NativeSnapshotRollback(board);
        AssertTrace(expected, ObserveRestoredSpriteFrames(expected, board, cpu, vic));
        board.Bus.Write(0xD017, 0);
        Assert.Equal(Mos6569.SpriteExpansion.Normal, vic.GetSpriteExpansionY(0));
        rollback.Restore();
        AssertTrace(expected, ObserveRestoredSpriteFrames(expected, board, cpu, vic));

        async Task<byte[]> ReadSnapshotAsync(JsonElement file)
        {
            string path = file.GetProperty("Path").GetString()!;
            byte[] data = await (File.ReadAllBytesAsync(path, cancellation)).ConfigureAwait(true);
            Assert.Equal(file.GetProperty("Hash").GetString(), Convert.ToHexString(SHA256.HashData(data)));
            return data;
        }
    }

    /// <summary>Performs the unchanged Observe local-function body for Native_public_restore_continues_stock_sprite_dma with explicit stable captures.</summary>
    /// <param name="expected">The original expected fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="board">The original board fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="cpu">The original cpu fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="vic">The original vic fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static Frame[] ObserveRestoredSpriteFrames(Frame[] expected, IMachine board, Mos6502 cpu, Mos6569 vic)         {
            var observed = new Frame[expected.Length];
            for (int i = 0; i < expected.Length; i++)
            {
                if (i != 0)
                    // The VICE monitor takes each sample after the instruction
                    // has committed. StepInstruction closes that same boundary.
                    board.StepInstruction();
                var video = vic.CaptureSnapshotState();
                var rendering = vic.CaptureRendering();
                var draw = rendering.Draw;
                byte expandedY = 0;
                for (int sprite = 0; sprite < 8; sprite++)
                {
                    if (vic.GetSpriteExpansionY(sprite) == Mos6569.SpriteExpansion.Double)
                        expandedY |= (byte)(1 << sprite);
                }
                Assert.Equal(video.Registers[0x17], expandedY);
                var flags = new Masks(video.SpriteDmaActiveMask, rendering.SpriteDisplay, video.Registers[0x17],
                    draw.SpritePriBits, draw.SpriteMcBits, draw.SpriteExpxBits, draw.SpritePendingBits, draw.SpriteActiveBits,
                    draw.SpriteHaltBits, draw.SbufExpxFlops, draw.SbufMcFlops);
                var sprites = vic.CaptureSprites().Select(sprite => new Sprite(sprite.Data, sprite.Mc, sprite.McBase,
                    sprite.Pointer, sprite.ExpFlop, sprite.X, sprite.Y)).ToArray();
                var draws = Enumerable.Range(0, 8).Select(index =>
                    new Draw(draw.SpriteXPipe[index], draw.SbufReg[index], draw.SbufPixelReg[index])).ToArray();
                observed[i] = new(board.Clock.TotalCycles, cpu.PC, video.RasterLine, video.InLineCycle, flags, sprites, draws);
            }
            return observed;
        }


    /// <summary>2026-11-27, ac-c64-native-vic-sprite-continuation. Convert the stock capture to the shared witness shape.</summary>
    private static Frame ReadFrame(JsonElement sample)
    {
        var vic = sample.GetProperty("vic");
        byte Get(string name) => vic.GetProperty(name).GetByte();
        var flags = new Masks(Get("dma"), Get("display"), Get("expandedY"), Get("drawPriority"), Get("drawMulticolor"),
            Get("drawExpandedX"), Get("drawPending"), Get("drawActive"), Get("drawHalt"), Get("drawExpandFlops"),
            Get("drawMulticolorFlops"));
        var sprites = vic.GetProperty("sprite").EnumerateArray().Select(sprite =>
            new Sprite(sprite.GetProperty("data").GetUInt32(), sprite.GetProperty("mc").GetByte(),
                sprite.GetProperty("mcbase").GetByte(), sprite.GetProperty("pointer").GetByte(),
                sprite.GetProperty("flop").GetByte() != 0, sprite.GetProperty("x").GetUInt16(),
                sprite.GetProperty("y").GetByte())).ToArray();
        var x = vic.GetProperty("xPipe").EnumerateArray().Select(element => element.GetInt32()).ToArray();
        var shifts = vic.GetProperty("shifts").EnumerateArray().Select(element => element.GetUInt32()).ToArray();
        var pixels = Convert.FromHexString(vic.GetProperty("pixels").GetString()!);
        var draws = Enumerable.Range(0, 8).Select(i => new Draw(x[i], shifts[i], pixels[i])).ToArray();
        return new(sample.GetProperty("clock").GetInt64(), sample.GetProperty("pc").GetUInt16(),
            vic.GetProperty("line").GetUInt16(), Get("rasterCycle"), flags, sprites, draws);
    }

    /// <summary>2026-11-27, ac-c64-native-vic-sprite-continuation. Script both active sprites and inactive sentinel data.</summary>
    private static Frame MakeMock(long clock, ushort pc, byte cycle, byte active, uint sprite3Shift, int pixel,
        byte expandFlops, byte multicolorFlops)
    {
        Sprite inactive = new(0xFF00FF, 0, 0, 0, true, 0, 0);
        Sprite[] sprites = [new(0x965AA5, 3, 0, 0x30, false, 300, 96),
            inactive with { Data = 0x6000FF }, inactive, new(0xC37EE7, 3, 3, 0x31, true, 88, 96),
            inactive, inactive, inactive, inactive];
        Draw idle = new(0, 0xFF00FF, 0);
        Draw[] draws = [new(300, 0x965AA5, 0), new(0, 0x6000FF, 0), idle, new(88, sprite3Shift, pixel),
            idle, idle, idle, idle];
        return new(clock, pc, 97, cycle, new(9, 9, 1, 1, 8, 8, 9, active, 0, expandFlops, multicolorFlops), sprites, draws);
    }

    /// <summary>2026-11-27, ac-c64-native-vic-sprite-continuation. Use the same comparator for scripted, real and rollback state.</summary>
    private static void AssertTrace(Frame[] expected, Frame[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            var want = expected[i];
            var have = actual[i];
            Assert.Equal((want.Clock, want.Pc, want.Line, want.Cycle, want.Flags),
                (have.Clock, have.Pc, have.Line, have.Cycle, have.Flags));
            Assert.True(want.Sprites.SequenceEqual(have.Sprites),
                $"Clock {want.Clock} sprite DMA. Expected {string.Join(" | ", want.Sprites)}. Actual {string.Join(" | ", have.Sprites)}.");
            Assert.True(want.Draws.SequenceEqual(have.Draws),
                $"Clock {want.Clock} sprite draw. Expected {string.Join(" | ", want.Draws)}. Actual {string.Join(" | ", have.Draws)}.");
        }
    }
}
