using System.Collections.Immutable;
using ViceSharp.Abstractions;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Connects a 1764 REC register file and DMA core to board-provided host memory
/// and IRQ. The board decides which master owns each clock.
/// 2026-11-26, FR-REU1764-BUS-001 ac-command/ac-cpu-grant and
/// FR-REU1764-IRQ-001 ac-masks/ac-ack.
/// </summary>
internal sealed class Reu1764Controller : IPeripheral, IInterruptSource
{
    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Physical 1764 DRAM size in bytes.</summary>
    public const int Capacity = 256 * 1024;

    private readonly Reu1764RegisterFile _registers = new();
    private readonly Reu1764Dma _dma;
    private readonly byte[] _ram;
    private readonly IInterruptLine _irq;
    private readonly Func<long> _sourceCycle;
    private bool _armed;
    private bool _requested;
    private bool _completionPending;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Capture the REC and its private backing memory.</summary>
    internal sealed record Checkpoint(ImmutableArray<byte> Ram, Reu1764RegisterFile.Checkpoint Registers,
        Reu1764Dma.Checkpoint Dma, bool IsAttached, bool Armed, bool Requested, bool CompletionPending);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Copy the REC state before applying a native snapshot.</summary>
    internal Checkpoint CaptureCheckpoint() => new(ImmutableArray.CreateRange(_ram), _registers.CaptureCheckpoint(),
        _dma.CaptureCheckpoint(), IsAttached, _armed, _requested, _completionPending);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback.
    /// Restore the original attachment and transfer without changing the board's saved interrupt line.
    /// </summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        state.Ram.AsSpan().CopyTo(_ram);
        _registers.RestoreCheckpoint(state.Registers);
        _dma.RestoreCheckpoint(state.Dma);
        IsAttached = state.IsAttached;
        _armed = state.Armed;
        _requested = state.Requested;
        _completionPending = state.CompletionPending;
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply.
    /// Install the VICE-restored idle REC without performing register writes on the emulated bus.
    /// </summary>
    internal void RestoreNativeSnapshot(ReadOnlySpan<byte> registers, ReadOnlySpan<byte> ram, byte floatingBus)
    {
        Detach();
        _registers.RestoreNativeSnapshot(registers);
        ram.CopyTo(_ram);
        _dma.RestoreCheckpoint(default(Reu1764Dma.Checkpoint) with { FloatingBus = floatingBus });
        IsAttached = true;
    }

    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-composition. Connect the optional REC to its board seams.
    /// </summary>
    /// <param name="ram">Backing memory owned by this peripheral.</param>
    /// <param name="readHost">Read from the board's DMA memory view.</param>
    /// <param name="writeHost">Write to the board's DMA memory view.</param>
    /// <param name="irq">Board IRQ line.</param>
    /// <param name="sourceCycle">Current clock for IRQ edge timestamps.</param>
    public Reu1764Controller(byte[] ram, Func<ushort, byte> readHost, Action<ushort, byte> writeHost,
        IInterruptLine irq, Func<long> sourceCycle)
    {
        if (ram.Length != Capacity)
            throw new ArgumentException("The 1764 requires exactly 256 KiB of backing RAM.", nameof(ram));

        _ram = ram;
        _dma = new Reu1764Dma(ram, readHost, writeHost);
        _irq = irq;
        _sourceCycle = sourceCycle;
        ConnectedLines = [irq];
    }

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-clock-ownership. Assign the REC its own source ID.</summary>
    public DeviceId Id => new(0x1764);

    /// <inheritdoc />
    public string Name => Metadata.Name;

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-metadata. Share the catalog's immutable metadata.</summary>
    public PeripheralMetadata Metadata => C64PeripheralCatalog.Reu1764.Metadata;

    /// <inheritdoc />
    public bool IsAttached { get; private set; }

