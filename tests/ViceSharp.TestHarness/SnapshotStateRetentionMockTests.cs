using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.SnapshotStateRetentionContract;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-12, FR-SNP-002/ac-9. Independent scripted ownership observations
/// prove the exact release assertions before the native integration is executed.
/// These cases use no native runtime, files, GC behavior, or production reader.
/// </summary>
public sealed class SnapshotStateRetentionMockTests
{
    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9.
    /// Use case: repeated restore releases exclusively previous objects.
    /// Acceptance: correct observations pass on both PAL profiles for eight
    /// restores; retaining each individual root or nonempty buffer is rejected.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Correct_observations_pass_and_each_retained_previous_object_is_rejected(string profile)
    {
        var correct = ReleasedGraph();
        for (int iteration = 0; iteration < Repetitions; iteration++)
            AssertRestored(profile, iteration, new(profile, iteration, (ulong)(iteration + 1), true, true,
                correct.CapturedPaths));
        AssertReleased(correct);
        for (int index = 0; index < correct.Objects.Count; index++)
        {
            var wrong = correct.Objects.ToArray();
            wrong[index] = wrong[index] with { IsAlive = true };
            Reject(correct with { Objects = wrong });
        }
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9.
    /// Use case: a shared empty singleton is distinct from retained prior state.
    /// Acceptance: permit an actually current empty-array observation and reject
    /// nonempty, noncurrent, root, or unmeasured-object substitutions.
    /// </summary>
    [Fact]
    public void Shared_empty_arrays_require_current_identity_and_do_not_exempt_owned_state()
    {
        var baseline = ReleasedGraph();
        const string path = "state.Empty.array";
        var shared = baseline with
        {
            CapturedPaths = [.. baseline.CapturedPaths, path],
            Objects = [.. baseline.Objects, new(path, "System.Byte[]", 0, true, path)],
            CurrentPaths = [path]
        };
        AssertReleased(shared);
        Reject(shared with { CurrentPaths = [] });
        Reject(shared with { Objects = [.. baseline.Objects, new(path, "System.Byte[]", 1, true, path)] });
        Reject(shared with { Objects = [.. baseline.Objects, new(path, "System.Byte[]", 0, true)] });
        var wrongRoot = baseline.Objects.ToArray();
        wrongRoot[0] = wrongRoot[0] with { IsAlive = true, ArrayLength = 0, CurrentOwnerPath = path };
        Reject(baseline with { Objects = wrongRoot, CurrentPaths = [path] });
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9.
    /// Use case: ownership inventory cannot silently lose rows or roots.
    /// Acceptance: omissions, duplicate paths, empty inventory, invalid type
    /// descriptions, and false current-sharing claims are rejected.
    /// </summary>
    [Fact]
    public void Missing_or_malformed_observations_are_rejected()
    {
        var correct = ReleasedGraph();
        Reject(new([], [], []));
        Reject(correct with { Objects = correct.Objects.Skip(1).ToArray() });
        Reject(correct with { CapturedPaths = [.. correct.CapturedPaths, correct.CapturedPaths[0]] });
        Reject(new(["other"], [new("other", "System.Object", null, false)], []));
        var wrong = correct.Objects.ToArray();
        wrong[0] = wrong[0] with { TypeName = "" };
        Reject(correct with { Objects = wrong });
        wrong = correct.Objects.ToArray();
        wrong[0] = wrong[0] with { CurrentOwnerPath = "state" };
        Reject(correct with { Objects = wrong });
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9.
    /// Use case: release must follow real restores on a still-live receiver.
    /// Acceptance: reject wrong profile, iteration, generation, receiver identity,
    /// registry identity, and omitted ownership roots through the same assertion.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Invalid_restore_or_receiver_observations_are_rejected(string profile)
    {
        var correct = new RestoreObservation(profile, 3, 4, true, true, ReleasedGraph().CapturedPaths);
        AssertRestored(profile, 3, correct);
        RejectRestore(correct with { Profile = "other" });
        RejectRestore(correct with { Iteration = 2 });
        RejectRestore(correct with { Generation = 3 });
        RejectRestore(correct with { SameMachine = false });
        RejectRestore(correct with { SameRegisteredSession = false });
        foreach (string root in RequiredRoots)
            RejectRestore(correct with { CapturedPaths = correct.CapturedPaths.Where(path =>
                !string.Equals(path, root, StringComparison.Ordinal)).ToArray() });

        void RejectRestore(RestoreObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertRestored(profile, 3, wrong));
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Fixed contract data, independent of production output.</summary>
    private static ReleaseObservation ReleasedGraph()
    {
        ObjectLiveness[] objects =
        [
            new("prepared", "PreparedInput", null, false),
            new("prepared.Bytes.array", "System.Byte[]", 90000, false),
            new("state", "DetachedState", null, false),
            new("state.Ram", "System.Byte[]", 65536, false),
            new("state.Video.ColorBuffer.array", "System.Byte[]", 40, false),
            new("rollback", "RollbackRoot", null, false),
            new("rollback.payload", "RuntimeSnapshot", null, false),
            new("rollback.payload._memory", "System.Byte[]", 65536, false)
        ];
        return new(objects.Select(value => value.Path).ToArray(), objects, []);
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Wrong data must reach and fail the actual release assertion.</summary>
    private static void Reject(ReleaseObservation wrong) =>
        Assert.ThrowsAny<XunitException>(() => AssertReleased(wrong));
}
