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
public sealed class KernalCloseIsolationReport
{
    private KernalCloseIsolationReport()
    {
    }

    public bool Success { get; private init; }
    public long ManagedStableCycle { get; private init; }
    public long NativeMatchedCycle { get; private init; }
    public long NativeCyclesAdvanced { get; private init; }
    public long SearchLimit { get; private init; }
    public CpuControlTransferEvent CloseCall { get; private init; }
    public ushort CloseVector { get; private init; }
    public ushort CloseTarget { get; private init; }
    public string Anchor { get; private init; } = "";
    public string MatchSource { get; private init; } = "";
    public string Trace { get; private init; } = "";
    public string FailureReason { get; private init; } = "";

    public static KernalCloseIsolationReport Matched(
        long managedStableCycle,
        long nativeMatchedCycle,
        long nativeCyclesAdvanced,
        CpuControlTransferEvent closeCall,
        ushort closeVector,
        ushort closeTarget,
        string anchor,
        string matchSource,
        string trace)
    {
        return new KernalCloseIsolationReport
        {
            Success = true,
            ManagedStableCycle = managedStableCycle,
            NativeMatchedCycle = nativeMatchedCycle,
            NativeCyclesAdvanced = nativeCyclesAdvanced,
            CloseCall = closeCall,
            CloseVector = closeVector,
            CloseTarget = closeTarget,
            Anchor = anchor,
            MatchSource = matchSource,
            Trace = trace
        };
    }

    public static KernalCloseIsolationReport NativeDidNotMatch(
        long managedStableCycle,
        long searchLimit,
        CpuControlTransferEvent closeCall,
        ushort closeVector,
        ushort closeTarget,
        string anchor,
        string trace)
    {
        return new KernalCloseIsolationReport
        {
            ManagedStableCycle = managedStableCycle,
            SearchLimit = searchLimit,
            CloseCall = closeCall,
            CloseVector = closeVector,
            CloseTarget = closeTarget,
            Anchor = anchor,
            Trace = trace,
            FailureReason = "Native did not reach the managed post-CLOSE anchor within the search limit."
        };
    }

    public static KernalCloseIsolationReport ManagedCloseNotObserved(
        long maxCycles,
        ushort closeVector,
        ushort closeTarget,
        string trace)
    {
        return new KernalCloseIsolationReport
        {
            SearchLimit = maxCycles,
            CloseVector = closeVector,
            CloseTarget = closeTarget,
            Trace = trace,
            FailureReason = "Managed CPU did not call the KERNAL CLOSE routine within the run limit."
        };
    }

    public static KernalCloseIsolationReport ManagedDidNotMatchNative(
        long nativeStableCycle,
        long searchLimit,
        ushort closeVector,
        ushort closeTarget,
        string anchor,
        string trace)
    {
        return new KernalCloseIsolationReport
        {
            NativeMatchedCycle = nativeStableCycle,
            SearchLimit = searchLimit,
            CloseVector = closeVector,
            CloseTarget = closeTarget,
            Anchor = anchor,
            Trace = trace,
            FailureReason =
                "Native completed the D64 load and returned to READY before managed called KERNAL CLOSE; " +
                "managed did not reach the native post-load anchor within the search limit."
        };
    }

    public static KernalCloseIsolationReport InputAutomationFailed(
        string message,
        long maxCycles,
        ushort closeVector,
        ushort closeTarget,
        string trace)
    {
        return new KernalCloseIsolationReport
        {
            SearchLimit = maxCycles,
            CloseVector = closeVector,
            CloseTarget = closeTarget,
            Trace = trace,
            FailureReason = $"Input automation failed: {message}"
        };
    }

    public override string ToString()
    {
        if (Success)
        {
            if (CloseCall.Opcode == 0)
            {
                return
                    $"KERNAL CLOSE vector=${CloseVector:X4} target=${CloseTarget:X4}; native reached the post-load anchor first, " +
                    $"managed matched cycle={ManagedStableCycle}, native stable cycle={NativeMatchedCycle}, " +
                    $"managed advanced={NativeCyclesAdvanced} ({MatchSource}); anchor [{Anchor}].";
            }

            return
                $"KERNAL CLOSE vector=${CloseVector:X4} target=${CloseTarget:X4}, call source=${CloseCall.Source:X4}, " +
                $"return=${CloseCall.ReturnPc:X4}; managed stable cycle={ManagedStableCycle}, native matched cycle={NativeMatchedCycle}, " +
                $"native advanced={NativeCyclesAdvanced} ({MatchSource}); anchor [{Anchor}].";
        }

        return
            $"{FailureReason} KERNAL CLOSE vector=${CloseVector:X4} target=${CloseTarget:X4}, " +
            $"managed stable cycle={ManagedStableCycle}, search limit={SearchLimit}, anchor [{Anchor}].";
    }
}
