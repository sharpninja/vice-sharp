namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Schedules the 1764's clocks around the host CPU writes and VIC-II BA.
/// Each REU clock closes with the VIC-II sample at the next boundary.
/// 2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant/ac-vic-grant.
/// </summary>
internal sealed class Reu1764BusArbiter
{
    private Reu1764DmaPhase _previousPhase;
    private int _writeChecks;
    private bool _waitingForVic;
    private bool _terminalClock;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Retain the previous grant and pending VIC wait.</summary>
    internal readonly record struct Checkpoint(Reu1764DmaPhase PreviousPhase, int WriteChecks, bool WaitingForVic, bool TerminalClock);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Capture the pending post-phase check.</summary>
    internal Checkpoint CaptureCheckpoint() => new(_previousPhase, _writeChecks, _waitingForVic, _terminalClock);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Restore the exact next bus decision.</summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        _previousPhase = state.PreviousPhase;
        _writeChecks = state.WriteChecks;
        _waitingForVic = state.WaitingForVic;
        _terminalClock = state.TerminalClock;
    }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Reset post-cycle state at a board reset.</summary>
    public void Reset()
    {
        _previousPhase = Reu1764DmaPhase.Inactive;
        _writeChecks = 0;
        _waitingForVic = false;
        _terminalClock = false;
    }

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-vic-grant. Remember the phase
    /// whose post-clock VIC-II check will run at the next boundary.
    /// </summary>
    /// <param name="phase">The clocked memory or verify phase executed by the controller.</param>
    public void RecordTransfer(Reu1764DmaPhase phase) => _previousPhase = phase;

    /// <summary>
    /// 2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant and ac-vic-grant.
    /// Yield to VIC-II steals, preserving native read and write distinctions.
    /// </summary>
    /// <param name="cpuCanYield">Whether the CPU has reached an eligible read.</param>
    /// <param name="vicBa">VIC-II BA for CPU and continued VIC-II steals.</param>
    /// <param name="vicBaForReu">VIC-II BA for the REU-specific post-phase check.</param>
    /// <param name="requested">Whether an idle REC has a request pending.</param>
    /// <param name="hasTransfer">Whether another clocked REC phase remains.</param>
    /// <param name="completionPending">Whether the REC is ready to finish at a boundary.</param>
    /// <returns>The REC action for the current host clock.</returns>
    public Reu1764BusAction Select(bool cpuCanYield, bool vicBa, bool vicBaForReu,
        bool requested, bool hasTransfer, bool completionPending)
    {
        if (_previousPhase == Reu1764DmaPhase.Write)
        {
            _writeChecks = vicBaForReu ? _writeChecks + 1 : 0;
            if (_writeChecks == 2)
            {
                _waitingForVic = true;
                _terminalClock = completionPending;
                _writeChecks = 0;
            }
        }
        else if (_previousPhase != Reu1764DmaPhase.Inactive && vicBaForReu)
        {
            _waitingForVic = true;
        }
        _previousPhase = Reu1764DmaPhase.Inactive;

        if (_waitingForVic && vicBa)
            return Reu1764BusAction.Hold;
        _waitingForVic = false;

        if (_terminalClock)
        {
            _terminalClock = false;
            _previousPhase = Reu1764DmaPhase.VerifyExtraClock;
            return Reu1764BusAction.Hold;
        }
        if (completionPending)
            return Reu1764BusAction.Finish;
        if (hasTransfer)
            return Reu1764BusAction.Transfer;
        if (requested && cpuCanYield && !vicBa)
        {
            _writeChecks = 0;
            return Reu1764BusAction.Start;
        }
        return Reu1764BusAction.Pass;
    }
}
