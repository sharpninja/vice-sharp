using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Shared source-derived ownership
/// assertions for the unit mock gate and separate host integration bindings.
/// </summary>
internal static class NativeSnapshotOwnershipContract
{
    internal const int Repetitions = 8;

    internal enum Outcome { Success, NativeRejected, CaptureFailed, Canceled }

    internal sealed record Observation(int Index, Outcome Outcome, int DisposeCount,
        bool AliveDuringRead, bool CaptureCalled, bool TemporaryInputRemains,
        bool LeaseReadableAfterReturn, bool InputMatched, int ReturnedValue);

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Define the contract outcome without consulting production.</summary>
    internal static Observation Expected(int index, Outcome outcome) => new(index, outcome, 1, true,
        outcome is Outcome.Success or Outcome.CaptureFailed, false, false, true,
        outcome == Outcome.Success ? index : -1);

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Use identical assertions for mocked and production observations.</summary>
    internal static void AssertRun(Outcome outcome, IReadOnlyList<Observation> actual)
    {
        Assert.Equal(Repetitions, actual.Count);
        for (int index = 0; index < actual.Count; index++)
            Assert.Equal(Expected(index, outcome), actual[index]);
    }
}
