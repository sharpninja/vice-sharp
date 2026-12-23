using System.Buffers.Binary;
using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Vic20;
using ViceSharp.ViceCompatibility;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-01/ac-02/ac-03.
/// Stage pinned xvic input and detach state before any managed VIC-20 mutation.
/// </summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-03. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
internal sealed class Vic20ViceSnapshotReader(IViceNativeFactory factory, IViceSnapshotEnvelopeValidator validator)
{
    private static readonly ViceSnapshotManifest LaunchManifest = new(ViceMachineKind.Vic20,
        [
            new("MAINCPU", true, [new(1, 4, 4)]),
            new("VIC20MEM", true, [new(1, 1, 1)]),
            new("VIC20ROM", false, [new(1, 1, 1)]),
            new("VIC20CART", true, [new(2, 1, 1)]),
            new("VIC-I", true, [new(0, 4, 4)]),
            new("VIA1", true, [new(2, 2, 2)]),
            new("VIA2", true, [new(2, 2, 2)]),
            new("FSDRIVE", true, [new(0, 0, 0)]),
            new("TAPEPORT", true, [new(1, 0, 0)]),
            new("KEYBOARD", true, [new(1, 1, 1)]),
            new("JOYPORT0", true, [new(0, 0, 0)]),
            new("USERPORT", true, [new(1, 0, 0)])
        ]);
    private readonly NativeSnapshotStager _stager = new(factory);

    /// <summary>Retain the native format's independence between active state and selected device.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal readonly record struct PortSelector(byte Active, byte Device);

    /// <summary>Tie detached native fields to the original validated module boundaries and selectors.</summary>
    internal sealed record PreparedInput(ImmutableArray<byte> Bytes, ViceSnapshotEnvelope Envelope, ulong Clock,
        uint DriveNoneMask, Vic20NativeMemory Memory, VirtualDriveServer.FilenameState FsDrive,
        ImmutableArray<uint> KeyboardRows, ImmutableArray<uint> KeyboardColumns,
        PortSelector TapePort, byte JoyPort, UserPortSelection UserPort, RasterFields Raster,
        ImmutableArray<byte> StandardCartridge = default, ulong IrqPendingDeadline = ulong.MaxValue);

    /// <summary>Capture before any managed mutation, retaining both native post-load state and launch fields.</summary>
    internal sealed record StagedState(PreparedInput Input, Vic20NativeSnapshotState Board, ImmutableArray<byte> VisibleRaster);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Pinned raster-snapshot.c stores two
    /// padded draw fields, including for snapshots in noninterlaced mode.
    /// </summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal readonly record struct RasterFields(int Width, int Height, int DrawLine, int FieldLength, int ActiveField);

    // VIC-I 0.4 scalars (82), color RAM (1024), and register image (16).
    private const int RasterHeaderOffset = 82 + 0x400 + 0x10;
    private const int RasterPixelsOffset = RasterHeaderOffset + 4 * sizeof(int);

