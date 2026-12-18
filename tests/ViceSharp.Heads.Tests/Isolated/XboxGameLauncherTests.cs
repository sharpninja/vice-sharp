using FluentAssertions;
using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Heads.Tests.Models;
using Xunit;

namespace ViceSharp.Heads.Tests;

/// <summary>Retains the original payload case and all three disk/cartridge/failure subscenarios.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-05. Independent bytes, attachment and boot counters use only relative in-memory keys. Same assertions bind separately to real files/session in integration.</remarks>
[Trait("Category", "Heads")]
public sealed class XboxGameLauncherTests
{
    /// <summary>Accepts correct payload/boot observations and rejects each original assertion violation.</summary>
    [Fact]
    [Trait("AC", "AC-LAUNCH-05")]
    public async Task PayloadAttachAndBoot()
    {
        var ct = TestContext.Current.CancellationToken;
        await HeadsContractScenarios.XboxPayloadAttachAndBootAsync(new ScriptedHeadsContractProvider(), ct);
        ScriptedHeadsContractProvider.Fault[] faults = [
            ScriptedHeadsContractProvider.Fault.DiskFailure, ScriptedHeadsContractProvider.Fault.MissingAttachment,
            ScriptedHeadsContractProvider.Fault.WrongSlot, ScriptedHeadsContractProvider.Fault.WrongName,
            ScriptedHeadsContractProvider.Fault.WrongPayload, ScriptedHeadsContractProvider.Fault.MissingDiskBoot,
            ScriptedHeadsContractProvider.Fault.UnexpectedDiskReset, ScriptedHeadsContractProvider.Fault.MissingCartridgeReset,
            ScriptedHeadsContractProvider.Fault.UnexpectedCartridgeBoot, ScriptedHeadsContractProvider.Fault.AttachFailureSuccess,
            ScriptedHeadsContractProvider.Fault.AttachFailureBoot];
        foreach (var fault in faults)
        {
            Func<Task> wrong = () => HeadsContractScenarios.XboxPayloadAttachAndBootAsync(new ScriptedHeadsContractProvider(fault), ct);
            await wrong.Should().ThrowAsync<Exception>();
        }
    }
}
