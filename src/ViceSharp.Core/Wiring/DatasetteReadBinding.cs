using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;

namespace ViceSharp.Core.Wiring;

/// <summary>
/// 2026-11-27, FR-RUNTIME-TAPE-002 ac-02 and ac-vic20-pcr-motor-and-ca1.
/// Schedules the Datasette's READ alarm and delivers each pulse through a
/// board-supplied signal. Long gaps schedule intermediate wake-ups at the
/// pinned VICE alarm limit. The scheduler is shared by CIA1 and VIA2.
/// </summary>
public class DatasetteReadBinding : IClockedDevice
{
    // Pinned VICE datasette/datasette.c DATASETTE_MAX_GAP.
    private const int MaxAlarmInterval = 100_000;
    private readonly Datasette _datasette;
    private readonly Action _signalRead;

    private int _cyclesUntilNextPulse;
    private int _remainingGapCycles;
    /// <summary>2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Keep the consumed chunk count through motor cutoff.</summary>
    private ulong _elapsedGapCycles;
    private bool _alarmPending;
    private ulong? _scheduledVersion;

    /// <summary>2026-11-27, ac-c64-native-empty-datasette-motor-stop. Dispatch the empty transport on a non-staged C64.</summary>
    internal Func<ulong>? EmptyTransportClock { get; set; }

    /// <summary>2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Clock at the end of the current playback interval.</summary>
    internal Func<ulong>? MountedCallbackClock { get; set; }

    /// <summary>2026-11-26, FR-SNP-003 ac-replay-tape-replacement-gap and ac-replay-tape-transport-gap. Ignore intervals from a superseded stream.</summary>
    internal bool ReadAlarmPending => _alarmPending && _scheduledVersion == _datasette.PulseStreamVersion;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-03. Retain the exact READ scheduler
    /// before replacing its pulse stream, including its version ownership.
    /// </summary>
    internal Action CaptureNativeRestoreRollback()
    {
        var checkpoint = (_cyclesUntilNextPulse, _remainingGapCycles, _elapsedGapCycles, _alarmPending, _scheduledVersion);
        return () =>
            (_cyclesUntilNextPulse, _remainingGapCycles, _elapsedGapCycles, _alarmPending, _scheduledVersion) = checkpoint;
    }

    /// <summary>
    /// 2026-11-27, FR-RUNTIME-TAPE-002 ac-02. Supply the board's READ input
    /// without changing transport scheduling.
    /// </summary>
    /// <param name="datasette">The C2N datasette source.</param>
    /// <param name="signalRead">The board callback for a due READ pulse.</param>
    internal DatasetteReadBinding(Datasette datasette, Action signalRead)
    {
        _datasette = datasette ?? throw new ArgumentNullException(nameof(datasette));
        _signalRead = signalRead ?? throw new ArgumentNullException(nameof(signalRead));
    }

    /// <inheritdoc />
    public DeviceId Id => new(0x0021);

    /// <inheritdoc />
    public virtual string Name => "Datasette READ alarm";

    /// <inheritdoc />
    public uint ClockDivisor => 1;

    /// <inheritdoc />
    public ClockPhase Phase => ClockPhase.Phi2;

    /// <summary>
    /// Reset the binding's per-pulse countdown. Does not reset the
    /// underlying datasette or receiving chip; the builder resets those via the
    /// device registry.
    /// </summary>
    public void Reset()
    {
        _cyclesUntilNextPulse = 0;
        _remainingGapCycles = 0;
        _elapsedGapCycles = 0;
        _alarmPending = false;
        _scheduledVersion = null;
    }

    /// <summary>
    /// Pending READ alarm and cycles still owed after that alarm.
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Retain unannounced gap cycles for rollback.
    /// 2026-11-26, FR-SNP-003 ac-replay-tape-replacement-gap. Exclude intervals from replaced images.
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Retain stopped gap counters on the same image.
    /// </summary>
    internal (int CyclesUntilNextPulse, bool HavePendingPulse, int RemainingGapCycles, ulong ElapsedGapCycles) CapturePulse()
        => _scheduledVersion == _datasette.PulseStreamVersion
            ? (_cyclesUntilNextPulse, _alarmPending, _remainingGapCycles, _elapsedGapCycles) : default;

