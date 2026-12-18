using ViceSharp.Tests.Shared;
using static ViceSharp.NativeClockProbe.Tests.ObservationLineFixtures;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// The real decoder for the step 1 VICE_OBS line, bound to the identical fixtures and assertions the mocks
/// proved (ObservationLineDecoderTests); nothing is weakened. One line in, exactly one of Record or Error out:
/// framing faults in order terminator, prefix, version, column count; then per field an empty column is
/// Missing:&lt;Field&gt; and an out-of-domain token is Malformed:&lt;Field&gt;. Integers are unsigned decimal digits
/// only (no sign, no space, no prefix), checked against each field's range. PLAN-OBSERVER-001 S4c.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class ObservationLineDecoder : IObservationLineProbe
{
    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Retains the original strict native-probe contract.</summary>
    public LineDecode Decode(string line)
    {
        var (row, error) = ObservationLineCodec.Decode(line);
        return row is null
            ? new(null, error)
            : new(new ObservationRecord(row.HalfCycle, row.Phase, row.Aec, row.Ba, row.Access, row.Address,
                row.Data!.Value, row.InterruptMask, row.StolenCycle, row.Clock), null);
    }
}
