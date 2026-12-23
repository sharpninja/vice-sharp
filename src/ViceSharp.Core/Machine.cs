using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Vic;
using ViceSharp.Chips.VicIi;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Tape;
using ViceSharp.Core.Vic20;
using ViceSharp.Core.Wiring;
using ViceSharp.Peripherals.C64;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Default IMachine implementation.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class Machine : IMachine
{
    private readonly IBus _bus;
    private readonly SystemClock _clock;
    private readonly Action _stepClock;
    private readonly IDeviceRegistry _devices;
    private readonly IArchitectureDescriptor _architecture;
    private readonly Mos6502 _cpu;
    private readonly IPubSub? _pubSub;
    private readonly int _frameCycles;

    public Machine(
        IArchitectureDescriptor architecture,
        IBus bus,
        SystemClock clock,
        IDeviceRegistry deviceRegistry,
        Mos6502 cpu,
        IPubSub? pubSub = null)
    {
        _architecture = architecture;
        _bus = bus;
        _clock = clock;
        _stepClock = clock.Step;
        _devices = deviceRegistry;
        _cpu = cpu;
        _pubSub = pubSub;
        _frameCycles = architecture is IProfiledArchitectureDescriptor profiled
            ? profiled.MachineProfile.CyclesPerLine * profiled.MachineProfile.RasterLines
            : architecture.VideoStandard == VideoStandard.Ntsc ? 263 * 65 : 312 * 63;
    }

    public IBus Bus => _bus;
    public IClock Clock => _clock;
    public IDeviceRegistry Devices => _devices;
    public IArchitectureDescriptor Architecture => _architecture;
    public IPubSub? PubSub => _pubSub;
    public ICpu? PrimaryCpu => _cpu;

    public void RunFrame() => _clock.Step(_frameCycles);

    /// <summary>
    /// 2026-11-26, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
    /// Close the staged instruction at its last clock without fetching its successor.
    /// 2026-11-27, TR-LIB-001 ac-step-after-vic-dma-hold. Wait through an opcode-fetch hold.
    /// </summary>
    public void StepInstruction()
    {
        if (_cpu.ActiveCycleExecution is { } staged)
        {
            staged.StepInstruction(_stepClock);
            return;
        }

        do
        {
            _clock.Step();
        }
        while (!_cpu.IsInstructionBoundary);
    }

    public MachineState GetState()
    {
        return new MachineState
        {
            A = _cpu.A,
            X = _cpu.X,
            Y = _cpu.Y,
            S = _cpu.S,
            P = _cpu.P,
            PC = _cpu.PC,
            Cycle = _clock.TotalCycles
        };
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Initialize the devices before the CPU reads its reset vector once.
    /// </summary>
    public void Reset() => Reset(warm: false);

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Reset the C64 board without refilling main or color RAM.
    /// </summary>
    public void WarmReset() => Reset(warm: true);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Reset the board before the staged CPU loads both vector bytes at clock six.
    /// </summary>
    private void Reset(bool warm)
    {
        if (_cpu.ActiveCycleExecution is { } staged)
        {
            ResetDevices(warm, staged, initialCycle: 6);
            staged.ReadResetVector();
            return;
        }

        if (_cpu.UsesVic20InstructionCore)
        {
            ResetVic20Board(powerUp: !warm);
            return;
        }

        ResetDevices(warm, _cpu);
        _cpu.Reset();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Run power-up at the current clock if selected, then reset C64 devices at clock six.
    /// The staged CPU reads the reset vector when this method returns.
    /// </summary>
    internal void PrepareC64JamReset(IClockedDevice cpu, bool powerUp)
    {
        if (powerUp && _devices.GetByRole(DeviceRole.SystemRam) is C64MemoryMap memory)
            PowerUpC64Board(memory);
        ResetDevices(warm: true, cpu, initialCycle: 6);
    }

    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-startup-reset-order.
    /// Perform the first board reset and schedule the power cycle requested
    /// by VICE's startup VSYNC callback at the next instruction boundary.
    /// </summary>
    internal void InitializeVic20Startup()
    {
        PowerUpVic20Ram(SystemClock.Vic20ResetClock);
        ResetDevices(warm: false, _cpu, initialCycle: SystemClock.Vic20ResetClock, preserveVic20Ram: true);
        _cpu.Reset();
        _clock.QueueVic20StartupReset();
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
    /// Apply VICE's power-up RAM fill before rebooting the VIC-20 into clock six.
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-startup-reset-order.
    /// Also service the already-powered startup reset, retaining RAM and registers.
    /// </summary>
    internal void ResetVic20Board(bool powerUp)
    {
        if (powerUp)
            PowerUpVic20Ram(_clock.TotalCycles);
        ResetDevices(warm: true, _cpu, initialCycle: SystemClock.Vic20ResetClock, preserveVic20Ram: true);
        _cpu.CompleteVic20ResetVector();
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Clear physical color RAM only on a fresh power fill.</summary>
    private void PowerUpVic20Ram(long sourceClock)
    {
        if (_devices.GetByRole(DeviceRole.SystemRam) is Vic20SystemRam ram && ram.PowerUp(sourceClock))
            foreach (var color in _devices.GetAll<Vic20ColorRam>())
                color.Reset();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Keep the existing board reset sequence and defer the active CPU adapter's reset.
    /// 2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Initialize attached REU
    /// RAM only during cold power-up.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Execute board power-up
    /// at the current source clock before rebasing the CPU clock.
    /// </summary>
    private void ResetDevices(bool warm, IClockedDevice cpu, long initialCycle = 0, bool preserveVic20Ram = false)
    {
        var c64 = _devices.GetByRole(DeviceRole.SystemRam) as C64MemoryMap;
        var motorAfterReset = c64?.CaptureCassetteMotorAfterCpuReset() ?? false;
        if (!warm && c64 is not null)
            PowerUpC64Board(c64);

        _clock.Reset(deferredDevice: cpu, initialCycle: initialCycle);
        foreach (var device in _devices.All.Where(device => device is not IClockedDevice))
        {
            if (device is C64MemoryMap c64Memory)
                c64Memory.WarmReset();
            else if (!preserveVic20Ram || device is not (Vic20SystemRam or Vic20ColorRam))
                device.Reset();
        }
        c64?.ApplyCassetteMotorAfterCpuReset(motorAfterReset);
    }

    /// <summary>
    /// Apply the C64 power request before CPU reset. Native VIC-II register
    /// initialization and its VSP draws precede the clock-guarded RAM fill.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream and FR-VIC-010 ac-04/ac-07.
    /// 2026-11-28, FR-VIC-010 ac-reset-phi2-bus-latch. A power request
    /// from a running board reaches reset after the departing PHI2 closes.
    /// </summary>
    private void PowerUpC64Board(C64MemoryMap memory)
    {
        var initialPowerUp = memory.StartupRandom?.LastPowerUpClock is null;
        if (_devices.GetByRole(DeviceRole.VideoChip) is Mos6569 vic)
        {
            vic.ResetSpriteRegistersForPowerCycle();
            if (!initialPowerUp)
                vic.ClosePhi2BusCycle();
        }
        // Native machine_reset supplies clock six at the first power-up.
        var sourceClock = initialPowerUp ? 6UL : (ulong)_clock.TotalCycles;
        memory.PowerUpMemory(sourceClock);
        PowerUpAttachedReu();
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Power up the optional attached expansion RAM.</summary>
    private void PowerUpAttachedReu()
    {
        foreach (var reu in _devices.GetAll<Reu1764Controller>())
            if (reu.IsAttached)
                reu.PowerUp();
    }
}
