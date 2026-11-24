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
    /// 2026-11-24, TEST-VICE-001 ac-04. Prove exact fields and failures
    /// independently of the decoder under test.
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

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Bind the same cases to the native stream projection.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Native_wire_projects_only_observed_fields(string name) =>
        AssertCase(Case(name), LockstepValidator.DecodeC64ObserverLine);

    private static void AssertCase(Fixture input, Func<string, (C64ObserverRecord? Record, string? Error)> decode)
    {
        var (record, error) = decode(input.Line);
        Assert.Equal(input.Expected, record);
        Assert.Equal(input.Error, error);
    }
}
