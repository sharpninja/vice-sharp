using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04, TR-VICE-ORACLE-001
/// ac-03/ac-05, TEST-VICE-001 ac-04 and TR-CYCLE-001 ac-04.
/// Proves the observable full-field comparison assertions against
/// independently supplied results before binding the comparator.
/// </summary>
public sealed class C64ObserverComparisonContractTests
{
    internal sealed record Case(C64ObserverRecord[] Managed, C64ObserverRecord[] Native, int RequiredLength,
        C64ObserverDifference? Expected);

    private static readonly C64ObserverRecord Phi1 = new(0, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 17, 0, false, 7);
    private static readonly C64ObserverRecord Phi2 = new(1, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, 0xFFFC, 226, 0, false, 7);
    private static readonly C64ObserverRecord LowPhi1 = new(2, ClockPhase.Phi1, false, false, C64ObserverAccess.Idle, 0, 18, 2, true, 8);
    private static readonly C64ObserverRecord IdlePhi2 = new(3, ClockPhase.Phi2, false, false, C64ObserverAccess.Idle, 0, null, 2, true, 8);

    /// <summary>
    /// 2026-11-24, TEST-VICE-001 ac-04. Enumerate each individual wire
    /// field and the independent row-presence and valid-data cases.
    /// </summary>
    public static TheoryData<string> Cases => new()
    {
        "equal", "half-cycle", "phase", "aec", "ba", "access", "address", "data",
        "interrupt-mask", "stolen", "clock", "missing-managed", "missing-native",
        "both-short", "no-rows", "extra-managed", "extra-native", "shared-gap",
        "shared-wrong-phase", "missing-required-data", "first-difference",
        "shared-split-clock", "shared-skipped-clock", "shared-repeated-clock", "restored-clock-origin"
    };

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Exercise the comparison assertions with independent result fixtures.
    /// Acceptance: Reject wrong fields, values, half-cycles and a false equality result.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Independent_result_passes_and_negative_controls_fail(string name)
    {
        var example = CreateCase(name);
        AssertComparison(example, (_, _, _) => example.Expected);
        if (example.Expected is not { } expected)
        {
            Reject(new(0, "Data", (byte)0, (byte)17));
            return;
        }

        Reject(null);
        Reject(expected with { HalfCycle = expected.HalfCycle + 1 });
        Reject(expected with { Field = "WrongField" });
        Reject(expected with { Managed = "invented" });
        Reject(expected with { Native = "invented" });
        void Reject(C64ObserverDifference? wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertComparison(example, (_, _, _) => wrong));
    }

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the same field and window assertions to the x64sc record comparator.
    /// Acceptance: The comparator identifies the first field or window difference.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Comparator_reports_the_first_observation_difference(string name) =>
        AssertComparison(CreateCase(name), LockstepValidator.CompareC64ObserverRecords);

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Shared assertion for mock and real bindings.</summary>
    internal static void AssertComparison(Case example,
        Func<IEnumerable<C64ObserverRecord>, IEnumerable<C64ObserverRecord>, int, C64ObserverDifference?> compare) =>
        Assert.Equal(example.Expected, compare(example.Managed, example.Native, example.RequiredLength));

    /// <summary>2026-11-24, TR-VICE-ORACLE-001 ac-03. Golden observations derived from the approved wire definition.</summary>
    internal static Case CreateCase(string name)
    {
        C64ObserverRecord[] native = [Phi1, Phi2, LowPhi1, IdlePhi2];
        return name switch
        {
            "equal" => new([.. native], native, 4, null),
            "half-cycle" => Changed(Phi2 with { HalfCycle = 2 }, nameof(Phi2.HalfCycle), 2L, 1L),
            "phase" => Changed(Phi2 with { Phase = ClockPhase.Phi1 }, nameof(Phi2.Phase), ClockPhase.Phi1, ClockPhase.Phi2),
            "aec" => Changed(Phi2 with { Aec = false }, nameof(Phi2.Aec), false, true),
            "ba" => Changed(Phi2 with { Ba = false }, nameof(Phi2.Ba), false, true),
            "access" => Changed(Phi2 with { Access = C64ObserverAccess.Dummy }, nameof(Phi2.Access), C64ObserverAccess.Dummy, C64ObserverAccess.Read),
            "address" => Changed(Phi2 with { Address = 0xFFFD }, nameof(Phi2.Address), (ushort)0xFFFD, (ushort)0xFFFC),
            "data" => Changed(Phi2 with { Data = 227 }, nameof(Phi2.Data), (byte)227, (byte)226),
            "interrupt-mask" => Changed(Phi2 with { InterruptMask = 2 }, nameof(Phi2.InterruptMask), (byte)2, (byte)0),
            "stolen" => Changed(Phi2 with { Stolen = true }, nameof(Phi2.Stolen), true, false),
            "clock" => Changed(Phi2 with { Clock = 8 }, nameof(Phi2.Clock), 8UL, 7UL),
            "missing-managed" => new([Phi1], native, 4, new(1, "Observation", null, Phi2)),
            "missing-native" => new(native, [Phi1], 4, new(1, "Observation", Phi2, null)),
            "both-short" => new([Phi1], [Phi1], 4, new(1, "Observation", null, null)),
            "no-rows" => new([], [], 4, new(0, "Observation", null, null)),
            "extra-managed" => new([Phi1, Phi2], [Phi1], 1, new(1, "Observation", Phi2, null)),
            "extra-native" => new([Phi1], [Phi1, Phi2], 1, new(1, "Observation", null, Phi2)),
            "shared-gap" => new([Phi1, LowPhi1], [Phi1, LowPhi1], 2, new(1, "HalfCycle", 2L, 2L)),
            "shared-wrong-phase" => new([Phi1, Phi2 with { Phase = ClockPhase.Phi1 }], [Phi1, Phi2 with { Phase = ClockPhase.Phi1 }], 2,
                new(1, "Phase", ClockPhase.Phi1, ClockPhase.Phi1)),
            "missing-required-data" => new([Phi1, Phi2 with { Data = null }], [Phi1, Phi2 with { Data = null }], 2,
                new(1, "Data", null, null)),
            "first-difference" => new([Phi1, Phi2 with { Data = 227 }, LowPhi1 with { Ba = true }, IdlePhi2], native, 4,
                new(1, "Data", (byte)227, (byte)226)),
            "shared-split-clock" => SharedClock([Phi1, Phi2 with { Clock = 8 }], 1, 8),
            "shared-skipped-clock" => SharedClock([Phi1, Phi2, LowPhi1 with { Clock = 9 }, IdlePhi2 with { Clock = 9 }], 2, 9),
            "shared-repeated-clock" => SharedClock([Phi1, Phi2, LowPhi1 with { Clock = 7 }, IdlePhi2 with { Clock = 7 }], 2, 7),
            "restored-clock-origin" => RestoredWindow(),
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };

        Case Changed(C64ObserverRecord record, string field, object? managed, object? reference) =>
            new([Phi1, record, LowPhi1, IdlePhi2], native, 4, new(1, field, managed, reference));

        static Case SharedClock(C64ObserverRecord[] rows, int index, ulong clock) =>
            new([.. rows], rows, rows.Length, new(index, nameof(Phi1.Clock), clock, clock));

        static Case RestoredWindow()
        {
            C64ObserverRecord[] rows =
            [
                Phi1 with { Clock = 109163947 }, Phi2 with { Clock = 109163947 },
                LowPhi1 with { Clock = 109163948 }, IdlePhi2 with { Clock = 109163948 }
            ];
            return new([.. rows], rows, rows.Length, null);
        }
    }
}
