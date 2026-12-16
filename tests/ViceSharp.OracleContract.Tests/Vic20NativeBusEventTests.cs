using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>FR-VICE-001 AC4; TR-VICE-ORACLE-001 AC3/AC5; TEST-VICE-001 AC4.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class Vic20NativeBusEventTests
{
    /// <summary>Synthetic category capability and per-half-cycle native observation contract.</summary>
    public sealed record Stream(string Category, bool Capability, string Provenance,
        long ExpectedFirst, long ExpectedLast, long[] ObservedHalfCycles);

    /// <summary>All four categories independently exercise every provenance and observation defect.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.ObservationCategories), MemberType = typeof(OracleContractFixtures))]
    public void EveryCategoryRequiresActualCompleteObservations(string category)
    {
        foreach (var fixture in OracleContractFixtures.ObservationCases(category))
            ProveDecision(fixture.Input, fixture.Expected);
    }
}
