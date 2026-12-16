using System.Collections.Immutable;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Holds the 1764 RAM Expansion Controller's CPU-visible registers. The board
/// supplies the IO2 mapping and the peripheral owns transfer and IRQ side effects.
/// 2026-11-26, FR-REU1764-REGISTERS-001 ac-io2, ac-reset and ac-latches.
/// Match pinned VICE reu.c:602, 868 and 927 for register values and masks.
/// </summary>
internal sealed class Reu1764RegisterFile
{
    private readonly byte[] _values = new byte[11];
    private readonly byte[] _addressShadows = new byte[9];

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Preserve visible registers and their separate reload latches.</summary>
    internal sealed record Checkpoint(ImmutableArray<byte> Values, ImmutableArray<byte> AddressShadows);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Capture registers without decoding an IO2 read.</summary>
    internal Checkpoint CaptureCheckpoint() => new(ImmutableArray.CreateRange(_values), ImmutableArray.CreateRange(_addressShadows));

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Restore both files without command or status side effects.</summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        state.Values.AsSpan().CopyTo(_values);
        state.AddressShadows.AsSpan().CopyTo(_addressShadows);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply.
    /// Rebuild the shadow pairs like the native REU reader, preserving the exported readable status.
    /// </summary>
    internal void RestoreNativeSnapshot(ReadOnlySpan<byte> registers)
    {
        for (int index = 1; index < _values.Length; index++)
            Store(index, registers[index]);
        _values[0] = registers[0];
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Initialize the register file.</summary>
    public Reu1764RegisterFile() => Reset();

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Restore the 256 KiB REC register defaults.</summary>
    public void Reset()
    {
        Array.Clear(_values);
        _values[0x00] = 0x10;
        _values[0x01] = 0x10;
        _values[0x07] = 0xff;
        _values[0x08] = 0xff;
        _values[0x09] = 0x1f;
        _values[0x0a] = 0x3f;
        Array.Copy(_values, _addressShadows, _addressShadows.Length);
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-REGISTERS-001 ac-io2 and ac-latches.
    /// Read the decoded REC offset without side effects.
    /// </summary>
    /// <param name="offset">REC register index, after board address decode.</param>
    /// <returns>The stored register value, or $FF for an unused index.</returns>
    public byte Peek(int offset) => offset switch
    {
        0x06 => (byte)(_values[0x06] | 0xf8),
        >= 0 and <= 0x0a => _values[offset],
        _ => 0xff
    };

    /// <summary>
    /// 2026-11-26, FR-REU1764-REGISTERS-001 ac-io2 and ac-latches.
    /// Store a decoded REC register and apply its writable and fixed masks.
    /// </summary>
    /// <param name="offset">REC register index, after board address decode.</param>
    /// <param name="value">Byte driven by the host.</param>
    public void Store(int offset, byte value)
    {
        switch (offset)
        {
            case 0x06:
                _values[offset] = _addressShadows[offset] = (byte)(value & 0x07);
                break;
            case 0x09:
                _values[offset] = (byte)(value | 0x1f);
                break;
            case 0x0a:
                _values[offset] = (byte)(value | 0x3f);
                break;
            case 0x01:
                _values[offset] = value;
                break;
            case 0x02 or 0x04 or 0x07:
                StoreAddressByte(offset, offset + 1, value);
                break;
            case 0x03 or 0x05 or 0x08:
                StoreAddressByte(offset, offset - 1, value);
                break;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-REGISTERS-001 ac-latches. In the native REC,
    /// writing one byte of a pair reloads the other byte from its shadow.
    /// </summary>
    private void StoreAddressByte(int offset, int other, byte value)
    {
        _values[offset] = _addressShadows[offset] = value;
        _values[other] = _addressShadows[other];
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-ADDRESS-001 ac-length and FR-REU1764-BUS-001 ac-command.
    /// Publish the DMA result and accumulate only the new completion status flags.
    /// </summary>
    /// <param name="dma">The completed transfer.</param>
    public void PublishTransferResult(Reu1764Dma dma)
    {
        _values[1] = dma.Command;
        _values[0] |= dma.StatusBits;

        if ((dma.Command & 0x20) != 0)
        {
            Array.Copy(_addressShadows, 2, _values, 2, 7);
            return;
        }

        _values[2] = (byte)dma.HostAddress;
        _values[3] = (byte)(dma.HostAddress >> 8);
        _values[4] = (byte)dma.ExpansionAddress;
        _values[5] = (byte)(dma.ExpansionAddress >> 8);
        _values[6] = (byte)(dma.ExpansionAddress >> 16);
        _values[7] = (byte)dma.Remaining;
        _values[8] = (byte)(dma.Remaining >> 8);
    }

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-ack. Clear EOB, verify and IRQ pending on status read.</summary>
    public void AcknowledgeStatus() => _values[0] &= 0x1f;

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-masks. Latch the REU interrupt pending bit.</summary>
    public void SignalInterrupt() => _values[0] |= 0x80;
}
