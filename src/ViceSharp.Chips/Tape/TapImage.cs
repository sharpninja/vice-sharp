namespace ViceSharp.Chips.Tape;

public sealed class TapImage
{
    private static readonly byte[] Header = "C64-TAPE-RAW"u8.ToArray();
    private readonly byte[] _header;
    private byte[] _pulseData;
    private int _pulseDataLength;

    private TapImage(byte[] header, byte[] pulseData)
    {
        _header = header;
        _pulseData = pulseData;
        _pulseDataLength = pulseData.Length;
    }

    public byte Version => _header[12];

    public int PulseDataLength => _pulseDataLength;

    /// <summary>2026-11-28, ac-native-tape-record-write-pin. The current logical pulse stream, excluding spare capacity.</summary>
    internal ReadOnlySpan<byte> PulseData => _pulseData.AsSpan(0, _pulseDataLength);

    public static bool TryAttach(ReadOnlySpan<byte> imageData, out TapImage? image)
    {
        image = null;

        if (imageData.Length < 20 || !imageData[..Header.Length].SequenceEqual(Header))
        {
            return false;
        }

        var version = imageData[12];
        if (version > 1)
        {
            return false;
        }

        var declaredLength = imageData[16]
            | (imageData[17] << 8)
            | (imageData[18] << 16)
            | (imageData[19] << 24);

        if (declaredLength < 0 || imageData.Length - 20 != declaredLength)
        {
            return false;
        }

        image = new TapImage(imageData[..20].ToArray(), imageData[20..].ToArray());
        return true;
    }

    /// <summary>2026-11-26, FR-TAP-002 ac-02. Create the live pulse reader with the pinned default zero-gap delay.</summary>
    public TapPulseReader CreatePulseReader() => CreatePulseReader(TapPulseReader.DefaultZeroGapDelay);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Use the saved datasette delay.</summary>
    internal TapPulseReader CreatePulseReader(int zeroGapDelay) => new(this, zeroGapDelay);

    /// <summary>
    /// 2026-11-28, ac-native-tape-record-write-pin. Overwrite at the current
    /// tape position and extend the logical payload only if the write reaches past it.
    /// </summary>
    internal int RecordBytes(int offset, ReadOnlySpan<byte> pulse)
    {
        int end = checked(offset + pulse.Length);
        if (end > _pulseData.Length)
        {
            int grown = (int)Math.Min(Array.MaxLength, Math.Max((long)_pulseData.Length * 2, end));
            Array.Resize(ref _pulseData, grown);
        }
        pulse.CopyTo(_pulseData.AsSpan(offset));
        _pulseDataLength = Math.Max(_pulseDataLength, end);
        return end;
    }

    /// <summary>
    /// 2026-11-28, ac-native-tape-record-write-pin. Rebuild the saved TAP header and current logical payload.
    /// </summary>
    public byte[] ToImageBytes()
    {
        var buffer = new byte[20 + _pulseDataLength];
        _header.CopyTo(buffer, 0);
        var length = _pulseDataLength;
        buffer[16] = (byte)length;
        buffer[17] = (byte)(length >> 8);
        buffer[18] = (byte)(length >> 16);
        buffer[19] = (byte)(length >> 24);
        PulseData.CopyTo(buffer.AsSpan(20));
        return buffer;
    }
}
