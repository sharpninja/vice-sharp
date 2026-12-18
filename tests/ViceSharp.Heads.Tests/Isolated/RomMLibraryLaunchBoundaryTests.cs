using FluentAssertions;
using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Heads.Tests.Models;
using Xunit;

namespace ViceSharp.Heads.Tests;

/// <summary>Runs the same four attachment/recovery cases against independent controlled state.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-06 and FR-ROMM-RECENTS-001. Correct and deliberately wrong providers pass through the same original assertions; no filesystem or production view model is constructed.</remarks>
[Trait("Category", "Heads")]
public sealed class RomMLibraryLaunchBoundaryTests
{
    /// <summary>Retains failure status, notification, recents timing and next-game assertions.</summary>
    /// <param name="autostart">The original false/true row.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-LAUNCH-06")]
    public async Task AttachFailure_UpdatesObservableStatus_AndAllowsNextGame(bool autostart)
    {
        var ct = TestContext.Current.CancellationToken;
        await HeadsContractScenarios.AttachFailureAsync(new ScriptedHeadsContractProvider(), autostart, ct);
        ScriptedHeadsContractProvider.Fault[] faults = [
            ScriptedHeadsContractProvider.Fault.FailureSuccess, ScriptedHeadsContractProvider.Fault.FailureFileName,
            ScriptedHeadsContractProvider.Fault.FailureError, ScriptedHeadsContractProvider.Fault.FailureNotification,
            ScriptedHeadsContractProvider.Fault.PrematureRecents, ScriptedHeadsContractProvider.Fault.RetryFailure,
            ScriptedHeadsContractProvider.Fault.RetryPath, ScriptedHeadsContractProvider.Fault.RetryStatus,
            ScriptedHeadsContractProvider.Fault.RetryRecents];
        foreach (var fault in faults)
        {
            Func<Task> wrong = () => HeadsContractScenarios.AttachFailureAsync(new ScriptedHeadsContractProvider(fault), autostart, ct);
            await wrong.Should().ThrowAsync<Exception>();
        }
    }

    /// <summary>Retains successful launch, recents warning and next-game recovery assertions.</summary>
    /// <param name="autostart">The original false/true row.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("AC", "AC-LAUNCH-06")]
    public async Task RecentsRefreshFailure_PreservesLaunchSuccess_AndAllowsNextGame(bool autostart)
    {
        var ct = TestContext.Current.CancellationToken;
        await HeadsContractScenarios.RecentsRefreshFailureAsync(new ScriptedHeadsContractProvider(), autostart, ct);
        ScriptedHeadsContractProvider.Fault[] faults = [
            ScriptedHeadsContractProvider.Fault.RecentsLaunchFailure, ScriptedHeadsContractProvider.Fault.RecentsMessage,
            ScriptedHeadsContractProvider.Fault.RecentsWarning, ScriptedHeadsContractProvider.Fault.RecentsError,
            ScriptedHeadsContractProvider.Fault.RecentsRetryFailure, ScriptedHeadsContractProvider.Fault.RecentsRetryPath,
            ScriptedHeadsContractProvider.Fault.RecentsRetryStatus];
        foreach (var fault in faults)
        {
            Func<Task> wrong = () => HeadsContractScenarios.RecentsRefreshFailureAsync(new ScriptedHeadsContractProvider(fault), autostart, ct);
            await wrong.Should().ThrowAsync<Exception>();
        }
    }
}
