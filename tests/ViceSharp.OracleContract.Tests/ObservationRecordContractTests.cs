using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Mocks only: proves the shared assertions discriminate. No validator implementation exists here.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class ObservationRecordContractTests
{
    [Theory]
    [MemberData(nameof(ObservationRecordFixtures.ValidCases), MemberType = typeof(ObservationRecordFixtures))]
    public void Valid_record_is_accepted_at_its_half_cycle(string name)
    {
        var record = ObservationRecordFixtures.Valid(name);
        ProveDecision(record, new Decision(true, null, record.HalfCycle));
    }

    [Theory]
    [MemberData(nameof(ObservationRecordFixtures.MissingCases), MemberType = typeof(ObservationRecordFixtures))]
    public void Missing_field_is_rejected_by_name_and_never_defaulted(string field)
    {
        var record = ObservationRecordFixtures.WithMissing(ObservationRecordFixtures.Valid("phi2-cpu-read"), field);
        ProveDecision(record, ObservationRecordFixtures.Rejection("Missing", field, record));
    }

    [Theory]
    [MemberData(nameof(ObservationRecordFixtures.MalformedCases), MemberType = typeof(ObservationRecordFixtures))]
    public void Malformed_field_is_rejected_by_name(string field, string label)
    {
        var record = ObservationRecordFixtures.WithMalformed(ObservationRecordFixtures.Valid("phi2-cpu-read"), field, label);
        ProveDecision(record, ObservationRecordFixtures.Rejection("Malformed", field, record));
    }

    /// <summary>A validator that accepts a missing-field record fails the shared assertion (no silent defaulting).</summary>
    [Theory]
    [MemberData(nameof(ObservationRecordFixtures.MissingCases), MemberType = typeof(ObservationRecordFixtures))]
    public void Validator_that_accepts_a_missing_field_is_rejected(string field)
    {
        var record = ObservationRecordFixtures.WithMissing(ObservationRecordFixtures.Valid("phi2-cpu-read"), field);
        var lenient = Substitute.For<IContractProbe<ObservationWire>>();
        lenient.Evaluate(record).Returns(new Decision(true, null, record.HalfCycle));
        Rejects(() => AssertProbe(lenient, record, ObservationRecordFixtures.Rejection("Missing", field, record)));
    }

    /// <summary>A rejection that names the wrong field fails, so a real validator cannot report a generic error.</summary>
    [Theory]
    [MemberData(nameof(ObservationRecordFixtures.MissingCases), MemberType = typeof(ObservationRecordFixtures))]
    public void Rejection_naming_another_field_is_rejected(string field)
    {
        var record = ObservationRecordFixtures.WithMissing(ObservationRecordFixtures.Valid("phi2-cpu-read"), field);
        var other = ObservationRecordFixtures.Fields.First(f => !string.Equals(f, field, global::System.StringComparison.Ordinal));
        var wrong = Substitute.For<IContractProbe<ObservationWire>>();
        wrong.Evaluate(record).Returns(ObservationRecordFixtures.Rejection("Missing", other, record) with { HalfCycle = record.HalfCycle });
        Rejects(() => AssertProbe(wrong, record, ObservationRecordFixtures.Rejection("Missing", field, record)));
    }

    /// <summary>Coverage guard: ten fields, one missing case each; every malformed case names a field with a value domain.</summary>
    [Fact]
    public void Every_field_has_a_missing_control_and_malformed_controls_name_known_fields()
    {
        Assert.Equal(10, ObservationRecordFixtures.Fields.Length);
        Assert.Equal(ObservationRecordFixtures.Fields, ObservationRecordFixtures.MissingCases.Select(c => (string)c[0]), global::System.StringComparer.Ordinal);
        var malformedFields = ObservationRecordFixtures.MalformedCases.Select(c => (string)c[0]).Distinct(global::System.StringComparer.Ordinal).ToArray();
        Assert.All(malformedFields, f => Assert.Contains(f, ObservationRecordFixtures.Fields, global::System.StringComparer.Ordinal));
        Assert.Equal(["HalfCycle", "Phase", "Access", "Address", "Data", "InterruptMask"], malformedFields);
    }
}