    /// <summary>Own the original bytes and validate the pinned module lengths used by the VIC-20 adapter.</summary>
    internal PreparedInput Prepare(ReadOnlySpan<byte> original)
    {
        var envelope = validator.Validate(original, ViceMachineKind.Vic20, LaunchManifest);
        try
        {
            var cpu = GetPayload(original, envelope, "MAINCPU");
            var memory = GetPayload(original, envelope, "VIC20MEM");
            var keyboard = GetPayload(original, envelope, "KEYBOARD");
            var video = GetPayload(original, envelope, "VIC-I");
            var tape = GetPayload(original, envelope, "TAPEPORT");
            var joystick = GetPayload(original, envelope, "JOYPORT0");
            const int jammedOffset = 27; // Pinned mainviccpu.c MAINCPU v1.4.
            const int releasedIrqDeadlineOffset = 47; // interrupt_read_snapshot: irq_clk, nmi_clk, irq_pending_clk.
            const int mainCpuLength = 83; // Last field is the 32-bit pending interrupt mask.
            if (cpu.Length < mainCpuLength || memory.Length < 4 || keyboard.Length != 24 * sizeof(uint)
                || tape.Length != 2 || joystick.Length != 1)
                throw new InvalidDataException("The xvic snapshot has an incomplete launch payload.");
            if (BinaryPrimitives.ReadInt32LittleEndian(cpu[jammedOffset..]) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    "A jammed VIC-20 CPU requires a separate continuation state.");
            // 2026-11-27, ac-vic20-native-board-rom. Pinned mem_read_rom_snapshot_module
            // requires one legacy byte and three complete ROMs. Stock ignores extra bytes.
            var rom = envelope.Modules.FirstOrDefault(module => string.Equals(module.Name, "VIC20ROM", StringComparison.Ordinal));
            if (rom is not null && rom.Length < ViceVsfEnvelopeValidator.ModuleHeaderLength + 1 + NativeBoardRomImages.ImageSize)
                throw new InvalidDataException("The VIC20ROM module ends before the three system ROM images.");

            var fsDrive = NativeSnapshotStager.ReadFsDrive(original, envelope)
                ?? throw new InvalidDataException("The xvic snapshot has no FSDRIVE workspace.");
            var user = NativeSnapshotStager.ReadUserPort(original, envelope)
                ?? throw new InvalidDataException("The xvic snapshot has no USERPORT selector.");
            return new(ImmutableArray.Create(original), envelope, BinaryPrimitives.ReadUInt64LittleEndian(cpu),
                X64ScNativeLaunch.ComputeDriveNoneMask(original), ReadMemoryHeader(memory), fsDrive,
                ReadKeyboardWords(keyboard, 16), ReadKeyboardWords(keyboard[(16 * sizeof(uint))..], 8),
                new(tape[0], tape[1]), joystick[0], user, ReadRasterFields(video), ReadStandardCartridge(original, envelope),
                BinaryPrimitives.ReadUInt64LittleEndian(cpu[releasedIrqDeadlineOffset..]));
        }
        catch (InvalidDataException error)
        {
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.InvalidLength, error.Message);
        }
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-vic20-native-standard-cart.
    /// Detach only the generic ROM layouts supported by the standard VIC-20
    /// block port. The stock reader installs the same bytes at these offsets.
    /// </summary>
    private static ImmutableArray<byte> ReadStandardCartridge(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        var selector = GetPayload(original, envelope, "VIC20CART");
        if (selector.Length == 5 && selector[4] == 0)
            return default;

        const int generic = -2; // cartridge.h CARTRIDGE_VIC20_GENERIC.
        if (selector.Length != 9 || selector[4] != 1
            || BinaryPrimitives.ReadInt32LittleEndian(selector) != generic
            || BinaryPrimitives.ReadInt32LittleEndian(selector[5..]) != generic)
            throw UnsupportedCartridge();

        var module = envelope.Modules.FirstOrDefault(entry => string.Equals(entry.Name, "GENERICCART", StringComparison.Ordinal));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        const int area = 0x9000;
        if (module is not { Major: 2, Minor: 0, Length: header + 8 + 2 * area })
            throw new InvalidDataException("The VIC-20 GENERICCART module does not carry both complete memory images.");
        var payload = original.Slice(module.Offset + header, module.Length - header);
        if (BinaryPrimitives.ReadUInt32LittleEndian(payload) != 0)
            throw UnsupportedCartridge();

        var (offset, length) = BinaryPrimitives.ReadUInt32LittleEndian(payload[4..]) switch
        {
            0x10 => (0, 0x2000), // BLK5.
            0x06 => (0x2000, 0x4000), // BLK1 and BLK2.
            0x0E => (0x2000, 0x6000), // BLK1, BLK2 and BLK3.
            _ => throw UnsupportedCartridge()
        };
        return ImmutableArray.Create(payload.Slice(8 + area + offset, length));

        static ViceSnapshotCompatibilityException UnsupportedCartridge() =>
            new(ViceSnapshotErrorCode.ManagedValidationFailed, "The VIC-20 snapshot cartridge is outside the supported standard ROM layouts.");
    }

