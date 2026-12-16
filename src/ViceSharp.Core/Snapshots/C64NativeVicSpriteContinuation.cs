using System.Buffers.Binary;
using System.Collections.Immutable;
using ViceSharp.Chips.VicIi;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-sprite-continuation.
/// Sprite DMA and draw fields from the original VIC-II module accepted by pinned VICE.
/// 2026-11-27, ac-c64-native-vic-draw-continuation. Retain the full draw pipeline and its raster latches.
/// 2026-12-16, ac-c64-native-vic-raster-canvas and ac-c64-native-vic-compatible-minor-fields; TEST-SNP-002/ac-01.
/// Retain the separate normal-border PAL presentation canvas for any admitted version with the complete layout.
/// 2026-12-16, ac-c64-native-vic-reset-cycle-flags. Carry the retained draw word separately when reset clears the current word.
/// </summary>
internal sealed record C64NativeVicSpriteContinuation(
    Mos6569.SpriteReplay[] Sprites, PixelSequencer.DrawReplay Draw, int RasterPipe, uint ResetDrawCycleFlags,
    Mos6569.BorderReplayState Border, Mos6569.FrameStartReplayState FrameStart,
    (byte Register, byte Value) PendingColor, byte VerticalScroll, VideoRenderer.RasterCanvas? Canvas)
{
    // viciisc/vicii-snapshot.c writes eight sprite records after the color RAM.
    private const int SpriteRecordsOffset = 1785;
    private const int SpriteRecordSize = 12;
    private const int SpriteCount = 8;
    private const int DrawOffset = SpriteRecordsOffset + SpriteCount * SpriteRecordSize;
    private const int CycleFlagsPipeOffset = DrawOffset + 170;
    private const int RasterCanvasOffset = CycleFlagsPipeOffset + sizeof(uint);

    /// <summary>
    /// 2026-11-27, ac-c64-native-vic-sprite-continuation. Decode records read unchanged by
    /// vicii_snapshot_read_module and vicii_draw_cycle_snapshot_read. Short input has no
    /// continuation to project and cannot pass the stock native reader.
    /// 2026-11-27, ac-c64-native-vic-draw-continuation. Decode the border and frame-save flags,
    /// raw draw bytes, and both color stages from the same accepted module.
    /// 2026-12-16, ac-c64-native-vic-reset-cycle-flags. Pinned VICE resets its current cycle word
    /// before clearing any draw state, so a zero current word may accompany a retained draw word.
    /// </summary>
    internal static C64NativeVicSpriteContinuation? Read(ReadOnlySpan<byte> module)
    {
        if (module.Length < CycleFlagsPipeOffset + sizeof(uint))
            return null;

        var rasterCycle = ReadDword(module, 65);
        var cycleFlags = ReadDword(module, 69);
        var drawFlags = ReadDword(module, CycleFlagsPipeOffset);
        // 2026-11-28, ac-c64-native-vic-vertical-scroll. The reader loads ysmooth after its 520-byte dbuf.
        var verticalScroll = ReadDword(module, 169 + 65 * 8);
        if (rasterCycle >= 65 || verticalScroll > 7 || (cycleFlags != 0 && drawFlags != 0 && drawFlags != cycleFlags))
            throw new InvalidDataException("The loaded VIC-II sprite draw cycle is unsupported.");

        var sprites = new Mos6569.SpriteReplay[SpriteCount];
        var drawBytes = module[DrawOffset..];
        var draw = ReadGraphics(module, drawBytes);
        for (int i = 0; i < SpriteCount; i++)
        {
            var raw = module.Slice(SpriteRecordsOffset + i * SpriteRecordSize, SpriteRecordSize);
            uint x = ReadDword(raw, 8);
            uint drawX = ReadDword(drawBytes, 16 + i * sizeof(uint));
            if (x > 0x1FF || drawX > 0x1FF || raw[4] > 0x3F || raw[5] > 0x3F)
                throw new InvalidDataException("The loaded VIC-II sprite coordinate or counter is unsupported.");

            sprites[i] = new Mos6569.SpriteReplay
            {
                Data = ReadDword(raw, 0),
                Mc = raw[4],
                McBase = raw[5],
                Pointer = raw[6],
                ExpFlop = raw[7] != 0,
                X = (ushort)x,
                Y = module[2 + i * 2]
            };
            draw.SpriteXPipe[i] = (int)drawX;
            draw.SbufReg[i] = ReadDword(drawBytes, 54 + i * sizeof(uint));
            draw.SbufPixelReg[i] = drawBytes[86 + i];
        }
        draw.SpritePriBits = drawBytes[48];
        draw.SpriteMcBits = drawBytes[49];
        draw.SpriteExpxBits = drawBytes[50];
        draw.SpritePendingBits = drawBytes[51];
        draw.SpriteActiveBits = drawBytes[52];
        draw.SpriteHaltBits = drawBytes[53];
        draw.SbufExpxFlops = drawBytes[94];
        draw.SbufMcFlops = drawBytes[95];
        var border = new Mos6569.BorderReplayState
        {
            VerticalBorder = module[757] != 0,
            VerticalBorderNext = module[758] != 0,
            MainBorder = module[759] != 0
        };
        var frameStart = new Mos6569.FrameStartReplayState { StartOfFrame = module[77] != 0 };
        int rasterPipe = cycleFlags == 0 || drawFlags == 0 ? -1 : (int)rasterCycle;
        uint resetDrawCycleFlags = cycleFlags == 0 ? drawFlags : 0;
        return new(sprites, draw, rasterPipe, resetDrawCycleFlags, border, frameStart,
            (module[753], module[754]), (byte)verticalScroll, ReadRasterCanvas(module));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-canvas; TEST-SNP-002/ac-01.
    /// Detach the padded raster buffer separately from the chip's 520-byte scanline. The stock
    /// reader handles incomplete inputs, and the proven projection applies to normal-border PAL.
    /// </summary>
    private static VideoRenderer.RasterCanvas? ReadRasterCanvas(ReadOnlySpan<byte> module)
    {
        const int headerSize = 4 * sizeof(uint);
        const int width = VideoRenderer.ScreenWidth;
        const int height = VideoRenderer.PalTotalLines;
        const int size = width * (height + 4);
        if (module[0] is not (0 or 1) || module.Length < RasterCanvasOffset + headerSize + size)
            return null;

        var raster = module[RasterCanvasOffset..];
        uint line = ReadDword(raster, 0);
        if (line >= height || ReadDword(raster, 4) != width || ReadDword(raster, 8) != height || ReadDword(raster, 12) != width)
            return null;

        return new((int)line, width, height, width, ImmutableArray.Create(raster.Slice(headerSize, size)));
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-vic-draw-continuation. Read dbuf from vicii-snapshot.c and
    /// graphics, delayed pixels and color lookup in vicii-draw-cycle.c serialization order.
    /// </summary>
    private static PixelSequencer.DrawReplay ReadGraphics(ReadOnlySpan<byte> module, ReadOnlySpan<byte> drawBytes)
    {
        uint cursor = ReadDword(module, 165);
        var draw = new PixelSequencer.DrawReplay
        {
            BorderState = drawBytes[96],
            GbufPipe0Reg = drawBytes[0], CbufPipe0Reg = drawBytes[1], VbufPipe0Reg = drawBytes[2],
            GbufPipe1Reg = drawBytes[3], CbufPipe1Reg = drawBytes[4], VbufPipe1Reg = drawBytes[5],
            XscrollPipe = drawBytes[6], Vmode11Pipe = drawBytes[7],
            Vmode16Pipe = drawBytes[8], Vmode16Pipe2 = drawBytes[9],
            GbufReg = drawBytes[10], GbufMcFlop = drawBytes[11], GbufPixelReg = drawBytes[12],
            CbufReg = drawBytes[13], VbufReg = drawBytes[14], Dmli = drawBytes[15],
            LastColorReg = drawBytes[168], LastColorValue = drawBytes[169]
        };
        if (cursor > draw.LineIndices.Length || cursor % 8 != 0
            || (draw.LastColorReg != 0xFF && draw.LastColorReg >= draw.Cregs.Length)
            || (module[753] != 0xFF && module[753] >= draw.Cregs.Length))
            throw new InvalidDataException("The loaded VIC-II draw cursor or pending color register is unsupported.");

        draw.DbufOffset = (int)cursor;
        module.Slice(169, draw.LineIndices.Length).CopyTo(draw.LineIndices);
        drawBytes.Slice(97, draw.RenderBuffer.Length).CopyTo(draw.RenderBuffer);
        drawBytes.Slice(105, draw.PriBuffer.Length).CopyTo(draw.PriBuffer);
        drawBytes.Slice(113, draw.PixelBuffer.Length).CopyTo(draw.PixelBuffer);
        drawBytes.Slice(121, draw.Cregs.Length).CopyTo(draw.Cregs);
        return draw;
    }

    /// <summary>2026-11-27, ac-c64-native-vic-sprite-continuation. Read one VICE little-endian dword.</summary>
    private static uint ReadDword(ReadOnlySpan<byte> source, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(source[offset..]);
}
