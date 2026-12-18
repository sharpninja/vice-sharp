using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, TEST-VICE-001 ac-04. Exercise exact CPU transfer direction
/// when the retained VICE_OBS v1 wire record projects it as dummy.
/// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras.
/// Require ordinary and restored gates to reject a marked extra access.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TEST-VICE-001/ac-04, TEST-VICE-001/ac-ordered-reset-bus-extras, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64ExactObserverContractTests
{
    // Pinned C64 reset capture, whose first dummy write hits $00C2.
    private const ulong Gate = 5335;
    private const string RawWrite = "VICE_BUS,access,dummy-write,194,3,5334";
    private const string RawRead = "VICE_BUS,access,dummy-read,194,3,5334";
    private const string Cycle = "VICE_BUS,cycle,5335";
    private const string Phi1 = "VICE_OBS,1,10656,PHI1,0,1,idle,0,0,0,0,5335";
    private const string Phi2 = "VICE_OBS,1,10657,PHI2,1,1,dummy,194,3,0,0,5335";
    private const string Close = "VICE_GATE,5335";
    private static readonly C64ObserverRecord[] Managed =
    [
        new(0, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, Gate),
        new(1, ClockPhase.Phi2, true, true, C64ObserverAccess.DummyWrite, 194, 3, 0, false, Gate)
    ];

    private sealed record Fixture(string[] Native, C64ObserverDifference? Difference = null, string? Error = null,
        bool WaitForResume = false);

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Exact direction and malformed native trace cases.</summary>
    public static TheoryData<string> Cases => new()
    {
        "exact", "dummy-direction", "extra", "missing-raw", "wrong-clock", "wrong-address", "wrong-value",
        "raw-after-cycle", "wrong-projection", "missing-close", "unmarked-extra", "wrong-marked-extra", "restored-extra"
    };

    private static Fixture Case(string name) => name switch
    {
        "exact" => new([RawWrite, Cycle, Phi1, Phi2, Close]),
        "dummy-direction" => new([RawRead, Cycle, Phi1, Phi2, Close],
            new(1, "Access", C64ObserverAccess.DummyWrite, C64ObserverAccess.DummyRead)),
        "extra" => new([RawWrite, RawRead, "VICE_BUS,extra,dummy-read,194,3", Cycle, Phi1, Phi2, Close],
            Error: "unexpected additional raw access"),
        "restored-extra" => new(["VICE_SNAP,resume,5334,0,0,0,0,0,0",
            RawWrite, RawRead, "VICE_BUS,extra,dummy-read,194,3", Cycle, Phi1, Phi2, Close],
            Error: "unexpected additional raw access", WaitForResume: true),
        "missing-raw" => new([Cycle, Phi1, Phi2, Close], Error: "missing raw PHI2 access"),
        "wrong-clock" => new(["VICE_BUS,access,dummy-write,194,3,5333", Cycle, Phi1, Phi2, Close],
            Error: "wrong raw access clock"),
        "wrong-address" => new(["VICE_BUS,access,dummy-write,195,3,5334", Cycle, Phi1, Phi2, Close],
            Error: "raw access differs from PHI2"),
        "wrong-value" => new(["VICE_BUS,access,dummy-write,194,4,5334", Cycle, Phi1, Phi2, Close],
            Error: "raw access differs from PHI2"),
        "raw-after-cycle" => new([Cycle, RawWrite, Phi1, Phi2, Close], Error: "raw access inside gate"),
        "wrong-projection" => new([RawWrite, Cycle, Phi1, Phi2.Replace(",dummy,", ",write,"), Close],
            Error: "raw access differs from PHI2"),
        "missing-close" => new([RawWrite, Cycle, Phi1, Phi2], Error: "capture ended before closing gate"),
        "unmarked-extra" => new([RawWrite, RawRead, Cycle, Phi1, Phi2, Close], Error: "unmarked extra raw access"),
        "wrong-marked-extra" => new([RawWrite, RawRead, "VICE_BUS,extra,dummy-write,194,3", Cycle, Phi1, Phi2, Close],
            Error: "extra marker differs from its raw access"),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Exercise the exact trace assertions with independent outcomes.
    /// Acceptance: A wrong direction or unavailable native observation fails at the first affected gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Independent_exact_trace_assertions_reject_incorrect_results(string name)
    {
        var fixture = Case(name);
        if (fixture.Error is { } error)
        {
            AssertTrace(fixture, (_, _) => throw new InvalidDataException($"Native gate {Gate}: {error}."));
            Assert.ThrowsAny<XunitException>(() => AssertTrace(fixture, (_, _) => null));
            Assert.ThrowsAny<XunitException>(() => AssertTrace(fixture, (_, _) =>
                throw new InvalidDataException($"Native gate {Gate + 1}: {error}.")));
            return;
        }

        AssertTrace(fixture, (_, _) => fixture.Difference);
        var wrong = fixture.Difference is { } discrepancy
            ? discrepancy with { Native = C64ObserverAccess.Dummy }
            : new(1, "Access", C64ObserverAccess.DummyWrite, C64ObserverAccess.DummyRead);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(fixture, (_, _) => wrong));
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the independently validated fixtures to the exact window comparator.
    /// Acceptance: Report direction at the original transfer or fail for a missing native observation.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Exact_trace_compares_observed_raw_direction(string name)
    {
        var fixture = Case(name);
        AssertTrace(fixture, (managed, native) =>
            LockstepValidator.CompareC64ExactObserverTrace(managed, native, 2, Gate, fixture.WaitForResume));
    }

    /// <summary>
    /// TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: A reset trace reaches the right registers after collapsing
    /// a real operand read into a later tick.
    /// Acceptance: Report the omitted PHI2 transfer at gate 8 before the
    /// following cycle is accepted, for both KERNAL and Ultimax reset paths.
    /// 2026-11-26: pin the first post-opcode transfer using the raw pinned
    /// x64sc observations in the Phase E cold boot receipt.
    /// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras. Reject a missing,
    /// reordered, or altered physical read on the initial reset gate.
    /// </summary>
    /// <param name="ultimax">The original ultimax test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TEST-VICE-001/ac-04, TEST-VICE-001/ac-ordered-reset-bus-extras, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cold_boot_reports_missing_operand_cycle_even_with_matching_successor(bool ultimax)
    {
        var trace = CreateResetOperandTrace(ultimax);
        var lines = trace.Split('\n');
        byte phi1Data = ultimax ? (byte)0xE0 : (byte)0;
        C64ObserverRawAccess[] resetTransfers =
        [
            new(C64ObserverAccess.Read, 0xFFFD, ultimax ? (byte)0xE0 : (byte)0xFC),
            new(C64ObserverAccess.Read, ultimax ? (ushort)0xE000 : (ushort)0xFCE2, ultimax ? (byte)0x78 : (byte)0xA2)
        ];
        C64ObserverRecord[] complete =
        [
            new(0, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, 7),
            new(1, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, 0xFFFC, ultimax ? (byte)0 : (byte)0xE2, 0, false, 7,
                ResetTransfers: resetTransfers),
            new(2, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, phi1Data, 0, false, 8),
            new(3, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, ultimax ? (ushort)0xE001 : (ushort)0xFCE3, ultimax ? (byte)0xA9 : (byte)0xFF, 0, false, 8),
            new(4, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, phi1Data, 0, false, 9),
            new(5, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, ultimax ? (ushort)0xE001 : (ushort)0xFCE4, ultimax ? (byte)0xA9 : (byte)0x78, 0, false, 9)
        ];
        Assert.Null(Compare(complete));

        C64ObserverRawAccess[][] wrongResetTransfers =
        [
            [resetTransfers[0]],
            [resetTransfers[1], resetTransfers[0]],
            [resetTransfers[0], resetTransfers[1] with { Data = (byte)(resetTransfers[1].Data ^ 1) }]
        ];
        foreach (var wrong in wrongResetTransfers)
        {
            C64ObserverRecord[] wrongReset = [.. complete];
            wrongReset[1] = wrongReset[1] with { ResetTransfers = wrong };
            var difference = Assert.IsType<C64ObserverDifference>(Compare(wrongReset));
            Assert.Equal(1, difference.HalfCycle);
            Assert.Equal(nameof(C64ObserverRecord.ResetTransfers), difference.Field);
        }

        // The rest of the window remains byte-for-byte identical.
        C64ObserverRecord[] missingTransfer = [.. complete];
        missingTransfer[3] = missingTransfer[3] with { Access = C64ObserverAccess.Idle, Address = 0, Data = null };
        Assert.Equal(new C64ObserverDifference(3, "Access", C64ObserverAccess.Idle, C64ObserverAccess.Read),
            Compare(missingTransfer));

        C64ObserverDifference? Compare(C64ObserverRecord[] records) =>
            LockstepValidator.CompareC64ExactObserverTrace(records, lines, records.Length, 7, expectedResetExtras: 2);
    }

    /// <summary>Creates the unchanged trace fixture for Cold_boot_reports_missing_operand_cycle_even_with_matching_successor.</summary>
    /// <param name="ultimax">The original ultimax fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TEST-VICE-001/ac-ordered-reset-bus-extras. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private string CreateResetOperandTrace(bool ultimax) =>
        ultimax
            ? """
              VICE_BUS,access,read,65532,0,6
              VICE_BUS,access,read,65533,224,6
              VICE_BUS,extra,read,65533,224
              VICE_BUS,access,read,57344,120,6
              VICE_BUS,extra,read,57344,120
              VICE_BUS,cycle,7
              VICE_OBS,1,0,PHI1,0,1,idle,0,0,0,0,7
              VICE_OBS,1,1,PHI2,1,1,read,65532,0,0,0,7
              VICE_GATE,7
              VICE_BUS,access,read,57345,169,7
              VICE_BUS,cycle,8
              VICE_OBS,1,2,PHI1,0,1,idle,0,224,0,0,8
              VICE_OBS,1,3,PHI2,1,1,read,57345,169,0,0,8
              VICE_GATE,8
              VICE_BUS,access,read,57345,169,8
              VICE_BUS,cycle,9
              VICE_OBS,1,4,PHI1,0,1,idle,0,224,0,0,9
              VICE_OBS,1,5,PHI2,1,1,read,57345,169,0,0,9
              VICE_GATE,9
              """
            : """
              VICE_BUS,access,read,65532,226,6
              VICE_BUS,access,read,65533,252,6
              VICE_BUS,extra,read,65533,252
              VICE_BUS,access,read,64738,162,6
              VICE_BUS,extra,read,64738,162
              VICE_BUS,cycle,7
              VICE_OBS,1,0,PHI1,0,1,idle,0,0,0,0,7
              VICE_OBS,1,1,PHI2,1,1,read,65532,226,0,0,7
              VICE_GATE,7
              VICE_BUS,access,read,64739,255,7
              VICE_BUS,cycle,8
              VICE_OBS,1,2,PHI1,0,1,idle,0,0,0,0,8
              VICE_OBS,1,3,PHI2,1,1,read,64739,255,0,0,8
              VICE_GATE,8
              VICE_BUS,access,read,64740,120,8
              VICE_BUS,cycle,9
              VICE_OBS,1,4,PHI1,0,1,idle,0,0,0,0,9
              VICE_OBS,1,5,PHI2,1,1,read,64740,120,0,0,9
              VICE_GATE,9
              """;

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-ordered-reset-bus-extras.
    /// Use case: Compare default packed reset against the pinned observer.
    /// Acceptance: Require both vector reads and reject an unexpected mapped read or a missing vector byte.
    /// </summary>
    [Fact]
    public void Packed_reset_requires_one_vector_extra_and_no_mapped_operand_read()
    {
        string[] trace = """
            VICE_BUS,access,read,65532,226,6
            VICE_BUS,access,read,65533,252,6
            VICE_BUS,extra,read,65533,252
            VICE_BUS,cycle,7
            VICE_OBS,1,0,PHI1,0,1,idle,0,0,0,0,7
            VICE_OBS,1,1,PHI2,1,1,read,65532,226,0,0,7
            VICE_GATE,7
            VICE_BUS,cycle,8
            VICE_OBS,1,2,PHI1,0,1,idle,0,0,0,0,8
            VICE_OBS,1,3,PHI2,1,1,idle,0,,0,0,8
            VICE_GATE,8
            """.Split('\n');
        C64ObserverRecord[] observed =
        [
            new(0, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, 7),
            new(1, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, 0xfffc, 0xe2, 0, false, 7,
                [new(C64ObserverAccess.Read, 0xfffd, 0xfc)]),
            new(2, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, 8),
            new(3, ClockPhase.Phi2, true, true, C64ObserverAccess.Idle, 0, null, 0, false, 8)
        ];
        Assert.Null(Compare(trace));
        Assert.Throws<InvalidDataException>(() => Compare([trace[0], .. trace[3..]]));
        Assert.Throws<InvalidDataException>(() => Compare(
            [.. trace[..3], "VICE_BUS,access,read,64738,162,6", "VICE_BUS,extra,read,64738,162", .. trace[3..]]));
        var wrong = observed[3] with { Access = C64ObserverAccess.Read, Address = 0xfce3, Data = 0xff };
        Assert.Equal(new C64ObserverDifference(3, "Access", C64ObserverAccess.Read, C64ObserverAccess.Idle),
            Compare(trace, [.. observed[..3], wrong]));

        C64ObserverDifference? Compare(string[] native, C64ObserverRecord[]? managed = null) =>
            LockstepValidator.CompareC64ExactObserverTrace(managed ?? observed, native, 4, 7, expectedResetExtras: 1);
    }

    private static void AssertTrace(Fixture fixture,
        Func<IEnumerable<C64ObserverRecord>, IEnumerable<string>, C64ObserverDifference?> compare)
    {
        if (fixture.Error is { } error)
        {
            var failure = Assert.Throws<InvalidDataException>(() => compare(Managed, fixture.Native));
            Assert.Equal($"Native gate {Gate}: {error}.", failure.Message);
            return;
        }

        Assert.Equal(fixture.Difference, compare(Managed, fixture.Native));
    }
}
