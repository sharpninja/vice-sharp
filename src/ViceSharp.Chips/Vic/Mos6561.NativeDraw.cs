using System.Collections.Immutable;

namespace ViceSharp.Chips.Vic;

public sealed partial class Mos6561
{
    private NativeDrawCanvas? _nativeDrawCanvas;

    /// <summary>Transfer the physical line to the resumed draw bank and return the independent draw cursor.</summary>
    /// <remarks>2026-12-22, FR-VIC20-001 ac-vici-native-unpainted-raster-span. Preserve and display the open span of an unblanked line with no fetched characters.</remarks>
    private int DrawNativeRasterLine(int rasterLine)
    {
        if (_nativeDrawCanvas is not { } canvas)
            return rasterLine;

        int unpaintedStart = 0;
        int unpaintedEnd = 0;
        if (!_lineWasBlank && _textCols == 0)
        {
            int width = Math.Min(_lineBufferWidth, canvas.ScreenWidth);
            unpaintedStart = Math.Clamp(_displayXStart, 0, width);
            unpaintedEnd = Math.Clamp(_displayXStop, unpaintedStart, width);
        }

        int drawLine = canvas.DrawLine(_totalLines, _indexLineBuffer, unpaintedStart, unpaintedEnd);
        if (drawLine >= 0)
        {
            for (int x = unpaintedStart; x < unpaintedEnd; x++)
                FillRow(_lineBuffer, x * 4, 1, Palette[_indexLineBuffer[x] & 0x0F]);
        }
        return drawLine;
    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-draw-banks. Pinned padded raster allocation and visible bounds.</summary>
    internal sealed record NativeDrawLayout(int Pitch, int Height, int ScreenWidth, int OffscreenLeft, int FirstLine, int LastLine);

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Detach both pixel banks and distinguish the saved selector from the write pointer.</summary>
    internal sealed record NativeDrawBanks(NativeDrawLayout Layout, int Cursor, int Selector, int WriteBank,
        ImmutableArray<byte> Even, ImmutableArray<byte> Odd);

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Copy paused banks and their independent draw state.</summary>
    internal NativeDrawBanks? CaptureNativeDrawBanks() => _nativeDrawCanvas?.Capture();

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Continue raster.c and raster-line.c drawing independently of the chip line counter.</summary>
    private sealed class NativeDrawCanvas(NativeDrawBanks initial)
    {
        private readonly NativeDrawLayout _layout = initial.Layout;
        private readonly byte[] _even = initial.Even.ToArray();
        private readonly byte[] _odd = initial.Odd.ToArray();
        private int _cursor = initial.Cursor;
        private int _selector = initial.Selector;
        private int _writeBank = initial.WriteBank;
        private bool _interlaced;

        /// <summary>Return the physical screen width of the resumed draw bank.</summary>
        internal int ScreenWidth => _layout.ScreenWidth;

        /// <summary>Keep the physical draw bank selected until the pinned end-of-frame refresh path switches it.</summary>
        internal void SetInterlace(bool interlaced, bool secondField)
        {
            _interlaced = interlaced;
            _selector = secondField ? 1 : 0;
        }

        /// <summary>Reset the canvas cursor and selectors as raster_reset does, preserving the allocations and write pointer.</summary>
        internal void Reset()
        {
            _cursor = 0;
            SetInterlace(interlaced: false, secondField: false);
        }

        /// <summary>Write one visible physical line, advance the draw cursor, then apply the canvas end-of-frame handoff.</summary>
        /// <remarks>2026-12-22, FR-VIC20-001 ac-vici-native-unpainted-raster-span. Retain saved pixels in an open span that the pinned VIC-I renderer did not paint.</remarks>
        internal int DrawLine(int screenHeight, Span<byte> pixels, int unpaintedStart, int unpaintedEnd)
        {
            int lowerBorder = _layout.LastLine - screenHeight;
            int row = _cursor;
            bool visible = row >= _layout.FirstLine && row <= _layout.LastLine;
            if (lowerBorder >= 0 && row <= lowerBorder && row < _layout.FirstLine)
            {
                row += screenHeight;
                visible = true;
            }

            if (visible)
            {
                var bank = _writeBank == 0 ? _even : _odd;
                // raster_calculate_padding_size places two guard rows before the unpadded buffer.
                int destination = (row + 2) * _layout.Pitch + _layout.OffscreenLeft;
                var drawLine = bank.AsSpan(destination, _layout.ScreenWidth);
                if (unpaintedStart < unpaintedEnd)
                {
                    int length = unpaintedEnd - unpaintedStart;
                    drawLine.Slice(unpaintedStart, length)
                        .CopyTo(pixels.Slice(unpaintedStart, length));
                }
                pixels[.._layout.ScreenWidth].CopyTo(drawLine);
            }

            _cursor++;
            if (_cursor == screenHeight)
                _cursor = 0;
            if ((lowerBorder < 0 && _cursor == 0) || (lowerBorder >= 0 && _cursor == lowerBorder + 1))
                _writeBank = _interlaced ? _selector : 0;

            return visible ? row : -1;
        }

        /// <summary>Return isolated full banks including guard rows and offscreen columns.</summary>
        internal NativeDrawBanks Capture() =>
            new(_layout, _cursor, _selector, _writeBank, ImmutableArray.Create(_even.AsSpan()), ImmutableArray.Create(_odd.AsSpan()));
    }
}
