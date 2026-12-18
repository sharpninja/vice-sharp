using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>FR-VICE-001 AC1/AC3; TR-VICE-ORACLE-001 AC1; TEST-VICE-001 AC1.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class ImmutableViceOraclePreflightTests
{
    /// <summary>Known inputs have independently declared expected decisions and wrong-result controls.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.IdentityCases), MemberType = typeof(OracleContractFixtures))]
    public void IdentityAndInventory(string scenario, bool accepted, string? error)
    {
        ProveDecision(OracleContractFixtures.IdentityInput(scenario), new Decision(accepted, error));
    }

    /// <summary>Observed adapter call transcript; used instead of implementing an orchestrator.</summary>
    public interface IRunAudit
    {
        /// <summary>Record the preflight decision before any runner call.</summary>
        void Preflight(bool accepted);
        /// <summary>Record the parity-runner invocation.</summary>
        void Run();
        /// <summary>Record whether post-run inventory still matches.</summary>
        void Postflight(bool unchanged);
        /// <summary>Record final receipt acceptance.</summary>
        void Receipt(bool accepted);
    }

    /// <summary>Rejected preflight cannot run; changed postflight invalidates an otherwise accepted run.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.LifecycleCases), MemberType = typeof(OracleContractFixtures))]
    public void OrderedLifecycle(bool preflight, bool postflight)
    {
        var audit = Substitute.For<IRunAudit>();
        audit.Preflight(preflight);
        if (preflight) { audit.Run(); audit.Postflight(postflight); }
        audit.Receipt(preflight && postflight);
        AssertTranscript(audit, preflight, postflight);
        // Mutation: an additional runner call is forbidden, including after rejection.
        audit.Run();
        Rejects(() => AssertTranscript(audit, preflight, postflight));

        audit.ClearReceivedCalls();
        if (preflight) audit.Run(); // Mutation: run before acceptance is recorded.
        audit.Preflight(preflight);
        if (preflight) audit.Postflight(postflight);
        audit.Receipt(!(preflight && postflight));
        Rejects(() => AssertTranscript(audit, preflight, postflight));
    }

    /// <summary>The ordering assertion rejects early runner even if final receipt is otherwise correct.</summary>
    [Fact]
    public void RunnerBeforeRecordedAcceptanceIsRejectedIndependently()
    {
        var audit = Substitute.For<IRunAudit>();
        audit.Run(); audit.Preflight(true); audit.Postflight(true); audit.Receipt(true);
        Rejects(() => AssertTranscript(audit, true, true));
    }

    /// <summary>F-07: correct ordering cannot hide an inverted final receipt after either postflight result.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.PostflightCases), MemberType = typeof(OracleContractFixtures))]
    public void WrongReceiptAfterPostflightIsRejectedIndependently(bool unchanged)
    {
        var audit = Substitute.For<IRunAudit>();
        audit.Preflight(true); audit.Run(); audit.Postflight(unchanged); audit.Receipt(unchanged);
        AssertTranscript(audit, true, unchanged);

        audit.ClearReceivedCalls();
        audit.Preflight(true); audit.Run(); audit.Postflight(unchanged); audit.Receipt(!unchanged);
        Rejects(() => AssertTranscript(audit, true, unchanged));
    }

    /// <summary>F-07: an independently corrupted postflight argument is rejected even when the receipt is correct.</summary>
    [Theory]
    [MemberData(nameof(OracleContractFixtures.PostflightCases), MemberType = typeof(OracleContractFixtures))]
    public void WrongPostflightArgumentIsRejectedIndependently(bool unchanged)
    {
        var audit = Substitute.For<IRunAudit>();
        audit.Preflight(true); audit.Run(); audit.Postflight(unchanged); audit.Receipt(unchanged);
        AssertTranscript(audit, true, unchanged);

        audit.ClearReceivedCalls();
        audit.Preflight(true); audit.Run(); audit.Postflight(!unchanged); audit.Receipt(unchanged);
        Rejects(() => AssertTranscript(audit, true, unchanged));
    }
}
