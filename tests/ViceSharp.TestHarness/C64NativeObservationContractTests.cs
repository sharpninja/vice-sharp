using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04, TR-VICE-ORACLE-001
/// ac-03/ac-05 and TEST-VICE-001 ac-04. Prove the expected native wire
/// projection and reject missing data on an actual CPU access.
/// </summary>
public sealed class C64NativeObservationContractTests
{
    private const string StackWrite = "VICE_OBS,1,4063639,PHI2,1,0,write,504,9,66,0,2031826\n";
    private const string StolenIdle = "VICE_OBS,1,4063641,PHI2,0,0,idle,0,,66,1,2031827\n";
    private const string MissingWriteData = "VICE_OBS,1,4063639,PHI2,1,0,write,504,,66,0,2031826\n";
    private const string BadIdleClock = "VICE_OBS,1,4063641,PHI2,0,0,idle,0,,66,1,\n";
    private const string Phi1WithNoData = "VICE_OBS,1,4063640,PHI1,0,0,idle,0,,66,1,2031827\n";

    private sealed record Fixture(string Line, C64ObserverRecord? Expected, string? Error);

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Golden fields come from the pinned display-on trace.</summary>
    public static TheoryData<string> Cases => new() { "stack-write", "stolen-idle", "missing-write-data", "bad-idle-clock", "phi1-no-data" };

    private static Fixture Case(string name) => name switch
    {
        "stack-write" => new(StackWrite, new(4063639, ClockPhase.Phi2, true, false, C64ObserverAccess.Write, 504, 9, 66, false, 2031826), null),
        "stolen-idle" => new(StolenIdle, new(4063641, ClockPhase.Phi2, false, false, C64ObserverAccess.Idle, 0, null, 66, true, 2031827), null),
        "missing-write-data" => new(MissingWriteData, null, "Missing:Data"),
        "bad-idle-clock" => new(BadIdleClock, null, "Missing:Clock"),
        "phi1-no-data" => new(Phi1WithNoData, null, "Missing:Data"),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Verify the native wire assertions with independent decoder responses.
    /// Acceptance: Reject an invented field, missing error or wrong error.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Native_wire_assertions_reject_invented_fields_and_errors(string name)
    {
        var input = Case(name);
        AssertCase(input, _ => (input.Expected, input.Error));
        if (input.Expected is { } expected)
        {
            Assert.ThrowsAny<XunitException>(() => AssertCase(input, _ => (expected with { Data = 127 }, null)));
            Assert.ThrowsAny<XunitException>(() => AssertCase(input, _ => (expected with { Clock = 0 }, null)));
        }
        else
        {
            Assert.ThrowsAny<XunitException>(() => AssertCase(input, _ => (null, null)));
            Assert.ThrowsAny<XunitException>(() => AssertCase(input, _ => (null, "Unknown")));
        }
    }

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the same cases to the actual native stream projection.
    /// Acceptance: The projection returns exactly the observed fields or the expected decoding error.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Native_wire_projects_only_observed_fields(string name) =>
        AssertCase(Case(name), LockstepValidator.DecodeC64ObserverLine);

    private sealed record TraceFixture(string[] Lines, C64ObserverDifference? Difference, string? InvalidRecord);

    private static readonly C64ObserverRecord[] ResetObservations =
    [
        new(0, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, 7),
        new(1, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, 0xFFFC, 0xE2, 0, false, 7)
    ];

    private const string FirstPhi1 = "VICE_OBS,1,0,PHI1,0,1,idle,0,0,0,0,7";
    private const string FirstPhi2 = "VICE_OBS,1,1,PHI2,1,1,read,65532,226,0,0,7";

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Exercise the recorded reset boundary and native log controls.</summary>
    public static TheoryData<string> TraceCases => new() { "reset-log", "short", "extra", "wrong-address", "malformed" };

    private static TraceFixture TraceCase(string name) => name switch
    {
        "reset-log" => new(["VICE_BUS,extra,read,65533,252", "VICE_BUS,extra,read,64738,162",
            FirstPhi1, FirstPhi2, "VICE_GATE,7"], null, null),
        "short" => new([FirstPhi1, "VICE_GATE,7"], new(1, "Observation", ResetObservations[1], null), null),
        "extra" => new([FirstPhi1, FirstPhi2, "VICE_GATE,7", "VICE_OBS,1,2,PHI1,0,1,idle,0,0,0,0,8"],
            new(2, "Observation", null,
                new C64ObserverRecord(2, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, 8)), null),
        "wrong-address" => new([FirstPhi1, "VICE_OBS,1,1,PHI2,1,1,read,65533,226,0,0,7"],
            new(1, "Address", (ushort)0xFFFC, (ushort)0xFFFD), null),
        "malformed" => new(["VICE_BUS,extra,read,65533,252", FirstPhi1, "VICE_OBS,1,1,PHI2,1,1,read,65532,226,0,0,"],
            null, "Native observation 1 at log line 3: Missing:Clock."),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Verify reset trace assertions with independent comparison responses.
    /// Acceptance: Reject a wrong first difference and a wrong malformed-row report.
    /// </summary>
    [Theory]
    [MemberData(nameof(TraceCases))]
    public void Native_trace_assertions_reject_incorrect_results(string name)
    {
        var fixture = TraceCase(name);
        if (fixture.InvalidRecord is { } invalidRecord)
        {
            AssertTrace(fixture, (_, _) => throw new InvalidDataException(invalidRecord));
            Assert.ThrowsAny<XunitException>(() =>
                AssertTrace(fixture, (_, _) => throw new InvalidDataException("Unknown")));
            return;
        }

        AssertTrace(fixture, (_, _) => fixture.Difference);
        var wrong = fixture.Difference is { } difference
            ? difference with { HalfCycle = difference.HalfCycle + 1 }
            : new(1, "Observation", null, null);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(fixture, (_, _) => wrong));
    }

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind identical trace fixtures to the streaming comparator.
    /// Acceptance: Compare observed rows in order and report the first difference or missing field.
    /// </summary>
    [Theory]
    [MemberData(nameof(TraceCases))]
    public void Native_trace_comparison_uses_observer_rows_in_order(string name) =>
        AssertTrace(TraceCase(name), (managed, native) => LockstepValidator.CompareC64ObserverTrace(managed, native, 2));

    private static void AssertTrace(TraceFixture fixture,
        Func<IEnumerable<C64ObserverRecord>, IEnumerable<string>, C64ObserverDifference?> compare)
    {
        if (fixture.InvalidRecord is { } message)
        {
            var fault = Assert.Throws<InvalidDataException>(() => compare(ResetObservations, fixture.Lines));
            Assert.Equal(message, fault.Message);
        }
        else
        {
            Assert.Equal(fixture.Difference, compare(ResetObservations, fixture.Lines));
        }
    }

    private static void AssertCase(Fixture input, Func<string, (C64ObserverRecord? Record, string? Error)> decode)
    {
        var (record, error) = decode(input.Line);
        Assert.Equal(input.Expected, record);
        Assert.Equal(input.Error, error);
    }
}
