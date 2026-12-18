using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>FR-VICE-001 AC1/AC3; TR-VICE-ORACLE-001 AC4; TEST-VICE-001 AC3.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class ImmutableViceReceiptContractTests
{
    /// <summary>Test-local acceptance receipt fields; no live or native claims.</summary>
    public sealed record Receipt(OracleState Oracle, string? WrapperHash, string? WrapperVersion,
        string? Command, string? Scope, int Passed, int Failed, int Skipped, int Aborted);

    /// <summary>Every invalid receipt gets a wrong accepting result rejected by the same assertion.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.ReceiptCases), MemberType = typeof(OracleContractFixtures))]
    public void RequiredProvenanceAndCounts(string scenario, bool accepted, string? error)
    {
        ProveDecision(OracleContractFixtures.ReceiptInput(scenario), new Decision(accepted, error));
    }
}
