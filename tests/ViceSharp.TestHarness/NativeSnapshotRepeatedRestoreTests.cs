using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.NativeSnapshotOwnershipContract;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03.
/// Prove the shared repeated-staging ownership assertions accept correct
/// observations and reject deliberately wrong ones before integration binding.
/// </summary>
public sealed class NativeSnapshotRepeatedRestoreTests
{
    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03.
    /// Use case: repeated native restore ownership.
    /// Acceptance: the ownership assertions accept the correct scripted observations
    /// and reject leaks, double disposal, stale inputs, missing and reordered loads.
    /// </summary>
    [Fact]
    public void Repeated_staging_mock_rejects_incomplete_or_leaked_ownership()
    {
        foreach (Outcome outcome in Enum.GetValues<Outcome>())
        {
            var correct = Enumerable.Range(0, Repetitions).Select(index => Expected(index, outcome)).ToArray();
            AssertRun(outcome, correct);
            Reject(correct[..^1]);
            Reject([.. correct, correct[^1]]);
            Reject([correct[1], correct[0], .. correct[2..]]);
            RejectFirst(correct[0] with { DisposeCount = 0 });
            RejectFirst(correct[0] with { DisposeCount = 2 });
            RejectFirst(correct[0] with { AliveDuringRead = false });
            RejectFirst(correct[0] with { CaptureCalled = !correct[0].CaptureCalled });
            RejectFirst(correct[0] with { TemporaryInputRemains = true });
            RejectFirst(correct[0] with { LeaseReadableAfterReturn = true });
            RejectFirst(correct[0] with { InputMatched = false });
            RejectFirst(correct[0] with { ReturnedValue = 99 });
            RejectFirst(correct[0] with { Outcome = (Outcome)(((int)outcome + 1) % 4) });

            void Reject(Observation[] wrong) => Assert.ThrowsAny<XunitException>(() => AssertRun(outcome, wrong));
            void RejectFirst(Observation wrong) => Reject([wrong, .. correct[1..]]);
        }
    }

}
