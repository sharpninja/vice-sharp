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

/// <summary>The identical fixture catalogs and assertions against the real decoder.</summary>
public sealed class ObservationLineDecoderTests
{
    private static readonly ObservationLineDecoder Decoder = new();

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.ValidCases), MemberType = typeof(ObservationLineFixtures))]
    public void Valid_line_decodes_to_the_exact_record(string name) => AssertDecode(Decoder, GetValid(name));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.MissingCases), MemberType = typeof(ObservationLineFixtures))]
    public void Empty_column_is_a_missing_field_by_name(string field) => AssertDecode(Decoder, GetMissing(field));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.MalformedCases), MemberType = typeof(ObservationLineFixtures))]
    public void Out_of_domain_column_is_malformed_by_name(string field, string value) => AssertDecode(Decoder, GetMalformed(field, value));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.FramingCases), MemberType = typeof(ObservationLineFixtures))]
    public void Framing_fault_is_rejected(string name) => AssertDecode(Decoder, GetFraming(name));
}
