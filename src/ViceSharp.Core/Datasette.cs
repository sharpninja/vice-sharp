using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Tape;

namespace ViceSharp.Core;

/// <summary>
/// C2N Datasette peripheral emulation.
///
/// Motor ramp (TR-TAPE-EDGE-001): VICE models a 32,000-cycle motor spin-up
/// delay before tape pulses are delivered (datasette/datasette.c:62
/// MOTOR_DELAY=32000). Tick() advances the ramp counter when MotorEnabled
/// is true; TryReadNextPulse blocks during the ramp period.
///
/// Sense line (TR-TAP-EDGE-001): SenseLine returns false (low) when any
/// Datasette button (PlayPressed or RecordPressed) is pressed. Machine glue
/// maps this active-low line to the owning board's input port.
///
/// Record mode (TR-TAP-EDGE-001): When RecordPressed and MotorEnabled are
/// true, TryWritePulse(cycles) stores a pulse to the internal record buffer.
/// RecordedPulseCount tracks the number of pulses written.
/// VICE datasette/datasette.c: record path stores pulses to image buffer.
/// </summary>
public sealed class Datasette : ITapeDevice
{
    // VICE MOTOR_DELAY constant (datasette/datasette.c:62): 32,000 device cycles.
    private const int MotorRampCycles = 32_000;

    private TapImage? _image;
    private TapPulseReader? _reader;

    // Motor ramp state machine.
    // _motorRampStarted tracks whether Tick() has been called with motor on.
    // Before any Tick() call, TryReadNextPulse delivers pulses immediately
    // (backward-compatible with tests that do not use the Tick() timing path).
    // Once Tick() is called with motor on, the 32,000-cycle ramp applies.
    private long _motorRampCounter = 0;
    private bool _motorRampComplete = false;
    private bool _motorRampStarted = false;

    // Record mode buffer (stored pulses for inspection or future playback).
    private readonly List<int> _recordBuffer = new();
    private ulong _lastWriteClock;
    private bool _lastWriteHigh = true;
    private bool _boardWriteHigh;
    private bool _readOnly;

    public DeviceId Id => new(0x0020);

    public string Name => "C2N Datasette";

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-metadata. Describe the shared tape peripheral independently of its media.</summary>
    public PeripheralMetadata Metadata => DeviceMetadata;

    private static readonly PeripheralMetadata DeviceMetadata = new("commodore-c2n", "C2N Datasette",
        "Commodore cassette playback and recording.", ["c64", "c64c", "c128", "vic20"], ["tape", "playback", "recording"]);

    public bool HasTape => _image is not null;

    public bool IsAttached { get; private set; } = true;

    /// <summary>2026-11-28, ac-native-tape-record-write-pin. Preserve the independent tape-port resource flag.</summary>
    internal bool PortActive { get; set; } = true;

