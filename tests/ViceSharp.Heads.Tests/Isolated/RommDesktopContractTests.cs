using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Heads.Tests.Models;
using Xunit;

namespace ViceSharp.Heads.Tests;

/// <summary>Retains the original ten RomM methods and 46 cases using a permanent controlled provider.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, FR-ROMM-COVER-001 and FR-ROMM-COLLECT-001. Original assertion inputs and negative controls live in shared unattributed contracts; real UI/filesystem bindings belong only to Heads.IntegrationTests.</remarks>
public sealed class RommDesktopContractTests
{
    private readonly ITestOutputHelper _output;
    private static readonly ScriptedHeadsContractProvider Provider = new();
    /// <summary>Retains the original output helper.</summary>
    /// <param name="output">The original per-case output.</param>
    public RommDesktopContractTests(ITestOutputHelper output) => _output = output;
    /// <summary>Retains all 19 original scenario values and their ordering.</summary>
    public static TheoryData<string> DesktopCases => HeadsContractData.DesktopCases;
    /// <summary>Preserves the original layout assertion inputs.</summary>
    [Fact]
    public void Layout_PreservesNavigationAndConnectionActions() => HeadsContractScenarios.Layout(Provider);
    /// <summary>Preserves every missing-control/action rejection.</summary>
    [Fact]
    public void LayoutAssertions_RejectEveryMissingControlAndAction() => HeadsContractScenarios.LayoutAssertions();
    /// <summary>Preserves the original request and reverse-completion order.</summary>
    [Fact]
    public Task Cover_LastSelectionWins_EvenIfOldLoadIgnoresCancellation() => HeadsContractScenarios.CoverLastSelectionAsync(Provider);
    /// <summary>Preserves clear, cancellation and stale-result assertions.</summary>
    [Fact]
    public Task Cover_ClearCancelsPending_AndStaleResultCannotReappear() => HeadsContractScenarios.CoverClearAsync(Provider);
    /// <summary>Preserves the scripted detach boundary and explicit close lifetime.</summary>
    [Fact]
    public Task Cover_DetachingVisualCancelsPendingLoad() => HeadsContractScenarios.CoverDetachAsync(Provider);
    /// <summary>Preserves failure, fallback, recovery and null-result assertions.</summary>
    [Fact]
    public Task Cover_FailureShowsFallback_AndNextRequestWorks() => HeadsContractScenarios.CoverFailureAsync(Provider);
    /// <summary>Preserves wrong-reference, missing-cancellation and missing-clear controls.</summary>
    [Fact]
    public void CoverAssertions_RejectStaleImageMissingCancellationAndUnexpectedImage() => HeadsContractScenarios.CoverAssertions(Provider);
    /// <summary>Preserves second-before-first completion and stale-selection rejection.</summary>
    [Fact]
    public Task Detail_LastSelectionWins_WhenRequestsCompleteOutOfOrder() => HeadsContractScenarios.DetailLastSelectionAsync(Provider);
    /// <summary>Preserves each corruption/removal and adds approved numeric and extra-key controls.</summary>
    /// <param name="scenario">The original named row.</param>
    [Theory, MemberData(nameof(DesktopCases))]
    public void BehaviorAssertions_RejectEveryCorruptOrMissingObservation(string scenario) => HeadsContractScenarios.BehaviorAssertions(scenario);
    /// <summary>Runs the original assertions with fixed independent scripted observations.</summary>
    /// <param name="scenario">The original named row.</param>
    [Theory, MemberData(nameof(DesktopCases))]
    public Task DesktopBehavior_MatchesContract(string scenario) => HeadsContractScenarios.DesktopBehaviorAsync(Provider, scenario, _output);
}
