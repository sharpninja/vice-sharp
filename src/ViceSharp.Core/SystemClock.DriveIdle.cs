using ViceSharp.Abstractions;

namespace ViceSharp.Core;

public sealed partial class SystemClock
{
    private long? _driveStopClock;
    private long? _driveIdleDestination;

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Install the coordinator's current drive stop clock for one catch-up interval.</summary>
    internal DriveStopScope UseDriveStopClock(long stop)
    {
        var scope = new DriveStopScope(this, _driveStopClock);
        _driveStopClock = stop;
        return scope;
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Restore the previous stop clock after catch-up returns.</summary>
    internal readonly struct DriveStopScope(SystemClock clock, long? previous) : IDisposable
    {
        public void Dispose() => clock._driveStopClock = previous;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-drive-rom-idle-trap.
    /// Compute the minimum against the opening clock, independent of temporary fetch clocks.
    /// Without a coordinator, a single Step supplies the next clock as its stop.
    /// </summary>
    internal void RequestDriveIdleAdvance()
    {
        var opening = _cycle - 1;
        var target = _driveStopClock ?? _cycle;
        foreach (var via in _viaAfterPhi2)
        {
            var distance = via.DriveIdleAlarmDistance();
            if (target > opening && distance < (ulong)(target - opening))
                target = opening + (long)distance;
        }
        _driveIdleDestination = target;
    }

    /// <summary>
    /// 2026-12-19, ac-drive-rom-idle-trap. Close only the clocks below the selected deadline.
    /// Preserve the speculative bus reads and leave the alarm at the deadline for the next opening.
    /// </summary>
    private bool CompleteDriveIdleAdvance()
    {
        if (_driveIdleDestination is not { } destination)
            return false;

        _driveIdleDestination = null;
        while (_cycle <= destination)
        {
            TickPhase(ClockPhase.Phi1, skipCpu: false);
            TickExecutingPhi2(driveCpuRan: true);
            foreach (var via in _viaAfterPhi2)
                via.CompleteRestoredBusCycle();
            CompleteInstructionInterruptClock(cpuSkipped: true);
            if (_cycle == destination)
                break;
            _cycle++;
        }
        _cycle = destination;
        return true;
    }
}
