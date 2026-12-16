using System.Runtime.InteropServices;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Runs the 1764's four REC transfer operations on grants from the machine.
/// The caller supplies host DMA mapping and enforces CPU and VIC-II arbitration.
/// 2026-11-26, FR-REU1764-STASH-001 ac-stash, FR-REU1764-FETCH-001 ac-fetch,
/// FR-REU1764-SWAP-001 ac-swap and FR-REU1764-VERIFY-001 ac-equal/ac-mismatch.
/// </summary>
internal sealed class Reu1764Dma(byte[] ram, Func<ushort, byte> readHost, Action<ushort, byte> writeHost)
{
    private const int AddressMask = 0x7ffff;
    private const byte EndOfBlock = 0x40;
    private const byte VerifyError = 0x20;
    private byte _mode;
    private byte _swapByte;
    private int _hostStep;
    private int _expansionStep;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Preserve the next DMA operation and both data latches.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Checkpoint(Reu1764DmaPhase Phase, byte Command, ushort HostAddress,
        int ExpansionAddress, int Remaining, byte StatusBits, byte FloatingBus, byte Mode, byte SwapByte,
        int HostStep, int ExpansionStep);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Capture the transfer at its next grant boundary.</summary>
    internal Checkpoint CaptureCheckpoint() => new(Phase, Command, HostAddress, ExpansionAddress, Remaining,
        StatusBits, FloatingBus, _mode, _swapByte, _hostStep, _expansionStep);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Resume the saved phase without repeating its predecessor.</summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        Phase = state.Phase;
        Command = state.Command;
        HostAddress = state.HostAddress;
        ExpansionAddress = state.ExpansionAddress;
        Remaining = state.Remaining;
        StatusBits = state.StatusBits;
        FloatingBus = state.FloatingBus;
        _mode = state.Mode;
        _swapByte = state.SwapByte;
        _hostStep = state.HostStep;
        _expansionStep = state.ExpansionStep;
    }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-command. The phase awaiting a grant.</summary>
    public Reu1764DmaPhase Phase { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-command. The latched command, with its completion bits.</summary>
    public byte Command { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. The current 16-bit host cursor.</summary>
    public ushort HostAddress { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. The current 19-bit REC cursor.</summary>
    public int ExpansionAddress { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length. The remaining byte count.</summary>
    public int Remaining { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-VERIFY-001 ac-mismatch. The newly set status bits for this transfer.</summary>
    public byte StatusBits { get; private set; }

    /// <summary>2026-11-26, FR-REU1764-FETCH-001 ac-fetch. The 1764's persistent floating-bus latch.</summary>
    public byte FloatingBus { get; private set; } = 0xff;

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-command. A detached device stops driving transfers.</summary>
    public void Stop() => Phase = Reu1764DmaPhase.Inactive;

    /// <summary>
    /// 2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap/ac-length and FR-REU1764-BUS-001 ac-command.
    /// Capture the current REC parameters at the first device-owned clock.
    /// </summary>
    /// <param name="command">Command byte selecting one of the four transfer modes.</param>
    /// <param name="hostAddress">Starting C64 DMA address.</param>
    /// <param name="expansionAddress">Starting REC address with bank bits.</param>
    /// <param name="length">Programmed transfer length. Zero denotes 65,536 bytes.</param>
    /// <param name="addressControl">REC fixed-address bits in their register positions.</param>
    public void Begin(byte command, ushort hostAddress, int expansionAddress, ushort length, byte addressControl)
    {
        Command = command;
        _mode = (byte)(command & 3);
        HostAddress = hostAddress;
        ExpansionAddress = expansionAddress & AddressMask;
        Remaining = length == 0 ? 0x10000 : length;
        _hostStep = (addressControl & 0x80) == 0 ? 1 : 0;
        _expansionStep = (addressControl & 0x40) == 0 ? 1 : 0;
        StatusBits = 0;
        Phase = _mode == 1 ? Reu1764DmaPhase.Write : Reu1764DmaPhase.Read;
    }

    /// <summary>
    /// Consume a granted transfer phase. A pending verify lookahead runs at
    /// the current boundary before clocked transfers resume.
    /// 2026-11-26, FR-REU1764-STASH-001 ac-stash, FR-REU1764-FETCH-001 ac-fetch,
    /// FR-REU1764-SWAP-001 ac-swap and FR-REU1764-VERIFY-001 ac-equal/ac-mismatch.
    /// </summary>
    public void Advance()
    {
        switch (Phase)
        {
            case Reu1764DmaPhase.Read:
                ReadPhase();
                break;
            case Reu1764DmaPhase.Write:
                WritePhase();
                break;
            case Reu1764DmaPhase.VerifyExtraClock:
                if (Remaining == 1)
                    Phase = Reu1764DmaPhase.VerifyLookahead;
                else
                    End(VerifyError);
                break;
            case Reu1764DmaPhase.VerifyLookahead:
                bool matches = ReadExpansion() == readHost(HostAddress);
                End(matches ? (byte)(VerifyError | EndOfBlock) : VerifyError);
                break;
        }
    }

    /// <summary>2026-11-26, FR-REU1764-STASH-001 ac-stash, FR-REU1764-SWAP-001 ac-swap and FR-REU1764-VERIFY-001 ac-mismatch. Execute the source-ordered read operations.</summary>
    private void ReadPhase()
    {
        if (_mode == 0)
        {
            var value = readHost(HostAddress);
            StoreExpansion(value);
            AdvanceAddresses();
            if (Remaining == 0)
            {
                FloatingBus = value;
                End(EndOfBlock);
            }
        }
        else if (_mode == 2)
        {
            _swapByte = ReadExpansion();
            StoreExpansion(readHost(HostAddress));
            Phase = Reu1764DmaPhase.Write;
        }
        else
        {
            bool matches = ReadExpansion() == readHost(HostAddress);
            AdvanceAddresses();
            if (Remaining == 0)
                End(matches ? EndOfBlock : (byte)(EndOfBlock | VerifyError));
            else if (!matches)
                Phase = Reu1764DmaPhase.VerifyExtraClock;
        }
    }

    /// <summary>2026-11-26, FR-REU1764-FETCH-001 ac-fetch and FR-REU1764-SWAP-001 ac-swap. Deliver the data selected by the current phase.</summary>
    private void WritePhase()
    {
        var value = _swapByte;
        if (_mode == 1)
            FloatingBus = value = ReadExpansion();
        writeHost(HostAddress, value);
        AdvanceAddresses();

        if (Remaining == 0)
        {
            if (_mode == 1)
                FloatingBus = ReadExpansion();
            End(EndOfBlock);
        }
        else if (_mode == 2)
            Phase = Reu1764DmaPhase.Read;
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. Undecoded addresses read the floating latch.</summary>
    private byte ReadExpansion() =>
        ExpansionAddress < ram.Length ? ram[ExpansionAddress] : FloatingBus;

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. Discard writes in the unbacked banks.</summary>
    private void StoreExpansion(byte value)
    {
        if (ExpansionAddress < ram.Length)
            ram[ExpansionAddress] = value;
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap/ac-length. Count one completed byte and advance independent cursors.</summary>
    private void AdvanceAddresses()
    {
        HostAddress = unchecked((ushort)(HostAddress + _hostStep));
        ExpansionAddress = (ExpansionAddress + _expansionStep) & AddressMask;
        Remaining--;
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length and FR-REU1764-VERIFY-001 ac-mismatch. Preserve the native final count convention.</summary>
    private void End(byte status)
    {
        if (Remaining == 0)
            Remaining = 1;
        StatusBits = status;
        Command = (byte)((Command & 0x7f) | 0x10);
        Phase = Reu1764DmaPhase.Inactive;
    }
}
