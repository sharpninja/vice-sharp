using ViceSharp.Abstractions;
using ViceSharp.Chips.Tape;
using ViceSharp.Core.Wiring;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-native-tape-play-apply.
/// Prepare the paused stock Datasette transport for either host's READ binding.
/// </summary>
internal static class NativeDatasetteRestore
{
    /// <summary>
    /// Validate the tape and selected transport before mutating the board.
    /// The returned operation installs the original image, controls, and clocks.
    /// </summary>
    internal static Action? Prepare(C64NativeTapeContinuation? source, C64NativeTapePort? port,
        ulong clock, Datasette? tape, DatasetteReadBinding? read, bool writePinHigh = false)
    {
        const int stop = 0;
        const int play = 1;
        const int record = 4;
        if (port is { } saved && (saved.Device is not (C64NativeTapePort.None or C64NativeTapePort.Datasette)
            || (saved.Device == C64NativeTapePort.Datasette && tape is null)
            || (saved.Device == C64NativeTapePort.None && source is not null)
            || (source is null && saved.EmptyMode is not (stop or play or record))))
            throw UnsupportedTape();

        TapImage? image = null;
        if (source is not null &&
            (tape is null || read is null || !TapImage.TryAttach(source.Image.AsSpan(), out image) || image is null
            || source.Position < 0 || source.Position > image.PulseDataLength || source.ZeroGapDelay < 0
            || source.Mode is not (stop or play or record) || source.MotorStopClock != 0 || source.PendingGap > int.MaxValue
            || (source.AlarmPending && (!source.Motor
                || source.AlarmClock <= clock || source.AlarmClock - clock > int.MaxValue))))
            throw UnsupportedTape();

        if (tape is null)
            return null;

        return () =>
        {
            if (port is not null)
            {
                tape.PortActive = port.Active;
                tape.RestoreAttached(port.Device == C64NativeTapePort.Datasette);
            }
            if (source is not null)
            {
                // Stock reattachment cleared the mounted tape's old motor
                // stop clock. It retains the read alarm and pending gap.
                tape.RestoreSnapshotTape(image!, source.Position, source.Motor, source.Mode == play, source.ZeroGapDelay,
                    recording: source.Mode == record);
                tape.RestoreTapeWriteClock(source.LastWriteClock, source.LastWriteHigh, writePinHigh, source.ReadOnly);
                bool readPending = source.AlarmPending && source.Mode == play;
                if (source.AlarmPending && !readPending)
                    tape.MotorTiming = new(0, source.AlarmClock);
                read!.RestorePulse(readPending ? (int)(source.AlarmClock - clock) : 0,
                    readPending, (int)source.PendingGap, source.ElapsedGap);
                return;
            }

            tape.RestoreImage(null);
            read?.Reset();
            if (port is not null)
            {
                tape.MotorEnabled = port.Motor;
                tape.MotorTiming = port.EmptyTiming;
                tape.RestoreControls(port.EmptyMode == play, recordPressed: port.EmptyMode == record);
                tape.RestoreTapeWriteClock(port.LastWriteClock, port.LastWriteHigh, writePinHigh, readOnly: false);
                tape.RestoredSenseLine = true;
            }
        };
    }

    /// <summary>Report an unsupported native tape state during preflight.</summary>
    private static ViceSnapshotCompatibilityException UnsupportedTape() =>
        new(ViceSnapshotErrorCode.ManagedValidationFailed,
            "The native snapshot requires a supported cassette selector and transport state.");
}
