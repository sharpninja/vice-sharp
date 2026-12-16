using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core.Input;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Wiring;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, TEST-VICE-001 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class LoadWindowIsolationReport
{
    private LoadWindowIsolationReport()
    {
    }

    public bool StrictSuccess { get; private init; }
    public bool DidResynchronize { get; private init; }
    public long TotalCyclesExecuted { get; private init; }
    public long FirstMismatchCycle { get; private init; }
    public string LeadingSide { get; private init; } = "";
    public long ManagedCyclesAdvanced { get; private init; }
    public long NativeCyclesAdvanced { get; private init; }
    public long CatchUpLimit { get; private init; }
    public StateDiff? Mismatch { get; private init; }
    public string TargetAnchor { get; private init; } = "";
    public string MatchedAnchor { get; private init; } = "";
    public string InitialTrace { get; private init; } = "";
    public string FinalTrace { get; private init; } = "";
    public bool Success => StrictSuccess || DidResynchronize;

    public static LoadWindowIsolationReport StrictPass(long cycles, string trace)
    {
        return new LoadWindowIsolationReport
        {
            StrictSuccess = true,
            TotalCyclesExecuted = cycles,
            FirstMismatchCycle = -1,
            InitialTrace = trace,
            FinalTrace = trace
        };
    }

    public static LoadWindowIsolationReport CreateResynchronized(
        long mismatchCycle,
        string leadingSide,
        long managedCyclesAdvanced,
        long nativeCyclesAdvanced,
        StateDiff mismatch,
        string targetAnchor,
        string matchedAnchor,
        string initialTrace,
        string finalTrace)
    {
        return new LoadWindowIsolationReport
        {
            DidResynchronize = true,
            FirstMismatchCycle = mismatchCycle,
            LeadingSide = leadingSide,
            ManagedCyclesAdvanced = managedCyclesAdvanced,
            NativeCyclesAdvanced = nativeCyclesAdvanced,
            Mismatch = mismatch,
            TargetAnchor = targetAnchor,
            MatchedAnchor = matchedAnchor,
            InitialTrace = initialTrace,
            FinalTrace = finalTrace
        };
    }

    public static LoadWindowIsolationReport FailedToResynchronize(
        long mismatchCycle,
        long catchUpLimit,
        StateDiff mismatch,
        string initialTrace,
        string finalTrace)
    {
        return new LoadWindowIsolationReport
        {
            FirstMismatchCycle = mismatchCycle,
            CatchUpLimit = catchUpLimit,
            Mismatch = mismatch,
            InitialTrace = initialTrace,
            FinalTrace = finalTrace
        };
    }

    public override string ToString()
    {
        if (StrictSuccess)
            return "Strict comparison completed without an isolated load window.";

        if (DidResynchronize)
        {
            var laggingSide = global::System.String.Equals(LeadingSide, "native", global::System.StringComparison.Ordinal) ? "managed" : "native";
            var advanced = global::System.String.Equals(LeadingSide, "native", global::System.StringComparison.Ordinal) ? ManagedCyclesAdvanced : NativeCyclesAdvanced;
            return
                $"Isolated load window at cycle {FirstMismatchCycle}: {LeadingSide} reached the post-window anchor first; " +
                $"{laggingSide} matched after {advanced} cycle(s). Target [{TargetAnchor}], matched [{MatchedAnchor}].";
        }

        return
            $"Load-window isolation failed at cycle {FirstMismatchCycle}: neither side matched the other within {CatchUpLimit} cycle(s).";
    }
}
