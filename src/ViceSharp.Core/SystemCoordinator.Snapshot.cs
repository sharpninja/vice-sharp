using System.Runtime.InteropServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Core;

/// <remarks>Analyzer repair context (2026-12-12): TR-LOCKSTEP-VSF-001 ac-03. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class SystemCoordinator
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Keep the last synchronization point, drive stop and fixed-point fraction independent of the actual drive clock.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct RestoredPeripheralClock(long LastHost, long Stop, ushort Fraction, uint Scale);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Restore the actual drive clock and its next synchronization baseline without stepping either system.
    /// </summary>
    internal void RestorePeripheralClock(IMachine peripheral, long driveClock, RestoredPeripheralClock schedule)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(driveClock);
        long hostClock = _systems.Count == 0 ? 0 : _systems[0].Clock.TotalCycles;
        ValidatePeripheralClock(peripheral, hostClock, schedule);
        RequireSystemClock(peripheral).AdoptElapsedCycles(driveClock);
        _restoredClocks[peripheral] = schedule;
        _hostCycles = hostClock;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-install.
    /// Validate the target and its schedule against an imported host clock before mutation.
    /// </summary>
    internal void ValidatePeripheralClock(IMachine peripheral, long hostClock, RestoredPeripheralClock schedule)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hostClock);
        ValidatePeripheralSchedule(_systems.IndexOf(peripheral), hostClock, schedule);
        _ = RequireSystemClock(peripheral);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule. Read the installed schedule.</summary>
    internal RestoredPeripheralClock? ReadPeripheralClock(IMachine peripheral) =>
        _restoredClocks.TryGetValue(peripheral, out var schedule) ? schedule : null;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// A CIA2 write can request one clock beyond the saved host boundary.
    /// </summary>
    private void ValidatePeripheralSchedule(int index, long hostClock, RestoredPeripheralClock schedule)
    {
        if (index <= 0 || _cartExtensions.Contains(_systems[index]) ||
            schedule.LastHost < 0 || schedule.LastHost - hostClock > 1 || schedule.Stop < 0 || schedule.Scale == 0)
            throw new ArgumentException("Restored drive schedule does not match the coordinated clocks.", nameof(schedule));
    }

    private void RestorePeripheralSchedules(RestoredPeripheralClock?[] schedules)
    {
        _restoredClocks.Clear();
        for (int i = 0; i < schedules.Length; i++)
        {
            if (schedules[i] is { } schedule)
                _restoredClocks.Add(_systems[i], schedule);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback.
    /// Restore a coordinated rig without rebasing independent clocks to a new cycle.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule. Restore imported drive scheduling as well.
    /// </summary>
    internal Action CaptureClockRollback()
    {
        var systems = _systems.ToArray();
        var clocks = systems.Select(system => RequireSystemClock(system).CaptureClockRollback()).ToArray();
        var schedules = systems.Select(ReadPeripheralClock).ToArray();
        long hostCycles = _hostCycles;
        var pendingDriveReset = _pendingDriveHostPowerCycle;
        return () =>
        {
            if (!_systems.SequenceEqual(systems, ReferenceEqualityComparer.Instance))
                throw new InvalidOperationException("The coordinated systems changed during restore.");
            foreach (var restore in clocks)
                restore();
            RestorePeripheralSchedules(schedules);
            _hostCycles = hostCycles;
            _pendingDriveHostPowerCycle = pendingDriveReset;
        };
    }

    /// <summary>
    /// Captures all coordinated clock schedules and their ordered topology.
    /// Callers must exclude stepping. Peripheral device and bus state are not
    /// part of this clock-only snapshot. FR-SNP-001/002, TR-STATE-001, TEST-SNP-001.
    /// 2026-12-19, ac-jam-host-action. Version three retains a deferred host reset from a drive JAM.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule. Add version 2 for imported drive schedules.
    /// </summary>
    public byte[] CaptureClockSnapshot()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        bool hasSchedules = _restoredClocks.Count != 0 || _pendingDriveHostPowerCycle.HasValue;
        writer.Write((byte)(_pendingDriveHostPowerCycle.HasValue ? 3 : hasSchedules ? 2 : 1));
        writer.Write(_hostCycles);
        writer.Write(_systems.Count);
        foreach (var machine in _systems)
        {
            writer.Write(SystemIdentity(machine));
            writer.Write(_cartExtensions.Contains(machine));
            var payload = RequireSystemClock(machine).CaptureSnapshot();
            writer.Write(payload.Length);
            writer.Write(payload);
        }
        if (hasSchedules)
        {
            foreach (var machine in _systems)
            {
                bool present = _restoredClocks.TryGetValue(machine, out var schedule);
                writer.Write(present);
                if (!present)
                    continue;
                writer.Write(schedule.LastHost);
                writer.Write(schedule.Stop);
                writer.Write(schedule.Fraction);
                writer.Write(schedule.Scale);
            }
        }
        if (_pendingDriveHostPowerCycle is { } powerCycle)
            writer.Write((byte)(powerCycle ? 2 : 1));
        return stream.ToArray();
    }

    /// <summary>Validates every nested clock before any machine state changes; returns the host clock cycle.</summary>
    public long ValidateClockSnapshot(ReadOnlySpan<byte> payload) => ReadClockSnapshot(payload).HostClockCycle;

    /// <summary>
    /// Restores every clock and the coordinator counter without advancing any device.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule. Restore drive schedules after validation.
    /// </summary>
    public void RestoreClockSnapshot(ReadOnlySpan<byte> payload)
    {
        var state = ReadClockSnapshot(payload);
        for (var i = 0; i < _systems.Count; i++)
            RequireSystemClock(_systems[i]).RestoreSnapshot(state.Clocks[i]);
        RestorePeripheralSchedules(state.Schedules);
        _hostCycles = state.HostCycles;
        _pendingDriveHostPowerCycle = state.PendingDriveHostPowerCycle;
    }

    /// <summary>Checks all legacy cycle projections without mutation, including signed-range overflow.</summary>
    public void ValidateLegacyPosition(long hostCycle) => GetLegacyPositions(hostCycle);

    /// <summary>
    /// Best-effort legacy rebase: host and cart clocks share the imported cycle;
    /// independent clocks use the same frequency ratio as normal coordination.
    /// Missing device and clock microstate cannot be reconstructed from a cycle.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule. Clear any previously installed drive schedules.
    /// </summary>
    public void RestoreLegacyPosition(long hostCycle)
    {
        var cycles = GetLegacyPositions(hostCycle);
        for (var i = 0; i < _systems.Count; i++)
            RequireSystemClock(_systems[i]).RestoreLegacyPosition(cycles[i]);
        _restoredClocks.Clear();
        _hostCycles = hostCycle;
        _pendingDriveHostPowerCycle = null;
    }

    private long[] GetLegacyPositions(long hostCycle)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hostCycle);
        if (_systems.Count == 0 || _systems[0].Clock.FrequencyHz <= 0)
            throw new ArgumentException("Snapshot requires a coordinated host with a positive clock frequency.", paramName: null);
        var cycles = new long[_systems.Count];
        for (var i = 0; i < cycles.Length; i++)
        {
            var machine = _systems[i];
            var clock = RequireSystemClock(machine);
            if (clock.FrequencyHz <= 0)
                throw new ArgumentException("Snapshot requires positive system clock frequencies.", paramName: null);
            var projected = i == 0 || _cartExtensions.Contains(machine)
                ? hostCycle
                : (Int128)hostCycle * clock.FrequencyHz / _systems[0].Clock.FrequencyHz;
            if (projected > long.MaxValue)
                throw new ArgumentException("Snapshot cycle exceeds a peripheral clock's supported range.", paramName: null);
            cycles[i] = (long)projected;
        }
        return cycles;
    }

    private CoordinatorClockState ReadClockSnapshot(ReadOnlySpan<byte> payload)
    {
        if (payload.Length > 1_048_576)
            throw new ArgumentException("Coordinated clock snapshot exceeds the supported size.", nameof(payload));
        try
        {
            using var stream = new MemoryStream(payload.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            byte version = reader.ReadByte();
            if (version is not (1 or 2 or 3))
                throw new ArgumentException("Unsupported coordinated clock snapshot version.", nameof(payload));
            var hostCycles = reader.ReadInt64();
            if (hostCycles < 0 || reader.ReadInt32() != _systems.Count || _systems.Count == 0)
                throw new ArgumentException("Coordinated snapshot cycle or system count does not match.", nameof(payload));
            var clocks = new byte[_systems.Count][];
            long hostClockCycle = 0;
            for (var i = 0; i < clocks.Length; i++)
            {
                var machine = _systems[i];
                if (!string.Equals(reader.ReadString(), SystemIdentity(machine), StringComparison.Ordinal))
                    throw new ArgumentException("Coordinated snapshot system identity does not match.", nameof(payload));
                var cart = reader.ReadByte();
                if (cart > 1 || (cart == 1) != _cartExtensions.Contains(machine))
                    throw new ArgumentException("Coordinated snapshot cart topology does not match.", nameof(payload));
                var length = reader.ReadInt32();
                if (length < 0 || length > stream.Length - stream.Position)
                    throw new ArgumentException("Coordinated clock payload is truncated.", nameof(payload));
                clocks[i] = reader.ReadBytes(length);
                var cycle = RequireSystemClock(machine).ValidateSnapshot(clocks[i]);
                if (i == 0) hostClockCycle = cycle;
            }
            var schedules = ReadPeripheralSchedules(reader, version, hostClockCycle, nameof(payload));
            bool? pendingDriveHostPowerCycle = version == 3 ? reader.ReadByte() switch
            {
                1 => false,
                2 => true,
                _ => throw new ArgumentException("Invalid pending drive JAM reset action.", nameof(payload))
            } : null;
            if (stream.Position != stream.Length)
                throw new ArgumentException("Coordinated clock snapshot has trailing bytes.", nameof(payload));
            return new(hostCycles, hostClockCycle, clocks, schedules, pendingDriveHostPowerCycle);
        }
        catch (Exception ex) when (ex is IOException or FormatException)
        {
            throw new ArgumentException("Coordinated clock snapshot is malformed.", nameof(payload), ex);
        }
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-clock-schedule.
    /// Read and validate version-two schedules in the recorded system order.
    /// </summary>
    private RestoredPeripheralClock?[] ReadPeripheralSchedules(BinaryReader reader, byte version,
        long hostClockCycle, string payloadParameter)
    {
        var schedules = new RestoredPeripheralClock?[_systems.Count];
        if (version == 1)
            return schedules;

        for (int i = 0; i < schedules.Length; i++)
        {
            byte present = reader.ReadByte();
            if (present == 0)
                continue;
            if (present != 1)
                throw new ArgumentException("Coordinated clock snapshot has an invalid schedule flag.", payloadParameter);
            var schedule = new RestoredPeripheralClock(reader.ReadInt64(), reader.ReadInt64(),
                reader.ReadUInt16(), reader.ReadUInt32());
            ValidatePeripheralSchedule(i, hostClockCycle, schedule);
            schedules[i] = schedule;
        }

        return schedules;
    }

    private static SystemClock RequireSystemClock(IMachine machine) => machine.Clock as SystemClock
        ?? throw new ArgumentException("Coordinated snapshots require SystemClock on every system.", paramName: null);

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. The optional mode changes continuation behavior for the same ROM.</summary>
    private static string SystemIdentity(IMachine machine) => machine.Architecture switch
    {
        IDriveArchitectureDescriptor drive => $"{drive.MachineName}|drive:{drive.DeviceNumber}|rom:{drive.DosRomName}{(drive.TrapIdle ? "|trap-idle" : "")}",
        IProfiledArchitectureDescriptor profiled => $"{profiled.MachineName}|profile:{profiled.MachineProfile.Id}",
        var architecture => architecture.MachineName
    };

    private sealed record CoordinatorClockState(long HostCycles, long HostClockCycle, byte[][] Clocks,
        RestoredPeripheralClock?[] Schedules, bool? PendingDriveHostPowerCycle);
}
