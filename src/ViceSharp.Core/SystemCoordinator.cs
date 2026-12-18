using ViceSharp.Abstractions;

namespace ViceSharp.Core;

/// <summary>
/// Default ISystemCoordinator implementation. Owns N machines, advances each
/// at its own clock rate using a fractional accumulator anchored to the host
/// (first attached) machine's FrequencyHz. Cart-port extension machines share
/// the host clock and are stepped exactly once per host cycle.
/// </summary>
public sealed partial class SystemCoordinator : ISystemCoordinator
{
    private readonly List<IMachine> _systems = new();
    private readonly List<IInterSystemBus> _buses = new();
    private readonly HashSet<IMachine> _cartExtensions = new();
    private readonly Dictionary<IMachine, RestoredPeripheralClock> _restoredClocks = new(ReferenceEqualityComparer.Instance);
    private IMachine? _boardTimedDrive;
    private long _hostCycles;
    private bool _peripheralSynchronizationPaused;

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback.
    /// Suspend IEC-triggered catch-up while the owning transaction copies or restores device state.
    /// </summary>
    internal PeripheralSynchronizationPause PausePeripheralSynchronization()
    {
        var scope = new PeripheralSynchronizationPause(this, _peripheralSynchronizationPaused);
        _peripheralSynchronizationPaused = true;
        return scope;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback. Return to the original catch-up policy.</summary>
    internal readonly struct PeripheralSynchronizationPause(SystemCoordinator coordinator, bool previouslyPaused) : IDisposable
    {
        public void Dispose() => coordinator._peripheralSynchronizationPaused = previouslyPaused;
    }

    public long TotalHostCycles => _hostCycles;

    public IReadOnlyList<IMachine> Systems => _systems;

    public IReadOnlyList<IInterSystemBus> Buses => _buses;

    public void AttachSystem(IMachine machine)
    {
        if (_systems.Contains(machine))
            throw new InvalidOperationException("Machine already attached.");
        if (_systems.Count == 0)
            _hostCycles = machine.Clock.TotalCycles;
        _systems.Add(machine);
    }

    public void AttachCartExtension(IMachine extension, IMachine host)
    {
        if (!_systems.Contains(host))
            throw new InvalidOperationException("Host machine is not attached.");
        if (_systems.Contains(extension))
            throw new InvalidOperationException("Extension already attached.");
        _systems.Add(extension);
        _cartExtensions.Add(extension);
    }

    public void DetachSystem(IMachine machine)
    {
        if (!_systems.Remove(machine))
            throw new InvalidOperationException("Machine is not attached.");
        _cartExtensions.Remove(machine);
        _restoredClocks.Remove(machine);
        if (ReferenceEquals(_boardTimedDrive, machine))
            _boardTimedDrive = null;
    }

    /// <summary>
    /// 2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Install the C64 board's IEC and VSYNC drive-clock policy for this peripheral.
    /// </summary>
    internal void ConfigureBoardTimedDrive(IMachine drive)
    {
        if (_systems.IndexOf(drive) <= 0 || _cartExtensions.Contains(drive))
            throw new ArgumentException("The timed drive must be an attached IEC peripheral.", nameof(drive));
        _ = RequireSystemClock(drive);
        _boardTimedDrive = drive;
    }

    public void AttachBus(IInterSystemBus bus)
    {
        if (_buses.Contains(bus))
            throw new InvalidOperationException("Bus already attached.");
        _buses.Add(bus);
    }

    public void Step()
    {
        if (_systems.Count == 0)
        {
            _hostCycles++;
            return;
        }

        var host = _systems[0];
        host.Clock.Step();
        foreach (var machine in _cartExtensions)
        {
            machine.Clock.Step();
        }

        _hostCycles = host.Clock.TotalCycles;
        SynchronizePeripheralSystemsToHost(includeRestored: false);
    }

    public void Step(long hostCycles)
    {
        for (long i = 0; i < hostCycles; i++)
            Step();
    }

    /// <summary>
    /// Advances non-host, non-cart systems to the host clock's current cycle.
    /// VICE calls drive_cpu_execute_* from IEC callbacks before reading or
    /// mutating serial bus state; this method gives board-level IEC glue the
    /// same catch-up point without moving that policy into chip cores.
    /// </summary>
    public void SynchronizePeripheralSystemsToHost() => SynchronizePeripheralSystemsToHost(includeRestored: true);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Restored VICE drives catch up on an explicit board synchronization.
    /// The ordinary coordinator continues to step independent machines on each host tick.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync. VSYNC targets restored drives only.
    /// </summary>
    private void SynchronizePeripheralSystemsToHost(bool includeRestored, bool includeOrdinary = true,
        long? restoredSourceClock = null, int restoredOffset = 0)
    {
        if (_peripheralSynchronizationPaused || _systems.Count == 0)
            return;

        var host = _systems[0];
        var hostRate = host.Clock.FrequencyHz;
        var hostCycles = host.Clock.TotalCycles;
        var sourceClock = restoredSourceClock ?? hostCycles;

        for (var i = 1; i < _systems.Count; i++)
        {
            var machine = _systems[i];
            if (_cartExtensions.Contains(machine))
                continue;

            if (_restoredClocks.TryGetValue(machine, out var schedule))
            {
                if (includeRestored)
                    SynchronizeRestoredPeripheral(machine, schedule, sourceClock, checked(sourceClock + restoredOffset));
                continue;
            }

            if (!includeOrdinary)
                continue;

            var targetCycles = hostCycles * machine.Clock.FrequencyHz / hostRate;
            while (machine.Clock.TotalCycles < targetCycles)
                machine.Clock.Step();
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync.
    /// Catch up only imported drive schedules at the VIC-II board's VSYNC.
    /// </summary>
    internal void SynchronizeRestoredPeripheralSystemsToHost()
    {
        if (HasRestoredPeripheralClocks)
            SynchronizePeripheralSystemsToHost(includeRestored: true, includeOrdinary: false);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec. Whether the rig has adopted native drive timing.</summary>
    internal bool HasRestoredPeripheralClocks => _restoredClocks.Count != 0;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// CIA2 uses the CPU source clock for reads and the following clock for writes.
    /// </summary>
    internal void SynchronizePeripheralSystemsForIec(bool write)
    {
        var hostClock = RequireSystemClock(_systems[0]);
        SynchronizePeripheralSystemsToHost(includeRestored: true,
            restoredSourceClock: (long)hostClock.CpuBusSourceClock, restoredOffset: write ? 1 : 0);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Translate a host clock through the saved VICE drive accumulator.
    /// Whole instructions may finish after the threshold without moving the next threshold.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Use the current source clock for the wake-up check and the requested clock for scheduling.
    /// 2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Apply the cold drive reset delay at its first admitted instruction.
    /// </summary>
    private void SynchronizeRestoredPeripheral(IMachine machine, RestoredPeripheralClock schedule,
        long sourceClock, long requestedClock)
    {
        var clock = machine.Clock;
        // Pinned drivecpu.c drivecpu_wake_up skips the backlog from a dormant drive.
        bool skipBacklog = unchecked((ulong)sourceClock - (ulong)schedule.LastHost) > 0xFFFFFF
            && clock.TotalCycles > 934639;
        long last = skipBacklog ? sourceClock : schedule.LastHost;
        long elapsed = Math.Max(0, requestedClock - last);
        UInt128 accumulated = (UInt128)(ulong)elapsed * schedule.Scale + schedule.Fraction;
        long stop = checked(schedule.Stop + (long)(accumulated >> 16));
        _restoredClocks[machine] = new RestoredPeripheralClock(requestedClock, stop,
            (ushort)(accumulated & 0xFFFF), schedule.Scale);

        // Stock drivecpu_reset starts at clock zero. Its first admitted
        // instruction performs the reset and advances from drive clock six.
        // The managed cold machine has already read its reset vector.
        if (ReferenceEquals(machine, _boardTimedDrive) && clock.TotalCycles == 0 && schedule.Stop == 0 && stop > 0)
        {
            RequireSystemClock(machine).AdoptElapsedCycles(6);
            machine.StepInstruction();
        }

        while (clock.TotalCycles < stop)
            machine.StepInstruction();
    }

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Reset all coordinated machines to their initial power-on state.
    /// </summary>
    public void Reset() => Reset(warmHost: false);

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Warm-reset the host and dispatch the regular reset to each peripheral.
    /// </summary>
    internal void WarmReset() => Reset(warmHost: true);

    /// <summary>2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Seed the board-timed drive after the host and peripheral clocks reset.</summary>
    private void Reset(bool warmHost)
    {
        // Prevent CIA port publication during reset from advancing a drive
        // before its reset clock and schedule have been installed.
        using var pause = _boardTimedDrive is null ? (PeripheralSynchronizationPause?)null : PausePeripheralSynchronization();
        _restoredClocks.Clear();
        for (var i = 0; i < _systems.Count; i++)
        {
            if (i == 0 && warmHost)
                _systems[i].WarmReset();
            else
                _systems[i].Reset();
        }
        _hostCycles = _systems.Count == 0 ? 0 : _systems[0].Clock.TotalCycles;
        if (_boardTimedDrive is { } drive && _systems.Count > 1 && !ReferenceEquals(_systems[0], drive))
        {
            // drivesync.c uses one 16.16 scale factor for a 1 MHz 1541.
            var scale = checked((uint)((drive.Clock.FrequencyHz << 16) / _systems[0].Clock.FrequencyHz));
            _restoredClocks.Add(drive, new RestoredPeripheralClock(_hostCycles, 0, 0, scale));
        }
    }
}