    /// <summary>2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1 and FR-REU1764-REGISTERS-001 ac-reset. Initialize the 1764 once when it is attached.</summary>
    public void Attach()
    {
        if (IsAttached)
            return;
        PowerUp();
        Reset();
        IsAttached = true;
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-io2 and FR-REU1764-BUS-001 ac-command. End access through the detached device.</summary>
    public void Detach()
    {
        // 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-preflight. Drop a stale deferred command with the attachment.
        _armed = false;
        _requested = false;
        _completionPending = false;
        _dma.Stop();
        IsAttached = false;
    }

    /// <inheritdoc />
    public DeviceId SourceId => Id;

    /// <inheritdoc />
    public IReadOnlyList<IInterruptLine> ConnectedLines { get; }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Restore the REC register defaults.</summary>
    public void Reset() => _registers.Reset();

    /// <summary>
    /// 2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Reproduce reu.c:619-665
    /// and ram.c's deterministic 1764 DRAM pattern for unbacked power-up.
    /// </summary>
    public void PowerUp()
    {
        for (var offset = 0; offset < _ram.Length; offset++)
        {
            bool byteInverted = (((offset + 1) >> 1) & 1) != 0;
            bool stripInverted = (offset & 0x100) != 0;
            _ram[offset] = byteInverted == stripInverted ? (byte)0xff : (byte)0;
        }

        for (var bank = 0; bank < Capacity; bank += 0x10000)
        {
            if (bank < 0x20000)
            {
                InvertRam(bank + 0x2a00, 0x2a00);
                InvertRam(bank + 0x8000, 0x2c00);
                InvertRam(bank + 0xd600, 0x2a00);
            }
            else
            {
                InvertRam(bank, 0x2a00);
                InvertRam(bank + 0x5400, 0x2c00);
                InvertRam(bank + 0xac00, 0x2a00);
            }
        }
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Invert the pinned native bank subrange.</summary>
    private void InvertRam(int start, int length)
    {
        foreach (ref byte cell in _ram.AsSpan(start, length))
            cell ^= 0xff;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-IRQ-001 ac-ack and FR-REU1764-REGISTERS-001 ac-io2.
    /// Read a decoded IO2 register. Active DMA disables ordinary IO2 reads.
    /// </summary>
    /// <param name="register">Decoded REC register index.</param>
    /// <param name="peek">Indicates a side-effect-free debugger peek.</param>
    /// <param name="value">The driven value when this method returns true.</param>
    /// <returns>Whether the REC drove the data bus.</returns>
    public bool TryReadRegister(int register, bool peek, out byte value)
    {
        if (!IsAttached || (!peek && TransferInProgress))
        {
            value = 0;
            return false;
        }

        value = _registers.Peek(register);
        if (register == 0 && !peek)
        {
            _registers.AcknowledgeStatus();
            _irq.Release(this, _sourceCycle());
        }
        return true;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-command and FR-REU1764-IRQ-001 ac-masks.
    /// Apply command and IRQ mask side effects on an ordinary mapped register write.
    /// </summary>
    /// <param name="register">Decoded REC register index.</param>
    /// <param name="value">Byte driven by the host.</param>
    public void StoreRegister(int register, byte value)
    {
        if (!IsAttached || TransferInProgress)
            return;

        _registers.Store(register, value);
        if (register == 1 && (value & 0x80) != 0)
        {
            _armed = (value & 0x10) == 0;
            _requested |= !_armed;
        }
        else if (register == 9)
        {
            AssertInterruptIfEnabled(_registers.Peek(0));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-command/ac-cpu-grant.
    /// Consume the delayed command on the selected CPU write address.
    /// </summary>
    /// <returns>Whether this write requested DMA.</returns>
    public bool TriggerFromCpuWrite()
    {
        if (!IsAttached || !_armed)
            return false;

        _armed = false;
        _requested = true;
        return true;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant.
    /// Begin only when the CPU yields a readable clock, then advance the current grant.
    /// </summary>
    /// <param name="eligible">Whether the board grants this clock to the REU.</param>
    /// <returns>Whether the REU consumed this clock.</returns>
    public bool Advance(bool eligible)
    {
        if (!IsAttached)
            return false;

        if (_dma.Phase == Reu1764DmaPhase.VerifyLookahead)
        {
            FinishTransfer();
            return false;
        }

        if (!eligible)
            return false;

        if (_dma.Phase == Reu1764DmaPhase.Inactive)
        {
            if (!_requested)
                return false;
            BeginRequestedTransfer();
        }

        TransferClock();
        if (_completionPending)
            FinishTransfer();
        return true;
    }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant. The request awaits the first eligible CPU read.</summary>
    public bool Requested => _requested;

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. The next phase if a DMA is in progress.</summary>
    public Reu1764DmaPhase Phase => _dma.Phase;

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Completion waits for the final bus boundary.</summary>
    public bool CompletionPending => _completionPending || _dma.Phase == Reu1764DmaPhase.VerifyLookahead;

    private bool TransferInProgress => _dma.Phase != Reu1764DmaPhase.Inactive || _completionPending;

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant. Consume the request
    /// and latch the REC registers at the first granted read.
    /// </summary>
    public void BeginRequestedTransfer()
    {
        _requested = false;
        int expansionAddress = ReadPair(4) | ((_registers.Peek(6) & 7) << 16);
        _dma.Begin(_registers.Peek(1), ReadPair(2), expansionAddress, ReadPair(7), _registers.Peek(10));
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Perform the current
    /// granted transfer phase, deferring completion until the bus releases it.
    /// </summary>
    public void TransferClock()
    {
        _dma.Advance();
        _completionPending = _dma.Phase == Reu1764DmaPhase.Inactive;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-VERIFY-001 ac-mismatch and FR-REU1764-BUS-001 ac-vic-grant.
    /// Run any clock-free verify read and expose completed registers and IRQ.
    /// </summary>
    public void FinishTransfer()
    {
        if (_dma.Phase == Reu1764DmaPhase.VerifyLookahead)
            _dma.Advance();
        _completionPending = false;
        PublishCompletion();
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length. Join a pair of REC registers.</summary>
    private ushort ReadPair(int index) => (ushort)(_registers.Peek(index) | (_registers.Peek(index + 1) << 8));

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-masks. Apply the new completion sources.</summary>
    private void PublishCompletion()
    {
        _registers.PublishTransferResult(_dma);
        AssertInterruptIfEnabled(_dma.StatusBits);
    }

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-masks. Assert the REC source only when the global and source bits agree.</summary>
    private void AssertInterruptIfEnabled(byte reasons)
    {
        var mask = _registers.Peek(9);
        if ((mask & 0x80) != 0 && (mask & reasons & 0x60) != 0)
        {
            _registers.SignalInterrupt();
            _irq.Assert(this, _sourceCycle());
        }
    }
}
