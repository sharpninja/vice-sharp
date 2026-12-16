using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core;

/// <summary>
/// Connects the 1764's exported signals to the C64's IO2 decode and VIC-II
/// clock boundaries. The receiver samples video before and after the VIC tick.
/// 2026-11-26, TR-REU1764-C64-001 ac-composition/ac-clock-ownership and
/// FR-REU1764-BUS-001 ac-vic-grant.
/// </summary>
internal sealed class C64Reu1764Port : IAddressSpace
{
    private readonly Reu1764Controller _controller;
    private readonly C64PeripheralRegistration _registration;
    private readonly Mos6569 _vic;
    private readonly Func<bool> _cpuCanYield;
    private readonly Reu1764BusArbiter _arbiter = new();
    private bool _lateSpriteZero;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Save the REC and the board's next VIC-II grant sample.</summary>
    internal sealed record Checkpoint(Reu1764Controller.Checkpoint Controller,
        Reu1764BusArbiter.Checkpoint Arbiter, bool LateSpriteZero);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Capture the selected IO2 device before apply.</summary>
    internal Checkpoint CaptureCheckpoint() => new(_controller.CaptureCheckpoint(), _arbiter.CaptureCheckpoint(), _lateSpriteZero);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Restore REC state and the pending VIC-II bus check.</summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        _controller.RestoreCheckpoint(state.Controller);
        _arbiter.RestoreCheckpoint(state.Arbiter);
        _lateSpriteZero = state.LateSpriteZero;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-apply/ac-c64-native-reu-preflight. Install or detach the saved REC.</summary>
    internal void RestoreNativeSnapshot(C64NativeReuContinuation? state)
    {
        Reset();
        if (state is null)
            _controller.Detach();
        else
            _controller.RestoreNativeSnapshot(state.Registers.AsSpan(), state.Ram.AsSpan(), state.FloatingBus);
        var irq = (InterruptLine)_controller.ConnectedLines[0];
        irq.RestoreSource(_controller, state?.IrqAsserted == true);
    }

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-composition. Bind a selected peripheral to a C64 board.</summary>
    public C64Reu1764Port(Reu1764Controller controller, C64PeripheralRegistration registration,
        Mos6569 vic, Func<bool> cpuCanYield)
    {
        _controller = controller;
        _registration = registration;
        _vic = vic;
        _cpuCanYield = cpuCanYield;
        BeforeVideo = new VideoBoundary(this);
    }

    /// <inheritdoc />
    public DeviceId Id => new(0x1765);

    /// <inheritdoc />
    public string Name => "C64 1764 IO2 and DMA";

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Register this sampler before the VIC-II.</summary>
    public IClockedDevice BeforeVideo { get; }

    /// <inheritdoc />
    public bool HandlesAddress(ushort address) => _controller.IsAttached &&
        address >= _registration.FirstIo2Address && address <= _registration.LastIo2Address;

    /// <inheritdoc />
    public byte Read(ushort address) => ReadIo2(address, peek: false);

    /// <inheritdoc />
    public byte Peek(ushort address) => ReadIo2(address, peek: true);

    /// <inheritdoc />
    public void Write(ushort address, byte value) => _controller.StoreRegister(address & _registration.RegisterMask, value);

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-io2. An invalid REU response leaves the VIC PHI1 value on IO2.</summary>
    private byte ReadIo2(ushort address, bool peek) =>
        _controller.TryReadRegister(address & _registration.RegisterMask, peek, out var value) ? value : _vic.LastReadPhi1;

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-clock-ownership. Clear retained DMA arbitration on board reset.</summary>
    public void Reset()
    {
        _lateSpriteZero = false;
        _arbiter.Reset();
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-vic-grant/ac-cpu-grant.
    /// Use BA from the preceding VIC gate to select the DMA access before
    /// the CPU read, as in mainc64cpu.c and reu.c. The new VIC gate closes it.
    /// </summary>
    /// <returns>Whether DMA or its active wait owns the source clock.</returns>
    public bool TryOccupyBus()
    {
        if (!_controller.IsAttached)
            return false;

        bool vicBa = _vic.NativeBaLow;
        bool completing = _controller.CompletionPending;
        bool hasTransfer = _controller.Phase != Reu1764DmaPhase.Inactive && !completing;
        var action = _arbiter.Select(_controller.Requested && _cpuCanYield(), vicBa, vicBa && !_lateSpriteZero,
            _controller.Requested, hasTransfer, completing);
        switch (action)
        {
            case Reu1764BusAction.Hold:
                return true;
            case Reu1764BusAction.Start:
                _controller.BeginRequestedTransfer();
                goto case Reu1764BusAction.Transfer;
            case Reu1764BusAction.Transfer:
                _arbiter.RecordTransfer(_controller.Phase);
                _controller.TransferClock();
                return true;
            case Reu1764BusAction.Finish:
                _controller.FinishTransfer();
                break;
        }
        return false;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Native
    /// vicii_cycle_reu checks sprite 0 before vicii_cycle advances.
    /// </summary>
    private sealed class VideoBoundary(C64Reu1764Port owner) : IClockedDevice
    {
        public DeviceId Id => new(0x1766);
        public string Name => "1764 VIC-II BA sample";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public void Reset() => owner.Reset();

        public void Tick()
        {
            var video = owner._vic;
            owner._lateSpriteZero = video.RasterX == 53 && (video.Peek(0xd015) & 1) != 0
                && video.Peek(0xd001) == unchecked((byte)video.CurrentRasterLine) && !video.IsSpriteDmaActive(0);
        }
    }
}
