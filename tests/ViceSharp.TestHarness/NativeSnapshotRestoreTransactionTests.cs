using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03 and PLAN-VSFLOCKSTEP-001 Slice 2.
/// Pin the observable ordering of a staged native restore and its rollback.
/// </summary>
public sealed class NativeSnapshotRestoreTransactionTests
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Transaction outcomes supplied by the test.</summary>
    public enum Scenario
    {
        Success,
        CanceledBeforeCommit,
        CanceledDuringCommit,
        SessionChanged,
        SessionReplaced,
        CaptureFailed,
        ApplyFailed,
        RollbackFailed
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Stable result and the order of live operations.</summary>
    private sealed record Outcome(
        string[] Actions, byte Ram, ulong Generation, EmulatorRunState RunState,
        string? Error, string? ApplyFault = null, string? RollbackFault = null);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-restore-after-session-close. Observe close and registry visibility.</summary>
    private sealed record CloseOutcome(bool OriginalVisibleWhileFinishing, string? RestoreError, string[] RestoreActions,
        bool ReplacementStillRegistered, byte ReplacementRam);

    /// <summary>
    /// Use case: Mock close contract rejects stale restore and removed replacement.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-restore-after-session-close. Reject the stale close/restore interleavings.
    /// </summary>
    [Fact]
    public void Mock_close_contract_rejects_stale_restore_and_removed_replacement()
    {
        var correct = new CloseOutcome(false, "SessionChanged", [], true, 34);
        AssertClose(correct);
        Reject(correct with { OriginalVisibleWhileFinishing = true });
        Reject(correct with { RestoreError = null, RestoreActions = ["capture", "apply"] });
        Reject(correct with { ReplacementStillRegistered = false });
        Reject(correct with { ReplacementRam = 91 });

        static void Reject(CloseOutcome wrong) => Assert.ThrowsAny<XunitException>(() => AssertClose(wrong));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-restore-after-session-close. The old transaction cannot enter managed apply.</summary>
    private static void AssertClose(CloseOutcome actual)
    {
        Assert.False(actual.OriginalVisibleWhileFinishing);
        Assert.Equal("SessionChanged", actual.RestoreError);
        Assert.Empty(actual.RestoreActions);
        Assert.True(actual.ReplacementStillRegistered);
        Assert.Equal(34, actual.ReplacementRam);
    }

    /// <summary>
    /// Use case: Mock restore contract rejects wrong session outcomes.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Prove the same assertions
    /// reject errors in operation ordering, state, and fault reporting.
    /// </summary>
    [Theory]
    [InlineData(Scenario.Success)]
    [InlineData(Scenario.CanceledBeforeCommit)]
    [InlineData(Scenario.CanceledDuringCommit)]
    [InlineData(Scenario.SessionChanged)]
    [InlineData(Scenario.SessionReplaced)]
    [InlineData(Scenario.CaptureFailed)]
    [InlineData(Scenario.ApplyFailed)]
    [InlineData(Scenario.RollbackFailed)]
    public void Mock_restore_contract_rejects_wrong_session_outcomes(Scenario scenario)
    {
        var scripted = scenario switch
        {
            Scenario.Success => new Outcome(["capture", "apply"], 91, 1, EmulatorRunState.Running, null),
            Scenario.CanceledBeforeCommit => new Outcome([], 17, 0, EmulatorRunState.Running, "Canceled"),
            Scenario.CanceledDuringCommit => new Outcome(["capture", "apply"], 91, 1, EmulatorRunState.Running, null),
            Scenario.SessionChanged => new Outcome([], 17, 1, EmulatorRunState.Running, "SessionChanged"),
            Scenario.SessionReplaced => new Outcome([], 17, 0, EmulatorRunState.Running, "SessionChanged"),
            Scenario.CaptureFailed => new Outcome(["capture"], 17, 0, EmulatorRunState.Running, "ManagedValidationFailed"),
            Scenario.ApplyFailed => new Outcome(["capture", "apply", "rollback"], 17, 0, EmulatorRunState.Running, "ManagedApplyFailed"),
            Scenario.RollbackFailed => new Outcome(["capture", "apply", "rollback"], 91, 0, EmulatorRunState.Stopped,
                "RollbackFailed", "ManagedApplyFailed", "RollbackFailed"),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };

        AssertOutcome(scenario, scripted);
        Reject(scripted with { Actions = [.. scripted.Actions, "apply"] });
        Reject(scripted with { Ram = 0xff });
        Reject(scripted with { Generation = scripted.Generation + 1 });
        Reject(scripted with { RunState = EmulatorRunState.Paused });
        Reject(scripted with { Error = "NativeReadFailed" });
        Reject(scripted with { ApplyFault = "StateExportFailed" });
        Reject(scripted with { RollbackFault = "ManagedValidationFailed" });

        void Reject(Outcome wrong) => Assert.ThrowsAny<XunitException>(() => AssertOutcome(scenario, wrong));
    }

    /// <summary>
    /// Use case: Host transaction obeys the mocked restore contract.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Bind the transaction to an
    /// actual registered, clocked C64. Fail after changing managed RAM so
    /// rollback has to recover live state before the gate releases.
    /// </summary>
    [Theory]
    [InlineData(Scenario.Success)]
    [InlineData(Scenario.CanceledBeforeCommit)]
    [InlineData(Scenario.CanceledDuringCommit)]
    [InlineData(Scenario.SessionChanged)]
    [InlineData(Scenario.SessionReplaced)]
    [InlineData(Scenario.CaptureFailed)]
    [InlineData(Scenario.ApplyFailed)]
    [InlineData(Scenario.RollbackFailed)]
    public async Task Host_transaction_obeys_the_mocked_restore_contract(Scenario scenario)
    {
        const ushort address = 0x0200;
        var (board, session, registry, transaction) = CreateOriginalTransactionRig();
        board.Bus.Write(address, 17);
        var context = transaction.Begin(session);

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        ApplyOriginalPreCommitScenario(scenario, cancellation, session, registry, address);

        var actions = new List<string>();
        string? error = null;
        try
        {
            transaction.Commit(context, Capture, Apply, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            error = "Canceled";
        }
        catch (ViceSnapshotCompatibilityException failure)
        {
            error = failure.Code.ToString();
        }
        AssertOriginalTransactionOutcome(scenario, actions, board, address, session, error);
        if (scenario == Scenario.RollbackFailed)
        {
            await AssertOriginalFaultedResumeAsync(registry, session).ConfigureAwait(true);
            Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Begin(session));
            await AssertOriginalFaultedInputAsync(registry, session).ConfigureAwait(true);
        }
        if (scenario == Scenario.SessionReplaced)
        {
            AssertOriginalReplacedSession(registry, session, address);
        }

        Action Capture()
        {
            RecordOriginalCaptureChecks(session, actions);
            if (scenario == Scenario.CaptureFailed)
                throw new InvalidOperationException("Scripted capture failure.");
            byte before = board.Bus.Peek(address);
            return () =>
            {
                RecordOriginalRollbackChecks(session, actions);
                if (scenario == Scenario.RollbackFailed)
                    throw new InvalidOperationException("Scripted rollback failure.");
                board.Bus.Write(address, before);
            };
        }

        void Apply()
        {
            RecordOriginalApplyChecks(session, actions);
            board.Bus.Write(address, 91);
            if (scenario == Scenario.CanceledDuringCommit)
                cancellation.Cancel();
            if (scenario is Scenario.ApplyFailed or Scenario.RollbackFailed)
                throw new InvalidOperationException("Scripted apply failure after changing RAM.");
        }
    }

    /// <summary>
    /// Use case: Closing Rejects Pending Native Restore Before Capture Finalization.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-restore-after-session-close.
    /// Use a recorder finalizer to probe the exact point where a close was
    /// previously visible to a pending restore and could remove its replacement.
    /// </summary>
    [Fact]
    public async Task ClosingRejectsPendingNativeRestoreBeforeCaptureFinalization()
    {
        const ushort address = 0x0200;
        const string sessionId = "close-native-restore";
        var board = C64ViceStartupTests.CreateMachine("c64c", 1);
        board.Bus.Write(address, 17);
        var session = new EmulatorRuntimeSession(sessionId, board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        var replacementBoard = C64ViceStartupTests.CreateMachine("c64c", 1);
        replacementBoard.Bus.Write(address, 34);
        var replacement = new EmulatorRuntimeSession(sessionId, replacementBoard.Architecture, replacementBoard);

        bool originalVisible = true;
        string? restoreError = null;
        var actions = new List<string>();
        var sink = Substitute.For<IVideoCaptureSink>();
        sink.When(recorder => recorder.Dispose()).Do(_ =>
        {
            originalVisible = registry.TryGet(sessionId, out var previous) && ReferenceEquals(previous, session);
            try
            {
                transaction.Commit(context, () =>
                {
                    actions.Add("capture");
                    return () => board.Bus.Write(address, 17);
                }, () =>
                {
                    actions.Add("apply");
                    board.Bus.Write(address, 91);
                }, CancellationToken.None);
            }
            catch (ViceSnapshotCompatibilityException failure)
            {
                restoreError = failure.Code.ToString();
            }
            registry.Replace(replacement);
        });
        session.BeginVideoCapture("close-probe", sink);

        var service = new EmulatorHostService(registry, Substitute.For<IEmulatorRuntimeFactory>());
        var result = await service.CloseSessionAsync(new SessionRequest(sessionId), TestContext.Current.CancellationToken);
        Assert.Equal(RpcStatusCode.Ok, result.Status.Code);
        sink.Received(1).Dispose();
        Assert.Equal(17, board.Bus.Peek(address));
        AssertClose(new CloseOutcome(originalVisible, restoreError, actions.ToArray(),
            registry.TryGet(sessionId, out var current) && ReferenceEquals(replacement, current), replacementBoard.Bus.Peek(address)));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Compare the outcome with the approved transaction rules.</summary>
    private static void AssertOutcome(Scenario scenario, Outcome actual)
    {
        bool committed = scenario is Scenario.Success or Scenario.CanceledDuringCommit;
        bool rollbackFailed = scenario == Scenario.RollbackFailed;
        Assert.Equal(committed || rollbackFailed ? 91 : 17, actual.Ram);
        Assert.Equal(committed || scenario == Scenario.SessionChanged ? 1UL : 0UL, actual.Generation);
        Assert.Equal(rollbackFailed ? EmulatorRunState.Stopped : EmulatorRunState.Running, actual.RunState);
        Assert.Equal(rollbackFailed ? "ManagedApplyFailed" : null, actual.ApplyFault);
        Assert.Equal(rollbackFailed ? "RollbackFailed" : null, actual.RollbackFault);

        string? error = scenario switch
        {
            Scenario.CanceledBeforeCommit => "Canceled",
            Scenario.SessionChanged or Scenario.SessionReplaced => "SessionChanged",
            Scenario.CaptureFailed => "ManagedValidationFailed",
            Scenario.ApplyFailed => "ManagedApplyFailed",
            Scenario.RollbackFailed => "RollbackFailed",
            _ => null
        };
        Assert.Equal(error, actual.Error);
        string[] actions = scenario switch
        {
            Scenario.Success or Scenario.CanceledDuringCommit => ["capture", "apply"],
            Scenario.CaptureFailed => ["capture"],
            Scenario.ApplyFailed or Scenario.RollbackFailed => ["capture", "apply", "rollback"],
            _ => []
        };
        Assert.Equal(actions, actual.Actions);
    }

    /// <summary>Performs the original cancellation or registry mutation before the transaction callbacks are created.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="scenario">Original scenario value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cancellation">Original cancellation value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="registry">Original registry value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="address">Original address value, reference or alias supplied at the unchanged execution point.</param>
    private static void ApplyOriginalPreCommitScenario(Scenario scenario, CancellationTokenSource cancellation, EmulatorRuntimeSession session, EmulatorRuntimeRegistry registry, ushort address)
    {
        if (scenario == Scenario.CanceledBeforeCommit)
            cancellation.Cancel();
        if (scenario == Scenario.SessionChanged)
        {
            lock (session.SyncRoot)
                session.RecordSnapshotMutation();
        }
        if (scenario == Scenario.SessionReplaced)
        {
            var replacement = C64ViceStartupTests.CreateMachine("c64c", 1);
            replacement.Bus.Write(address, 34);
            registry.Replace(new EmulatorRuntimeSession(session.SessionId, replacement.Architecture, replacement));
        }
    }

    /// <summary>Checks the original lock ownership then records capture, without moving its rollback closure.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="actions">Original actions value, reference or alias supplied at the unchanged execution point.</param>
    private static void RecordOriginalCaptureChecks(EmulatorRuntimeSession session, List<string> actions)
{
        Assert.True(System.Threading.Monitor.IsEntered(session.SyncRoot));
        Assert.True(System.Threading.Monitor.IsEntered(session.InputStateSyncRoot));
        actions.Add("capture");
}

    /// <summary>Checks the original rollback lock ownership before its original failure or RAM write.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="actions">Original actions value, reference or alias supplied at the unchanged execution point.</param>
    private static void RecordOriginalRollbackChecks(EmulatorRuntimeSession session, List<string> actions)
    {
        Assert.True(System.Threading.Monitor.IsEntered(session.SyncRoot));
        Assert.True(System.Threading.Monitor.IsEntered(session.InputStateSyncRoot));
        actions.Add("rollback");
    }

    /// <summary>Checks the original apply lock ownership before its original RAM mutation and cancellation.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="actions">Original actions value, reference or alias supplied at the unchanged execution point.</param>
    private static void RecordOriginalApplyChecks(EmulatorRuntimeSession session, List<string> actions)
{
        Assert.True(System.Threading.Monitor.IsEntered(session.SyncRoot));
        Assert.True(System.Threading.Monitor.IsEntered(session.InputStateSyncRoot));
        actions.Add("apply");
}

    /// <summary>Checks the same rejected Resume result while the original rollback-failure branch and callback remain in the caller.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="registry">Original registry value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>Completion of the original ordered asynchronous statements, retaining captured context.</returns>
    private static async Task AssertOriginalFaultedResumeAsync(EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session)
{
        var service = new EmulatorHostService(registry, Substitute.For<IEmulatorRuntimeFactory>());
        var resume = await service.ResumeAsync(new SessionRequest(session.SessionId), TestContext.Current.CancellationToken).ConfigureAwait(true);
        Assert.Equal(RpcStatusCode.FailedPrecondition, resume.Status.Code);
        Assert.Null(resume.EmulatorStatus);
        Assert.Equal(EmulatorRunState.Stopped, session.RunState);
}

    /// <summary>Checks the same rejected input operation after the unchanged transaction reentry assertion.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="registry">Original registry value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>Completion of the original ordered asynchronous statements, retaining captured context.</returns>
    private static async Task AssertOriginalFaultedInputAsync(EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session)
{
        var input = await new InputServiceHost(registry).SetRestoreStateAsync(session.SessionId, true,
            TestContext.Current.CancellationToken).ConfigureAwait(true);
        Assert.Equal(RpcStatusCode.FailedPrecondition, input.Status.Code);
}

    /// <summary>Checks the same replacement identity and RAM value after the original transaction outcome.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="registry">Original registry value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="address">Original address value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalReplacedSession(EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session, ushort address)
{
        Assert.True(registry.TryGet(session.SessionId, out var current));
        Assert.NotSame(session, current);
        Assert.Equal(34, current.Machine.Bus.Peek(address));
}

    /// <summary>Constructs and checks the original transaction outcome with the same ordered field reads.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="scenario">Original scenario value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="actions">Original actions value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="board">Original board value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="address">Original address value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="error">Original error value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalTransactionOutcome(Scenario scenario, List<string> actions, IMachine board, ushort address, EmulatorRuntimeSession session, string? error)
    {

        var result = new Outcome(actions.ToArray(), board.Bus.Peek(address), session.SnapshotMutationGeneration,
            session.RunState, error, session.SnapshotFault?.Apply.ToString(), session.SnapshotFault?.Rollback.ToString());
        AssertOutcome(scenario, result);
    }

    /// <summary>Constructs the same seeded board, running session, registry and transaction before any callback or cancellation scope is created.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-03. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <returns>The original board, session, registry and transaction reference aliases in a value tuple.</returns>
    private static (IMachine board, EmulatorRuntimeSession session, EmulatorRuntimeRegistry registry, NativeSnapshotRestoreTransaction transaction) CreateOriginalTransactionRig()
    {
        var board = C64ViceStartupTests.CreateMachine("c64c", 1);
        var session = new EmulatorRuntimeSession("snapshot-transaction", board.Architecture, board)
            { RunState = EmulatorRunState.Running };
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        return (board, session, registry, transaction);
    }
}
