
namespace ViceSharp.TestHarness;

using System.Reflection;
using ViceSharp.Abstractions;

// 2026-12-12: TestResult is declared in TestResult.cs; original source retained in the audit receipt.

/// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Extracted into its matching file with declaration tokens, public contract, layout and existing documentation retained; no behavior or acceptance change.</remarks>
public readonly struct StateDifference
{
    public string FieldName { get; }
    public object? Actual { get; }
    public object? Expected { get; }

    public StateDifference(string fieldName, object? actual, object? expected)
    {
        FieldName = fieldName;
        Actual = actual;
        Expected = expected;
    }

    public override string ToString()
        => $"{FieldName}: Actual = {Actual}, Expected = {Expected}";
}
