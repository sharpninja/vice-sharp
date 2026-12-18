using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>FR-VICE-001 AC2; TR-VICE-ORACLE-001 AC2; TEST-VICE-001 AC2.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class ImmutableViceWrapperBoundaryTests
{
    /// <summary>Reject forbidden destinations even when spelling or a link hides the native root.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.BoundaryCases), MemberType = typeof(OracleContractFixtures))]
    public void DestinationAndAfterState(string operation, string requested, string resolved,
        bool unchanged, bool accepted, string? error) =>
        ProveBoundary(new BoundaryRequest(operation, requested, unchanged),
            new BoundaryObservation(resolved, new Decision(accepted, error)));
}
