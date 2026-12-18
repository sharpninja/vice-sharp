using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
/// Exercises the complete restored C64 observer window and its terminal gate.
/// </summary>
/// <remarks>2026-12-12, TEST-VICE-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64CheckpointWindowContractTests
{
    private const int Cycles = 100_000;
    private const int Length = Cycles * 2;
    private const ulong FirstGate = 109_163_947;
    private const ulong FinalGate = FirstGate + Cycles - 1;
    private const long NativeStartIndex = 6_057_882;

    private sealed record Expected(C64ObserverDifference? Difference = null, string? Error = null);

    /// <summary>2026-11-24, TEST-VICE-001 ac-04. Full-window input and boundary controls.</summary>
    public static TheoryData<string> Cases => new()
    {
        "equal", "last-data", "last-direction", "managed-short", "managed-extra", "native-short", "wrong-resume"
    };

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Prove that the assertions distinguish the exact full-window outcomes.
    /// Acceptance: A correct mock meets each assertion and an altered result is rejected.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Independent_mock_verifies_the_full_window_assertions(string name)
    {
        var expected = ExpectedOutcome(name);
        AssertOutcome(expected, () => expected.Error is { } error
            ? throw new InvalidDataException(error)
            : expected.Difference);

        Assert.ThrowsAny<XunitException>(() => AssertOutcome(expected,
            () => expected.Difference is { } difference
                ? difference with { HalfCycle = difference.HalfCycle - 1 }
                : new C64ObserverDifference(0, "Observation", null, null)));
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Consume 100,000 restored cycles through the actual comparator.
    /// Acceptance: Require the exact resume anchor and detect absent, extra or different final observations.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Comparator_checks_the_complete_restored_window(string name) =>
        AssertOutcome(ExpectedOutcome(name), () => LockstepValidator.CompareC64ExactObserverTrace(
            ManagedRecords(name), NativeRecords(name), Length, FirstGate, waitForResume: true));

    private static void AssertOutcome(Expected expected, Func<C64ObserverDifference?> compare)
    {
        if (expected.Error is { } error)
        {
            Assert.Equal(error, Assert.Throws<InvalidDataException>(() => compare()).Message);
            return;
        }

        Assert.Equal(expected.Difference, compare());
    }

    private static Expected ExpectedOutcome(string name) => name switch
    {
        "equal" => new(),
        "last-data" => new(new(Length - 1, "Data", (byte)97, (byte)96)),
        "last-direction" => new(new(Length - 1, "Access", C64ObserverAccess.DummyRead, C64ObserverAccess.DummyWrite)),
        "managed-short" => new(new(Length - 1, "Observation", null, FinalPhi2())),
        "managed-extra" => new(new(Length, "Observation", ExtraPhi1(), null)),
        "native-short" => new(Error: $"Native gate {FinalGate}: capture ended before closing gate."),
        "wrong-resume" => new(Error: $"Native gate {FirstGate}: matching resume boundary missing."),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    private static C64ObserverRecord FinalPhi2() =>
        new(Length - 1, ClockPhase.Phi2, true, true, C64ObserverAccess.DummyWrite, 0xD019, 96, 0, false, FinalGate);

    private static C64ObserverRecord ExtraPhi1() =>
        new(Length, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, FinalGate + 1);

    private static IEnumerable<C64ObserverRecord> ManagedRecords(string name)
    {
        for (var i = 0; i < Cycles; i++)
        {
            var clock = FirstGate + (ulong)i;
            var index = i * 2;
            yield return new(index, ClockPhase.Phi1, false, true, C64ObserverAccess.Idle, 0, 0, 0, false, clock);

            if (i < Cycles - 1)
            {
                yield return new(index + 1, ClockPhase.Phi2, true, true, C64ObserverAccess.Read, 0x5769,
                    (byte)i, 0, false, clock);
                continue;
            }

            if (!global::System.String.Equals(name, "managed-short", global::System.StringComparison.Ordinal))
            {
                yield return name switch
                {
                    "last-data" => FinalPhi2() with { Data = 97 },
                    "last-direction" => FinalPhi2() with { Access = C64ObserverAccess.DummyRead },
                    _ => FinalPhi2()
                };
            }
        }

        if (global::System.String.Equals(name, "managed-extra", global::System.StringComparison.Ordinal))
            yield return ExtraPhi1();
    }

    private static IEnumerable<string> NativeRecords(string name)
    {
        // Neither reset nor pre-load bus addresses can replace the first restored read.
        yield return "VICE_BUS,access,read,65532,226,6";
        yield return "VICE_BUS,preload,read,198,0";
        var resume = global::System.String.Equals(name, "wrong-resume", global::System.StringComparison.Ordinal) ? FirstGate - 2 : FirstGate - 1;
        yield return $"VICE_SNAP,resume,{resume},194,2,0,250,22377,160";
        for (var i = 0; i < Cycles; i++)
        {
            var clock = FirstGate + (ulong)i;
            var index = NativeStartIndex + i * 2;
            var final = i == Cycles - 1;
            yield return final
                ? $"VICE_BUS,access,dummy-write,53273,96,{clock - 1}"
                : $"VICE_BUS,access,read,22377,{(byte)i},{clock - 1}";
            yield return $"VICE_BUS,cycle,{clock}";
            yield return $"VICE_OBS,1,{index},PHI1,0,1,idle,0,0,0,0,{clock}";
            yield return final
                ? $"VICE_OBS,1,{index + 1},PHI2,1,1,dummy,53273,96,0,0,{clock}"
                : $"VICE_OBS,1,{index + 1},PHI2,1,1,read,22377,{(byte)i},0,0,{clock}";
            if (!final || !global::System.String.Equals(name, "native-short", global::System.StringComparison.Ordinal))
                yield return $"VICE_GATE,{clock}";
        }
    }
}
