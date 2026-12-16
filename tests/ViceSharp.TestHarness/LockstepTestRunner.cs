namespace ViceSharp.TestHarness;

using System.Reflection;
using ViceSharp.Abstractions;

/// <summary>
/// Cycle accurate lockstep test runner that compares chip state after every cycle
/// </summary>
public abstract class LockstepTestRunner<TChip> where TChip : class, IClockedDevice
{
    protected TChip Chip { get; private set; } = null!;

    /// <summary>
    /// Execute single cycle and compare state
    /// </summary>
    public TestResult StepAndCompare()
    {
        EnsureInitialized();
        StepManaged();
        return CompareStates(GetActualState(), GetExpectedState());
    }

    protected void InitializeChip(TChip chip)
    {
        Chip = chip ?? throw new ArgumentNullException(nameof(chip));
    }

    protected virtual void StepManaged() => Chip.Tick();

    /// <summary>Capture the current chip state for the cycle comparison.</summary>
    /// <returns>The existing mutable concrete dictionary of chip fields.</returns>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Preserve the existing virtual concrete dictionary return contract and derived override binding. Exact member-only analyzer compatibility annotation; executable tokens and existing test contracts are retained. No new criterion or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation", Justification = "TR-CYCLE-001 ac-04: Preserve the existing virtual concrete dictionary return contract and derived override binding.")]
    protected virtual Dictionary<string, object?> GetActualState() => CaptureState(Chip);

    /// <summary>
    /// Reflection based state capture for all public and private fields
    /// </summary>
    /// <remarks>2026-12-12: TR-CYCLE-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-ten-profile-frame-bus-parity). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <param name="instance">The chip instance whose fields are captured.</param>
    /// <returns>The existing mutable concrete dictionary of reflected fields.</returns>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Preserve the existing protected concrete dictionary return contract used by derived state capture overrides. Exact member-only analyzer compatibility annotation; executable tokens and existing test contracts are retained. No new criterion or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation", Justification = "TR-CYCLE-001 ac-04: Preserve the existing protected concrete dictionary return contract used by derived state capture overrides.")]
    protected Dictionary<string, object?> CaptureState(object instance)
    {
        var state = new Dictionary<string, object?>(StringComparer.Ordinal);
        var type = instance.GetType();

        while (type is not null)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                state.TryAdd(field.Name, field.GetValue(instance));
            }

            type = type.BaseType;
        }

        return state;
    }

    /// <summary>
    /// Bitwise state comparison with exact matching
    /// </summary>
    /// <param name="actual">The observed chip-field dictionary.</param>
    /// <param name="expected">The independently expected chip-field dictionary.</param>
    /// <returns>The exact comparison result and ordered differences.</returns>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Preserve both existing protected concrete dictionary parameter types and caller binding. Exact member-only analyzer compatibility annotation; executable tokens and existing test contracts are retained. No new criterion or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation", Justification = "TR-CYCLE-001 ac-04: Preserve both existing protected concrete dictionary parameter types and caller binding.")]
    protected TestResult CompareStates(Dictionary<string, object?> actual, Dictionary<string, object?> expected)
    {
        var differences = new List<StateDifference>();

        foreach (var key in expected.Keys)
        {
            if (!actual.TryGetValue(key, out var actualValue))
            {
                differences.Add(new StateDifference(key, "MISSING", expected[key]));
                continue;
            }

            if (!ValuesEqual(actualValue, expected[key]))
            {
                differences.Add(new StateDifference(key, actualValue, expected[key]));
            }
        }

        return differences.Count == 0
            ? TestResult.Pass()
            : TestResult.Fail(differences);
    }

    /// <summary>Obtain the independently expected chip state.</summary>
    /// <returns>The existing concrete dictionary supplied by the derived runner.</returns>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Preserve the existing abstract concrete dictionary return contract implemented by derived runners. Exact member-only analyzer compatibility annotation; executable tokens and existing test contracts are retained. No new criterion or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation", Justification = "TR-CYCLE-001 ac-04: Preserve the existing abstract concrete dictionary return contract implemented by derived runners.")]
    protected abstract Dictionary<string, object?> GetExpectedState();

    private void EnsureInitialized()
    {
        if (Chip is null)
            throw new InvalidOperationException($"{GetType().Name} must call {nameof(InitializeChip)} before use.");
    }

    private static bool ValuesEqual(object? actual, object? expected)
    {
        if (ReferenceEquals(actual, expected))
            return true;

        if (actual is null || expected is null)
            return false;

        if (actual is Array actualArray && expected is Array expectedArray)
        {
            if (actualArray.Length != expectedArray.Length)
                return false;

            for (var i = 0; i < actualArray.Length; i++)
            {
                if (!ValuesEqual(actualArray.GetValue(i), expectedArray.GetValue(i)))
                    return false;
            }

            return true;
        }

        return Equals(actual, expected);
    }
}
// 2026-12-12: StateDifference is declared in StateDifference.cs; original source retained in the audit receipt.
