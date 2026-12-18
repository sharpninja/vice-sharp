using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>Mocks only: proves the assertions discriminate. No decoder or C emitter is exercised here.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class ObservationLineContractTests
{
    [Theory]
    [MemberData(nameof(ObservationLineFixtures.ValidCases), MemberType = typeof(ObservationLineFixtures))]
    public void Valid_line_decodes_to_the_exact_record(string name) =>
        // null result, record removed, error set, and one corruption per each of the ten fields.
        Assert.Equal(13, ObservationLineFixtures.Prove(ObservationLineFixtures.GetValid(name)));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.MissingCases), MemberType = typeof(ObservationLineFixtures))]
    public void Empty_column_is_a_missing_field_by_name(string field) =>
        Assert.Equal(4, ObservationLineFixtures.Prove(ObservationLineFixtures.GetMissing(field)));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.MalformedCases), MemberType = typeof(ObservationLineFixtures))]
    public void Out_of_domain_column_is_malformed_by_name(string field, string value) =>
        Assert.Equal(4, ObservationLineFixtures.Prove(ObservationLineFixtures.GetMalformed(field, value)));

    [Theory]
    [MemberData(nameof(ObservationLineFixtures.FramingCases), MemberType = typeof(ObservationLineFixtures))]
    public void Framing_fault_is_rejected(string name) =>
        Assert.Equal(4, ObservationLineFixtures.Prove(ObservationLineFixtures.GetFraming(name)));

    /// <summary>Coverage guard: ten fields each with a missing case and at least one malformed case.</summary>
    [Fact]
    public void Every_field_has_missing_and_malformed_controls()
    {
        Assert.Equal(10, ObservationLineFixtures.Fields.Length);
        var malformed = ObservationLineFixtures.MalformedCases.Select(c => (string)c[0]).Distinct(global::System.StringComparer.Ordinal).OrderBy(f => f, global::System.Collections.Generic.Comparer<string>.Default).ToArray();
        Assert.Equal(ObservationLineFixtures.Fields.OrderBy(f => f, global::System.Collections.Generic.Comparer<string>.Default).ToArray(), malformed);
        Assert.Equal(ObservationLineFixtures.Fields, ObservationLineFixtures.MissingCases.Select(c => (string)c[0]), global::System.StringComparer.Ordinal);
    }

    /// <summary>The base line has exactly 12 columns: prefix, version and the ten fields.</summary>
    [Fact]
    public void Base_line_has_prefix_version_and_ten_fields() =>
        Assert.Equal(12, ObservationLineFixtures.GetValid("base").Line.TrimEnd('\n').Split(',').Length);
}
