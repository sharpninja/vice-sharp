using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Vic;

public sealed partial class Mos6561
{
    /// <summary>
    /// 2026-11-27, FR-VIC20-001 ac-vici-light-pen-latches. Pinned vic.c initializes
    /// the latches once. Register stores and warm chip reset leave them alone.
    /// </summary>
    private LightPenCheckpoint _lightPen = new(false, false, 87, 234, 1, null);

    /// <summary>2026-11-27, ac-vici-light-pen-latches. Retain the pin and saved trigger separately from X/Y.</summary>
    internal readonly record struct LightPenCheckpoint(bool Low, bool Triggered, byte X, byte Y, byte Extra,
        ulong? ClocksUntilTrigger);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Remaining state outside the diagnostic video capture.</summary>
    internal readonly record struct RasterPipelineCheckpoint(byte ScreenLatch, int BufferOffset, int PendingColumns,
        int XStart, int XStop, int DisplayColumns, int DisplayRows, LightPenCheckpoint LightPen,
        bool InterlaceEnabled = false, bool InterlaceSecondField = false, int FieldHeight = 0, ulong FrameStart = 0);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Install the validated
    /// pipeline, the visible rows from the saved raster, and VICE's reopened sound state.
    /// 2026-12-22, ac-vic20-native-interlace-raster-resume. Preserve saved NTSC field state and effective height.
    /// </summary>
    internal void AdoptNativeSnapshot(Vic20VideoLockstepState video, RasterPipelineCheckpoint pipeline,
        ReadOnlySpan<byte> visibleRaster, NativeDrawBanks? drawBanks = null)
    {
        RestoreRasterPipeline(video, pipeline);
        _nativeDrawCanvas = drawBanks is null ? null : new NativeDrawCanvas(drawBanks);
        visibleRaster.CopyTo(_indexFrameBuffer);
        for (int index = 0; index < _indexFrameBuffer.Length; index++)
        {
            byte entry = _indexFrameBuffer[index];
            WritePixel(_frameBuffer, index * 4, Palette[entry < Palette.Length ? entry : 0]);
        }

        // vic-snapshot.c closes sound, undumps $900a-$900e, and rebases sound.c's
        // clock to MAINCPU. Reopening uses these registers with a clean oscillator.
        _sound.RestartFromNativeRegisters(_audioSampleRate, _audioCyclesPerSecond, _regs);
        _audioSampleBufferLength = 0;
        _pendingAudioCycles = 0;
        _lastAudioSample = 0;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-03. Restore the old raster and audio without publishing them.</summary>
    internal Action CaptureNativeSnapshotRollback()
    {
        var video = CaptureVideoLockstepState();
        var pipeline = new RasterPipelineCheckpoint(_vbuf, _bufOffset, _pendingTextCols, _displayXStart,
            _displayXStop, _columns, _rows, _lightPen,
            _interlaceEnabled, _interlaceSecondField, _totalLines, _frameStartClock);
        var frame = _frameBuffer.ToArray();
        var indices = _indexFrameBuffer.ToArray();
        // Native apply creates a new canvas. Keep the former banks without copying them.
        var previousDrawCanvas = _nativeDrawCanvas;
        // Native install discards the active buffer length without overwriting the samples.
        var audio = (_audioSampleBufferLength, _pendingAudioCycles, _lastAudioSample);
        var restoreSound = _sound.CaptureNativeSnapshotRollback();
        return () =>
        {
            RestoreRasterPipeline(video, pipeline);
            frame.CopyTo(_frameBuffer, 0);
            indices.CopyTo(_indexFrameBuffer, 0);
            _nativeDrawCanvas = previousDrawCanvas;
            (_audioSampleBufferLength, _pendingAudioCycles, _lastAudioSample) = audio;
            restoreSound();
        };
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Adopt the raster pipeline without issuing register writes.</summary>
    private void RestoreRasterPipeline(Vic20VideoLockstepState video, RasterPipelineCheckpoint pipeline)
    {
        _rasterLine = video.RasterLine;
        _cycleInLine = video.RasterCycle;
        _area = (VicArea)video.Area;
        _fetchState = (FetchState)video.FetchState;
        _textCols = video.TextCols;
        _textLines = video.TextLines;
        _ycounter = video.YCounter;
        _rowCounter = video.RowCounter;
        _blankThisLine = video.BlankThisLine != 0;
        _lineWasBlank = video.LineWasBlank != 0;
        _charHeight = video.CharHeight;
        _memptr = video.Memptr;
        _memptrInc = video.MemptrInc;
        _vbuf = pipeline.ScreenLatch;
        _bufOffset = pipeline.BufferOffset;
        _pendingTextCols = pipeline.PendingColumns;
        _displayXStart = pipeline.XStart;
        _displayXStop = pipeline.XStop;
        _columns = pipeline.DisplayColumns;
        _rows = pipeline.DisplayRows;
        _lightPen = pipeline.LightPen;
        _frameStartClock = pipeline.FrameStart;
        _interlaceEnabled = pipeline.InterlaceEnabled;
        _interlaceSecondField = pipeline.InterlaceSecondField;
        _totalLines = pipeline.FieldHeight > 0 ? pipeline.FieldHeight : _nominalTotalLines;
        video.Regs.AsSpan().CopyTo(_regs);
        video.Cbuf.AsSpan().CopyTo(_cbuf);
        video.Gbuf.AsSpan().CopyTo(_gbuf);
    }

    /// <summary>
    /// 2026-11-28, FR-VIC20-001 ac-vici-via1-pa5-pen-schedule.
    /// A low input schedules the next clock, and release preserves that pulse.
    /// </summary>
    internal void SetLightPenInput(bool low)
    {
        _lightPen = _lightPen with { Low = low };
        if (!low)
            return;
        _lightPen = _lightPen with
        {
            ClocksUntilTrigger = 1,
            Extra = _rasterLine == _totalLines - 1 && _cycleInLine == _cyclesPerLine - 2
                ? (byte)0 : _lightPen.Extra
        };
    }

    /// <summary>2026-11-27, FR-VIC20-001 ac-vici-light-pen-latches. Restore and advance the stock scheduled latch.</summary>
    private void TickLightPen()
    {
        if (_lightPen.ClocksUntilTrigger is { } delay)
            _lightPen = _lightPen with { ClocksUntilTrigger = delay - 1 };
        if (_rasterLine == 0 && _cycleInLine == 1)
        {
            _lightPen = _lightPen with { Triggered = false };
            if (_lightPen.Low)
                _lightPen = _lightPen with { ClocksUntilTrigger = 1 };
        }
        if (_lightPen.ClocksUntilTrigger != 0)
            return;

        _lightPen = _lightPen with { ClocksUntilTrigger = null };
        if (_lightPen.Triggered)
            return;
        _lightPen = _lightPen with { Triggered = true };
        if (_rasterLine == _totalLines - 1 && _cycleInLine > 1)
            return;
        int x = 2 * ((_cycleInLine + 1) % _cyclesPerLine) + _lightPen.Extra;
        _lightPen = _lightPen with { X = (byte)(x | 1), Y = (byte)(_rasterLine / 2), Extra = 1 };
    }
}
