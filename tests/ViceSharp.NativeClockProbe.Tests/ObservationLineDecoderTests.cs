using ViceSharp.Tests.Shared;
using static ViceSharp.NativeClockProbe.Tests.ObservationLineFixtures;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>The identical fixture catalogs and assertions against the real decoder.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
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
