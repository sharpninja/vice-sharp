
namespace ViceSharp.TestHarness;

using System.Reflection;
using ViceSharp.Abstractions;


/// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Extracted into its matching file with declaration tokens, public contract, layout and existing documentation retained; no behavior or acceptance change.</remarks>
public readonly struct TestResult
{
    public bool Passed { get; }
    public IReadOnlyList<StateDifference> Differences { get; }

    private TestResult(bool passed, List<StateDifference> differences)
    {
        Passed = passed;
        Differences = differences;
    }

    public static TestResult Pass() => new(true, new List<StateDifference>());
    /// <summary>Create a failed comparison using the supplied ordered differences.</summary>
    /// <param name="differences">The existing mutable concrete difference list.</param>
    /// <returns>A failed result retaining the supplied list.</returns>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Preserve the existing public concrete list parameter contract and caller binding. Exact member-only analyzer compatibility annotation; executable tokens and existing test contracts are retained. No new criterion or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation", Justification = "TR-CYCLE-001 ac-04: Preserve the existing public concrete list parameter contract and caller binding.")]
    public static TestResult Fail(List<StateDifference> differences) => new(false, differences);
}
