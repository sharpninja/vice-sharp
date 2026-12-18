using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>TR-CYCLE-001 AC4; missing observations also FR-VICE-001 AC4 / TEST-VICE-001 AC4.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class CpuPhi2AecContractTests
{
    /// <summary>Explicit phase. Undefined numeric values are distinct from valid phases.</summary>
    public enum Phase { Phi1 = 1, Phi2 = 2 }
    /// <summary>Explicit idle is valid; null is unavailable evidence, not idle.</summary>
    public enum Access { None = 0, Read = 1, Write = 2 }
    /// <summary>Synthetic timing evidence, not an actual x64sc or managed trace.</summary>
    public sealed record Observation(long HalfCycle, Phase? Phase, bool? Aec, Access? Access);
    /// <summary>Caller must specify the entire nonempty expected interval.</summary>
    public sealed record Sequence(long? First, long? Last, Observation[] Observations);

    /// <summary>All legal idle/access combinations and all forbidden accesses are explicit cases.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.PhaseCases), MemberType = typeof(OracleContractFixtures))]
    public void PhaseAecAccessTruthTable(int? phase, bool? aec, int? access, bool accepted, string? error)
    {
        ProveDecision(OracleContractFixtures.PhaseInput(phase, aec, access),
            new Decision(accepted, error, accepted ? null : 37));
    }

    /// <summary>Gap positions are explicitly stated, never derived by a second timing algorithm.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.IntervalCases), MemberType = typeof(OracleContractFixtures))]
    public void IntervalMustBeCompleteAndOrdered(string scenario, bool accepted, string? error, long? firstError)
    {
        ProveDecision(OracleContractFixtures.IntervalInput(scenario), new Decision(accepted, error, firstError));
    }
}