    /// <summary>
    /// 2026-11-26, FR-SNP-003 ac-replay-tape-replacement-gap and TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap.
    /// Restore the pending alarm and the rest of its gap.
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Restore the saved chunk even without an alarm.
    /// </summary>
    internal void RestorePulse(int cyclesUntilNextPulse, bool havePendingPulse, int remainingGapCycles = 0,
        ulong elapsedGapCycles = 0)
    {
        _cyclesUntilNextPulse = cyclesUntilNextPulse;
        _remainingGapCycles = remainingGapCycles;
        _elapsedGapCycles = elapsedGapCycles;
        _alarmPending = havePendingPulse;
        _scheduledVersion = _datasette.HasTape && _datasette.IsAttached
            ? _datasette.PulseStreamVersion
            : null;
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply.
    /// 2026-11-26, ac-c64-native-tape-long-gap. Intermediate alarms consume no TAP bytes and emit no FLAG.
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. An empty alarm never enters the pulse path.
    /// 2026-11-28, ac-native-empty-c2n-keeps-start-alarm. Do not let pulse scheduling replace an empty startup alarm.
    /// Advance the binding by one host phi2 cycle. When the pulse
    /// countdown elapses, signal the board and pull the next pulse.
    /// Idempotent when the datasette is idle (no tape, motor off, play
    /// off, or tape exhausted). The binding waits for state to change.
    /// </summary>
    public void Tick()
    {
        if (!_datasette.HasTape)
        {
            if (EmptyTransportClock is { } clock)
                _datasette.DispatchEmptyMotorAlarm(clock());
            return;
        }

        if (_datasette.MotorTiming.AlarmClock is { } standalone &&
            MountedCallbackClock is { } mountedClock)
        {
            ulong now = mountedClock();
            if (now < standalone)
                return;
            _datasette.DispatchStandaloneMotorAlarm(now);
            if (_datasette.MotorEnabled && _datasette.PlayPressed)
                DispatchReadAlarm();
            return;
        }

        // If no pulse is pending, try to pull one. The datasette gates
        // on HasTape + MotorEnabled + PlayPressed internally; a false
        // return means we just stay idle this cycle.
        if (!_datasette.MotorEnabled || (!ReadAlarmPending && !ScheduleNextPulse()))
            return;

        // Count this cycle off the pulse interval. When the interval
        // elapses, the board receives the READ pulse. Pinned datasette_read_bit then
        // consumes the following interval at the same gate. Its countdown
        // starts on the following Tick.
        _cyclesUntilNextPulse--;
        if (_cyclesUntilNextPulse > 0)
            return;

        if (MountedCallbackClock is { } source && _datasette.StopMotorAtCallback(source()))
        {
            _alarmPending = false;
            return;
        }

        DispatchReadAlarm();
    }

    /// <summary>2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. A running PLAY callback may replace the stop alarm.</summary>
    private void DispatchReadAlarm()
    {
        if (_scheduledVersion != _datasette.PulseStreamVersion)
        {
            _remainingGapCycles = 0;
            _elapsedGapCycles = 0;
        }
        if (_remainingGapCycles > 0)
        {
            ScheduleGap(_remainingGapCycles);
            return;
        }

        _signalRead();
        ScheduleNextPulse();
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. Consume and schedule one following interval.</summary>
    private bool ScheduleNextPulse()
    {
        var scheduled = _datasette.TryReadNextPulse(out var gap);
        _alarmPending = scheduled;
        if (scheduled)
        {
            _scheduledVersion = _datasette.PulseStreamVersion;
            _elapsedGapCycles = 0;
        }
        else if (_datasette.MotorTiming.StopClock != 0)
        {
            _datasette.MotorTiming = new(_datasette.MotorTiming.StopClock, _datasette.MotorTiming.StopClock);
        }
        ScheduleGap(gap);
        return scheduled;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Schedule no more than one native alarm interval.</summary>
    private void ScheduleGap(int gap)
    {
        _cyclesUntilNextPulse = Math.Min(MaxAlarmInterval, gap);
        _remainingGapCycles = gap - _cyclesUntilNextPulse;
        _elapsedGapCycles += (ulong)_cyclesUntilNextPulse;
        if (_alarmPending)
            _datasette.MotorTiming = _datasette.MotorTiming with { AlarmClock = null };
    }
}