    /// <summary>Load with the selected model and require the exported board clock to match MAINCPU.</summary>
    internal ValueTask<StagedState> ReadAsync(PreparedInput input, ViceMachineModel model, CancellationToken cancellationToken)
        => _stager.ReadAsync(ViceMachineKind.Vic20, model, input.Bytes,
            native => RequireRuntime(native).PrepareSnapshot(input.DriveNoneMask),
            native =>
            {
                var board = RequireRuntime(native).ReadSnapshotBoard(
                    input.Envelope.Modules.Any(module => string.Equals(module.Name, "VIC20ROM", StringComparison.Ordinal)));
                if (board.Pipeline.Clk != input.Clock)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                        "The staged VIC-20 board clock differs from the saved MAINCPU clock.");
                if (board.TapePort.Active != (input.TapePort.Active != 0) || board.TapePort.Device != input.TapePort.Device)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                        "The loaded VIC-20 tape selector differs from the saved TAPEPORT module.");
                var (visible, banks) = DetachDrawBanks(input, board.Video.Aux);
                return new StagedState(input,
                    board with { IrqPendingDeadline = input.IrqPendingDeadline, Video = board.Video with { DrawBanks = banks } },
                    visible);
            }, cancellationToken);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-03. Check both raster allocations
    /// before the native reader reallocates and reads the file-provided dimensions.
    /// </summary>
    private static RasterFields ReadRasterFields(ReadOnlySpan<byte> video)
    {
        if (video.Length < RasterPixelsOffset)
            throw new InvalidDataException("The VIC-I snapshot has no raster header.");
        var header = video[RasterHeaderOffset..];
        int line = BinaryPrimitives.ReadInt32LittleEndian(header);
        int width = BinaryPrimitives.ReadInt32LittleEndian(header[sizeof(int)..]);
        int height = BinaryPrimitives.ReadInt32LittleEndian(header[(2 * sizeof(int))..]);
        int pitch = BinaryPrimitives.ReadInt32LittleEndian(header[(3 * sizeof(int))..]);
        if (width is <= 0 or > 8192 || height is <= 0 or > 1024 || pitch != width || line < 0 || line > height)
            throw new InvalidDataException("The VIC-I snapshot has invalid raster dimensions or scan position.");

        // raster.c:raster_calculate_padding_size. Two rows surround each end of the draw field.
        int fieldLength = width * (height + 4);
        if (video.Length != RasterPixelsOffset + 2 * fieldLength + sizeof(int))
            throw new InvalidDataException("The VIC-I draw fields disagree with the module size.");
        int field = BinaryPrimitives.ReadInt32LittleEndian(video[^sizeof(int)..]);
        return new(width, height, line, fieldLength, field & 1);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Combine the saved draw fields
    /// with the loaded geometry using VICE's normal viewport crop.
    /// </summary>
    private static (ImmutableArray<byte> Visible, Mos6561.NativeDrawBanks Banks)
        DetachDrawBanks(PreparedInput input, Vic20NativeVideoAux aux)
    {
        var raster = input.Raster;
        if (aux.DrawWidth != raster.Width || aux.DrawHeight != raster.Height || aux.DrawPitch != raster.Width
            || aux.RasterDrawLine != (uint)raster.DrawLine || aux.DrawField != raster.ActiveField
            || aux.CanvasWidth <= 0 || aux.ScreenWidth < aux.CanvasWidth
            || aux.OffscreenLeft < 0 || aux.OffscreenLeft > raster.Width - aux.ScreenWidth
            || aux.FirstLine < 0 || aux.LastLine < aux.FirstLine || aux.LastLine > raster.Height
            || aux.ScreenHeight <= 0 || aux.ScreenHeight > raster.Height || aux.GraphicsX < 0
            || aux.GraphicsX > aux.ScreenWidth || aux.GraphicsWidth < 0 || aux.GraphicsWidth > raster.Width)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                "The loaded VIC-I viewport cannot be projected from the saved raster fields.");

        int firstX = Mos6561.ComputeViewportFirstX(aux.GraphicsX, aux.GraphicsWidth, aux.CanvasWidth,
            aux.ScreenWidth, gfxAreaMoves: true) + aux.OffscreenLeft;
        int visibleRows = aux.LastLine - aux.FirstLine + 1;
        var visible = new byte[aux.CanvasWidth * visibleRows];
        var video = GetPayload(input.Bytes.AsSpan(), input.Envelope, "VIC-I");
        int fieldStart = RasterPixelsOffset + raster.FieldLength * raster.ActiveField + 2 * raster.Width;
        int copyRows = Math.Clamp(aux.ScreenHeight - aux.FirstLine, 0, visibleRows);
        for (int row = 0; row < copyRows; row++)
            video.Slice(fieldStart + (aux.FirstLine + row) * raster.Width + firstX, aux.CanvasWidth)
                .CopyTo(visible.AsSpan(row * aux.CanvasWidth));
        var layout = new Mos6561.NativeDrawLayout(raster.Width, raster.Height, aux.ScreenWidth,
            aux.OffscreenLeft, aux.FirstLine, aux.LastLine);
        var even = ImmutableArray.Create(video.Slice(RasterPixelsOffset, raster.FieldLength));
        var odd = ImmutableArray.Create(video.Slice(RasterPixelsOffset + raster.FieldLength, raster.FieldLength));
        return (ImmutableArray.Create(visible.AsSpan()),
            new Mos6561.NativeDrawBanks(layout, raster.DrawLine, raster.ActiveField, raster.ActiveField, even, odd));
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Pinned vic20memsnapshot.c uses bit 5 for BLK5.
    /// Translate it to the managed contiguous mask and check each RAM block's length.
    /// </summary>
    private static Vic20NativeMemory ReadMemoryHeader(ReadOnlySpan<byte> memory)
    {
        byte config = memory[0];
        const byte blks1235 = 0x2e;
        const byte valid = blks1235 | 1;
        int size = 4 + 0x1400 + ((config & 1) != 0 ? 0x0c00 : 0)
            + System.Numerics.BitOperations.PopCount((uint)(config & blks1235)) * 0x2000;
        if ((config & ~valid) != 0 || memory.Length != size)
            throw new InvalidDataException("The saved VIC-20 RAM mask disagrees with the VIC20MEM payload length.");
        return new((Vic20RamBlocks)((config & 0x0f) | ((config & 0x20) >> 1)), memory[1], memory[2], memory[3]);
    }

    /// <summary>Copy pinned keyboard.c's 16 row and eight reverse-column words.</summary>
    private static ImmutableArray<uint> ReadKeyboardWords(ReadOnlySpan<byte> bytes, int count)
    {
        var words = ImmutableArray.CreateBuilder<uint>(count);
        for (int index = 0; index < count; index++)
            words.Add(BinaryPrimitives.ReadUInt32LittleEndian(bytes[(index * sizeof(uint))..]));
        return words.MoveToImmutable();
    }

    /// <summary>Read a required payload within the validated xvic envelope.</summary>
    private static ReadOnlySpan<byte> GetPayload(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope, string name)
    {
        var module = envelope.Modules.Single(item => string.Equals(item.Name, name, StringComparison.Ordinal));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        return original.Slice(module.Offset + header, module.Length - header);
    }

    private static IVic20NativeSnapshotRuntime RequireRuntime(IViceNative native) =>
        native as IVic20NativeSnapshotRuntime
        ?? throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable,
            "The acquired VICE runtime cannot export a VIC-20 continuation.");
}
