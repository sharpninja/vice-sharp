using ViceSharp.Chips.Pla;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Core;

internal sealed partial class C64MemoryMap
{
    /// <summary>2026-11-28, ac-c64-native-port-charge. Restore the processor port outside the guest write path.</summary>
    internal void RestoreNativeProcessorPort(byte direction, byte data, C64NativeProcessorPort state)
    {
        _pla.WriteDataDirection(direction);
        _pla.WriteDataPort(data);
        _pla.InjectPortCharge(new Mos906114.PortChargeReplay { DataOut = state.OutputHistory });
        ProcessorPortCharge!.RestoreNativePins(state.Pin6, state.Pin7);
        RebuildReadPageTable();
    }

    /// <summary>
    /// Save the shared stream, raw port latches and absolute deadlines.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream and FR-MOS6510-PORT-001 ac-06.
    /// </summary>
    internal C64RandomSnapshot? CaptureRandomSnapshot()
    {
        if (StartupRandom is not { } random || ProcessorPortCharge is not { } charge)
            return null;

        return new(random.Seed, random.State, random.LastPowerUpClock.GetValueOrDefault(),
            random.VspChannels, random.VspLines, _pla.DataDirection, _pla.DataRegister,
            _pla.CapturePortCharge().DataOut, charge.FirstConnectedPin, charge.Capture());
    }

    /// <summary>
    /// Check that a saved native pin layout matches the target before touching the board.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    internal void ValidateRandomSnapshot(C64RandomSnapshot snapshot)
    {
        if (StartupRandom is null || ProcessorPortCharge?.FirstConnectedPin != snapshot.FirstPin)
            throw new ArgumentException("The C64 random snapshot requires the same processor-port topology.", nameof(snapshot));
    }

    /// <summary>
    /// Apply the prevalidated continuation without guest bus stores or extra random draws.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream and FR-MOS6510-PORT-001 ac-06.
    /// </summary>
    internal void RestoreRandomSnapshot(C64RandomSnapshot snapshot)
    {
        StartupRandom!.Restore(snapshot.Seed, snapshot.State, snapshot.LastPowerUpClock, snapshot.VspChannels, snapshot.VspLines);
        ProcessorPortCharge!.Restore(snapshot.Pins);
        _pla.WriteDataDirection(snapshot.Direction);
        _pla.WriteDataPort(snapshot.Data);
        _pla.InjectPortCharge(new Mos906114.PortChargeReplay { DataOut = snapshot.OutputHistory });
        RebuildReadPageTable();
    }
}