    public bool MotorEnabled { get; set; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop.
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Keep the stop deadline separate
    /// from the alarm. A mounted read can supply the callback instead of the standalone alarm.
    /// </summary>
    internal DatasetteMotorTiming MotorTiming { get; set; }

    /// <summary>
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop and FR-RUNTIME-TAPE-002 ac-04.
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Apply the input at the
    /// owning board's bus clock and keep an armed read alarm.
    /// </summary>
    internal void ApplyMotorSignal(bool enabled, ulong clock, bool readAlarmPending)
    {
        var timing = MotorTiming;
        if (enabled)
        {
            var alarm = timing.AlarmClock;
            if (!MotorEnabled && !HasTape)
                alarm ??= clock + MotorRampCycles;
            MotorEnabled = true;
            MotorTiming = new(0, alarm);
        }
        else if (MotorEnabled && timing.StopClock == 0)
        {
            var stopClock = clock + MotorRampCycles;
            MotorTiming = new(stopClock, timing.AlarmClock ?? (readAlarmPending ? null : stopClock));
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Run a due empty-drive callback
    /// without calling the tape read or FLAG path. An early callback rearms for the stop deadline.
    /// </summary>
    internal void DispatchEmptyMotorAlarm(ulong clock)
    {
        if (!HasTape)
            DispatchStandaloneMotorAlarm(clock);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop and ac-c64-native-mounted-datasette-delayed-stop.
    /// Dispatch a due callback when the transport has no separate read alarm.
    /// </summary>
    internal void DispatchStandaloneMotorAlarm(ulong clock)
    {
        if (!IsAttached || MotorTiming.AlarmClock is not { } alarm || clock < alarm)
            return;

        if (!StopMotorAtCallback(clock))
            MotorTiming = new(MotorTiming.StopClock, MotorTiming.StopClock == 0 ? null : MotorTiming.StopClock);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Stop only when the
    /// alarm actually dispatches. The expired callback does not read the tape.
    /// </summary>
    internal bool StopMotorAtCallback(ulong clock)
    {
        if (MotorTiming.StopClock == 0 || clock < MotorTiming.StopClock)
            return false;

        MotorEnabled = false;
        MotorTiming = default;
        return true;
    }

    private bool _playPressed;
    private bool _recordPressed;
    private Action<bool>? _playRecorder;
    private Action<string, int, byte[]?>? _transportRecorder;
    private Action<bool>? _recordRecorder;

    /// <summary>
    /// PLAY button. A change notifies an open recording. VICE
    /// datasette_event_record stores EVENT_DATASETTE for the command.
    /// A repeat of the same level is not another event.
    /// </summary>
    public bool PlayPressed
    {
        get => _playPressed;
        set => SetButton(ref _playPressed, value, _playRecorder);
    }

    /// <summary>
    /// True when the RECORD button is pressed. Enables TryWritePulse and
    /// asserts the SENSE line low (same as PlayPressed).
    /// VICE datasette.c: RecordPressed drives record mode and is its own
    /// EVENT_DATASETTE command.
    /// </summary>
    public bool RecordPressed
    {
        get => _recordPressed;
        set => SetButton(ref _recordPressed, value, _recordRecorder);
    }

    /// <summary>
    /// FR-SNP-003. Observes PLAY and RECORD edges. Playback applies the
    /// stored edge with observation suppressed.
    /// </summary>
    internal void AttachControlRecorder(Action<bool>? playRecorder, Action<bool>? recordRecorder)
    {
        _playRecorder = playRecorder;
        _recordRecorder = recordRecorder;
    }

    /// <summary>
    /// FR-SNP-003. Observes rewind, eject, seek, and insert. VICE
    /// datasette_control records EVENT_DATASETTE before applying the
    /// command. Eject is an image detach on that same external path.
    /// </summary>
    internal void AttachTransportRecorder(Action<string, int, byte[]?>? recorder)
    {
        _transportRecorder = recorder;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. A transport command again drives the physical input.</summary>
    private void SetButton(ref bool field, bool value, Action<bool>? recorder)
    {
        RestoredSenseLine = null;
        if (field == value)
            return;

        field = value;
        recorder?.Invoke(value);
    }

    /// <summary>
    /// SENSE line state as driven by the Datasette hardware.
    /// False (low) when any button is pressed (PlayPressed or RecordPressed);
    /// true (high) when no button is pressed. The owning machine maps this
    /// line to its input port.
    /// VICE datasette.c: sense line is active-low, asserted by PLAY or RECORD.
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Image attachment can leave the saved transport's
    /// SENSE input released until the next control command.
    /// </summary>
    public bool SenseLine => RestoredSenseLine ?? !(PlayPressed || RecordPressed);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Retain a native electrical level through rollback.</summary>
    internal bool? RestoredSenseLine { get; set; }

    /// <summary>
    /// Number of pulse values stored by TryWritePulse calls (record mode).
    /// Resets to zero when Reset() is called.
    /// </summary>
    public int RecordedPulseCount => _recordBuffer.Count;

    /// <summary>
    /// Puts the captured PLAY and RECORD levels back. Does not record an
    /// edge. VICE restores the datasette control with the snapshot.
    /// </summary>
    internal void RestoreControls(bool playPressed, bool recordPressed)
    {
        _playPressed = playPressed;
        _recordPressed = recordPressed;
        RestoredSenseLine = null;
    }

    /// <summary>Pulse-data cursor. Zero when no tape is loaded.</summary>
    internal int PulseOffset => _reader?.Offset ?? 0;

    /// <summary>2026-11-26, FR-SNP-003 ac-replay-tape-replacement-gap and ac-replay-tape-transport-gap. Identifies the selected pulse stream and cursor.</summary>
    internal ulong PulseStreamVersion { get; private set; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-03. Keep the old image, reader and
    /// transport when snapshot install swaps streams without ticking either one.
    /// 2026-11-28, ac-native-c2n-rollback-rewinds-read-cursor. Retain the
    /// byte position even when the original reader advances in place.
    /// </summary>
    internal Action CaptureNativeRestoreRollback()
    {
        var image = _image;
        var reader = _reader;
        int cursor = PulseOffset;
        var controls = (IsAttached, MotorEnabled, MotorTiming, _playPressed, _recordPressed, RestoredSenseLine);
        var ramp = (_motorRampCounter, _motorRampComplete, _motorRampStarted);
        var zeroGap = ZeroGapDelay;
        var version = PulseStreamVersion;
        var recording = (PortActive, _lastWriteClock, _lastWriteHigh, _boardWriteHigh, _readOnly);
        int[] previousPulses = _recordBuffer.ToArray();
        return () =>
        {
            _image = image;
            _reader = reader;
            reader?.RestoreOffset(cursor);
            (IsAttached, MotorEnabled, MotorTiming, _playPressed, _recordPressed, RestoredSenseLine) = controls;
            (_motorRampCounter, _motorRampComplete, _motorRampStarted) = ramp;
            ZeroGapDelay = zeroGap;
            PulseStreamVersion = version;
            (PortActive, _lastWriteClock, _lastWriteHigh, _boardWriteHigh, _readOnly) = recording;
            _recordBuffer.Clear();
            _recordBuffer.AddRange(previousPulses);
        };
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Effective VICE gap for an overflow byte in TAP v0.</summary>
    internal int ZeroGapDelay { get; set; } = TapPulseReader.DefaultZeroGapDelay;

    /// <summary>TAP bytes for the mounted image. Null when no tape is loaded.</summary>
    internal byte[]? CopyImage() => _image?.ToImageBytes();

    /// <summary>
    /// Puts the mounted image back without recording an insert or eject.
    /// VICE restores the tape image from the datasette snapshot module.
    /// </summary>
    internal void RestoreImage(byte[]? image)
    {
        if (image is null || image.Length == 0)
        {
            _image = null;
            _reader = null;
            MotorTiming = default;
            PulseStreamVersion++;
            return;
        }

        if (!TapImage.TryAttach(image, out var parsed) || parsed is null)
            return;

        AttachCore(parsed);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply, ac-c64-native-tape-sense and ac-c64-native-tape-zero-gap.
    /// Install validated native media and controls without recording host tape input.
    /// </summary>
    internal void RestoreSnapshotTape(TapImage image, int cursor, bool motor, bool playing, int zeroGapDelay, bool recording = false)
    {
        ZeroGapDelay = zeroGapDelay;
        AttachCore(image);
        RestorePulseOffset(cursor);

        MotorEnabled = motor;
        RestoreControls(playing, recordPressed: recording);
        // Pinned datasette_set_tape_image releases SENSE during attachment.
        // tape_snapshot_read_module restores PLAY after that without driving SENSE.
        RestoredSenseLine = true;
        RestoreMotorRamp(0, complete: motor, started: motor);
    }

    /// <summary>2026-11-28, ac-native-tape-record-write-pin. Restore the device edge and independent board pin without writing media.</summary>
    internal void RestoreTapeWriteClock(ulong clock, bool previousHigh, bool boardHigh, bool readOnly)
    {
        _lastWriteClock = clock;
        _lastWriteHigh = previousHigh;
        _boardWriteHigh = boardHigh;
        _readOnly = readOnly;
    }

    /// <summary>
    /// 2026-11-28, ac-native-tape-record-write-pin. Receive the owning board's
    /// effective WRITE pin and record using the pinned Datasette interval rules.
    /// </summary>
    internal void PublishWritePin(bool high, ulong clock)
    {
        if (_boardWriteHigh == high)
            return;
        _boardWriteHigh = high;
        if (!IsAttached)
            return;
        bool edge = !_lastWriteHigh && high;
        _lastWriteHigh = high;
        if (!edge || !MotorEnabled || !RecordPressed || _image is not { } image || _reader is not { } reader)
            return;
        if (_lastWriteClock >= clock)
        {
            _lastWriteClock = clock;
            return;
        }

        ulong cycles = clock - _lastWriteClock;
        _lastWriteClock = clock;
        if (cycles < 2047)
            _lastWriteClock -= cycles % 8;
        if (cycles < 7)
            return;
        if (_readOnly)
        {
            RestoreControls(playPressed: false, recordPressed: false);
            return;
        }

        Span<byte> encoded = stackalloc byte[4];
        int length = 1;
        if (cycles < 2047)
            encoded[0] = (byte)(cycles / 8);
        else if (image.Version != 0)
        {
            encoded[0] = 0;
            encoded[1] = (byte)cycles;
            encoded[2] = (byte)(cycles >> 8);
            encoded[3] = (byte)(cycles >> 16);
            length = 4;
        }
        else
            encoded[0] = 0;
        reader.RestoreOffset(image.RecordBytes(reader.Offset, encoded[..length]));
        PulseStreamVersion++;
    }

    /// <summary>
    /// Puts the pulse cursor back. VICE tape_snapshot restores the image
    /// position beside the pending alarm.
    /// </summary>
    internal void RestorePulseOffset(int offset)
    {
        _reader?.RestoreOffset(offset);
        PulseStreamVersion++;
    }

    /// <summary>Motor spin-up counter. VICE saves motor_stop timing with the datasette.</summary>
    internal long MotorRampCounter => _motorRampCounter;

    internal bool MotorRampComplete => _motorRampComplete;

    internal bool MotorRampStarted => _motorRampStarted;

    internal void RestoreMotorRamp(long counter, bool complete, bool started)
    {
        _motorRampCounter = counter;
        _motorRampComplete = complete;
        _motorRampStarted = started;
    }

    /// <summary>2026-11-27, ac-c64-native-empty-datasette-motor-stop. Clear pending transport clocks on device reset.</summary>
    public void Reset()
    {
        MotorEnabled = false;
        MotorTiming = default;
        RestoreControls(playPressed: false, recordPressed: false);
        _reader = _image?.CreatePulseReader(ZeroGapDelay);
        PulseStreamVersion++;
        _motorRampCounter = 0;
        _motorRampComplete = false;
        _motorRampStarted = false;
        _lastWriteClock = 0;
        _recordBuffer.Clear();
    }

    public void Attach()
    {
        if (IsAttached)
            return;

        RestoreAttached(true);
        _transportRecorder?.Invoke("attach", 0, null);
    }

    public void Detach()
    {
        if (!IsAttached)
            return;

        RestoreAttached(false);
        _transportRecorder?.Invoke("detach", 0, null);
    }

    /// <summary>
    /// Puts the peripheral connection back without recording an edge.
    /// 2026-11-26, FR-SNP-003 ac-replay-tape-transport-gap. Invalidate the old connection's pending interval.
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. A disconnected transport has no managed timer.
    /// </summary>
    internal void RestoreAttached(bool attached)
    {
        if (IsAttached == attached)
            return;

        IsAttached = attached;
        MotorTiming = default;
        PulseStreamVersion++;
    }

    public void InsertTape(ReadOnlySpan<byte> tapeImage)
    {
        if (!TapImage.TryAttach(tapeImage, out var image))
            throw new ArgumentException("Tape image must be a supported TAP image.", nameof(tapeImage));

        AttachCore(image!);
        _transportRecorder?.Invoke("insert", 0, tapeImage.ToArray());
    }

    public void EjectTape()
    {
        if (_image is null && _reader is null)
            return;

        RestoreImage(null);
        _transportRecorder?.Invoke("eject", 0, null);
    }

    public bool Attach(TapImage image)
    {
        AttachCore(image);
        _transportRecorder?.Invoke("insert", 0, image.ToImageBytes());
        return true;
    }

    /// <summary>2026-11-27, ac-c64-native-empty-datasette-motor-stop. Replace the empty clock state when attaching media.</summary>
    private void AttachCore(TapImage image)
    {
        MotorTiming = default;
        _readOnly = false;
        _image = image;
        _reader = image.CreatePulseReader(ZeroGapDelay);
        IsAttached = true;
        PulseStreamVersion++;
    }

    /// <summary>
    /// Advance the Datasette state machine by one machine cycle.
    ///
    /// Motor ramp: when MotorEnabled is true, tracks the 32,000-cycle ramp.
    /// The ramp only activates after the first Tick() call with motor on;
    /// before any Tick(), TryReadNextPulse delivers pulses immediately
    /// (backward-compatible with tests that manage timing externally).
    /// After the ramp completes, pulses are delivered. Motor off resets
    /// the ramp so a full new spin-up is required on next motor-on.
    /// VICE datasette/datasette.c:62 MOTOR_DELAY=32000,
    /// datasette.c:1196 motor_stop_clk reset on motor off.
    /// </summary>
    public void Tick()
    {
        if (MotorEnabled)
        {
            if (!_motorRampStarted)
            {
                // First Tick with motor on: begin the ramp countdown.
                _motorRampStarted = true;
                _motorRampComplete = false;
                _motorRampCounter = 0;
            }
            if (!_motorRampComplete)
            {
                _motorRampCounter++;
                if (_motorRampCounter >= MotorRampCycles)
                    _motorRampComplete = true;
            }
        }
        else
        {
            // Motor off: reset ramp so a new spin-up is required.
            _motorRampCounter = 0;
            _motorRampComplete = false;
            _motorRampStarted = false;
        }
    }

    public bool TryReadNextPulse(out int cycles)
    {
        cycles = 0;

        // Ramp only blocks when Tick() has been called with motor on.
        // If Tick() has never been called (external pulse management),
        // the ramp is not applied (backward-compatible behavior).
        // VICE datasette.c:62 MOTOR_DELAY=32000 (applies when clocked).
        bool rampBlocking = _motorRampStarted && !_motorRampComplete;
        if (!IsAttached || !MotorEnabled || !PlayPressed || _reader is null || rampBlocking)
        {
            return false;
        }

        return _reader.TryReadNextPulse(out cycles);
    }

    /// <summary>
    /// Store a pulse value (in machine cycles) to the record buffer.
    /// Returns true when RecordPressed and MotorEnabled are both true;
    /// returns false otherwise (motor off or not in record mode).
    /// VICE datasette.c: record mode appends pulses to the tape image buffer.
    /// </summary>
    public bool TryWritePulse(int cycles)
    {
        if (!MotorEnabled || !RecordPressed)
            return false;

        _recordBuffer.Add(cycles);
        return true;
    }

    /// <summary>
    /// Rewind the tape to pulse zero. Safe no-op when no tape is inserted.
    /// 2026-11-26, FR-SNP-003 ac-replay-tape-transport-gap. Invalidate the prior cursor's pending pulse.
    /// </summary>
    public void Rewind()
    {
        if (_reader is null)
            return;

        _reader.Rewind();
        PulseStreamVersion++;
        _transportRecorder?.Invoke("rewind", 0, null);
    }

    /// <summary>
    /// Position the tape cursor at the given pulse index. Returns false
    /// when no tape is inserted, the index is negative, or the index
    /// exceeds the pulse count; on failure the cursor is left unchanged.
    /// 2026-11-26, FR-SNP-003 ac-replay-tape-transport-gap. Invalidate the pending pulse only after a successful seek.
    /// </summary>
    public bool SeekTo(int pulseIndex)
    {
        if (_reader is null)
        {
            return false;
        }

        var moved = _reader.TrySeekToPulse(pulseIndex);
        if (moved)
        {
            PulseStreamVersion++;
            _transportRecorder?.Invoke("seek", pulseIndex, null);
        }

        return moved;
    }
}
