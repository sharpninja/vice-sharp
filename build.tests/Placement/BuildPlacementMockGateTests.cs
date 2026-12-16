using Xunit;

namespace ViceSharp.Build.Tests.Placement;

/// <summary>
/// PLAN-NUKETESTS-001 step 2 mock gate for TR-BUILD-001 ac-12: each placement and filter rule runs
/// against fixture inputs and scripted fakes. Correct inputs pass; every wrong input is asserted to be
/// rejected (negative controls inside a passing suite).
/// </summary>
/// <remarks>2026-12-13: Retain the isolated filter/host portion without filesystem setup; environment cases and original fixture lifetimes are in the separate integration project. Build-tool maintenance; no new product acceptance criterion.</remarks>
public sealed class BuildPlacementMockGateTests
{

    /// <summary>
    /// TR-BUILD-001 ac-12. Use case: a correct host filter (scripted fake). Acceptance: no violations.
    /// </summary>
    [Fact]
    public void FilterContract_AcceptsCorrectFake()
    {
        Assert.Empty(BuildTestFilterContract.Violations(isLinux => isLinux ? null : "Host!=Linux"));
    }

    /// <summary>
    /// TR-BUILD-001 ac-12, negative controls. Use case: wrong host filters (scripted fakes): no filter on
    /// Windows, the exclusion applied on Linux too, an inverted selection, and a broader filter.
    /// Acceptance: each fake is rejected with at least one violation.
    /// </summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData("Host!=Linux", "Host!=Linux")]
    [InlineData(null, "Host=Linux")]
    [InlineData(null, "Host!=Linux&Category!=Slow")]
    [InlineData("", "")]
    public void FilterContract_RejectsWrongFakes(string? onLinux, string? onOther)
    {
        Assert.NotEmpty(BuildTestFilterContract.Violations(isLinux => isLinux ? onLinux : onOther));
    }
}
