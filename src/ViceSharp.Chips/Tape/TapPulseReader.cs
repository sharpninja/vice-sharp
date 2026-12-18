namespace ViceSharp.Chips.Tape;

public sealed class TapPulseReader
{
    // VICE datasette/datasette.h: TAP_ZERO_GAP_DELAY_DEFAULT.
    internal const int DefaultZeroGapDelay = 2500;

    private readonly TapImage _image;
    private readonly int _zeroGapDelay;
    private int _offset;

    /// <summary>2026-11-26, FR-TAP-002 ac-02. Keep the live decoder's per-device zero-gap resource.</summary>
    internal TapPulseReader(TapImage image, int zeroGapDelay)
    {
        _image = image;
        _zeroGapDelay = zeroGapDelay;
    }

    /// <summary>
    /// 2026-11-26, FR-TAP-002 ac-02 and TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Decode the next live tape interval.
    /// 2026-11-28, FR-TAP-002 ac-v1-live-extension-cursor. Use the saved delay for a zero extension, and leave the cursor at a truncated marker.
    /// </summary>
    public bool TryReadNextPulse(out int cycles)
    {
        cycles = 0;
        var pulseData = _image.PulseData;

        if (_offset >= pulseData.Length)
        {
            return false;
        }

        var value = pulseData[_offset];
        if (value != 0)
        {
            _offset++;
            cycles = value * 8;
            return true;
        }

        if (_image.Version == 0)
        {
            _offset++;
            cycles = _zeroGapDelay;
            return cycles > 0;
        }

        if (pulseData.Length - _offset < 4)
        {
            return false;
        }

        cycles = pulseData[_offset + 1]
            | (pulseData[_offset + 2] << 8)
            | (pulseData[_offset + 3] << 16);
        _offset += 4;
        if (cycles == 0)
            cycles = _zeroGapDelay;
        return cycles > 0;
    }

    /// <summary>
    /// Reset the pulse cursor to the start of the pulse data, equivalent to
    /// rewinding the tape to position zero.
    /// </summary>
    public void Rewind()
    {
        _offset = 0;
    }

    /// <summary>Byte cursor in the pulse data. VICE stores the tape image position.</summary>
    public int Offset => _offset;

    /// <summary>Puts the cursor back. Does not re-read the pulses in front of it.</summary>
    public void RestoreOffset(int offset)
    {
        if (offset < 0)
            offset = 0;
        if (offset > _image.PulseDataLength)
            offset = _image.PulseDataLength;
        _offset = offset;
    }

    /// <summary>
    /// Try to position the cursor at the given pulse index by iterating
    /// pulses from the start. Returns false if the index is negative or
    /// exceeds the pulse count; on failure the cursor is left unchanged.
    /// </summary>
    public bool TrySeekToPulse(int pulseIndex)
    {
        if (pulseIndex < 0)
        {
            return false;
        }

        var saved = _offset;
        _offset = 0;

        for (var i = 0; i < pulseIndex; i++)
        {
            if (!TryReadNextPulse(out _))
            {
                _offset = saved;
                return false;
            }
        }

        return true;
    }
}
