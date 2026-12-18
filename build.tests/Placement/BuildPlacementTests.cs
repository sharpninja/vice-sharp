using ViceSharp.Build.Testing;
using Xunit;

namespace ViceSharp.Build.Tests.Placement;

/// <summary>
/// PLAN-NUKETESTS-001 step 3, TR-BUILD-001 ac-12: the placement and filter rules proved in
/// <see cref="BuildPlacementMockGateTests"/> bound to the real repository and the production filter.
/// </summary>
/// <remarks>2026-12-13: Retain the isolated filter/host portion without filesystem setup; environment cases and original fixture lifetimes are in the separate integration project. Build-tool maintenance; no new product acceptance criterion.</remarks>
public sealed class BuildPlacementTests
{

    /// <summary>
    /// TR-BUILD-001 ac-12. Use case: the BuildTest target selects tests by host.
    /// Acceptance: the production filter satisfies the host contract.
    /// </summary>
    [Fact]
    public void BuildTestFilter_ConformsToHostContract()
    {
        Assert.Empty(BuildTestFilterContract.Violations(BuildTestFilter.For));
    }
}
