using global::Avalonia.Headless.XUnit;
using global::Avalonia.LogicalTree;
using global::Avalonia.Threading;
using System.Reflection;
using Microsoft.Extensions.Logging;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.AppExceptionTesting.AppExceptionAssertions;

namespace ViceSharp.Heads.Tests;

/// <summary>
/// Exercises the approved exception assertions against independent scripted observations.
/// 2026-11-26: APP-EXCEPTION-001 mock qualification for the twelve criteria in
/// TEST-APP-EXCEPTION-001, TEST-APP-EXCEPTION-002 and TEST-APP-EXCEPTION-003.
/// </summary>
public sealed class AppExceptionMockTests
{
    private static readonly Exception Primary = new InvalidOperationException("original");
    private static readonly Exception Secondary = new IOException("secondary");
    private static readonly Exception Independent = new InvalidOperationException("original");
    private const string BootstrapReport = "[Critical 101] Application fault at desktop-entry. Disposition: terminate";

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-003/log-before-disposal qualifies the no-stderr report assertions.</summary>
    [Theory]
    [InlineData(true, BootstrapReport, "", true)]
    [InlineData(false, "", BootstrapReport, true)]
    [InlineData(false, "", "", false)]
    [InlineData(true, BootstrapReport, BootstrapReport, false)]
    [InlineData(false, "", "[Error 101] unrelated record", false)]
    public void Bootstrap_destination_assertions_accept_one_fatal_report_and_reject_missing_or_duplicate_records(
        bool stderrAvailable, string stderr, string fallback, bool shouldPass)
    {
        void Verify() => AssertBootstrapDestination(stderrAvailable, stderr, fallback);
        if (shouldPass)
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Asserts that exactly one destination contains the expected primary report.</summary>
    private static void AssertBootstrapDestination(bool stderrAvailable, string stderr, string fallback)
    {
        Assert.Empty(stderrAvailable ? fallback : stderr);
        var reportLines = (stderrAvailable ? stderr : fallback).Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.StartsWith("[", StringComparison.Ordinal));
        Assert.Equal(BootstrapReport, Assert.Single(reportLines));
    }

    /// <summary>2026-11-26: binds the mock-proven destination assertions to the production ILogger.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Bound_bootstrap_reports_once_through_stderr_or_the_per_process_file(bool stderrAvailable)
    {
        using var stderr = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        using var fallback = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var logger = AppExceptionBoundary.CreateBootstrapLogger(() => stderrAvailable ? stderr : null, fallback.WriteLine);
        var owner = new AppExceptionBoundary(logger);
        var fault = new InvalidOperationException("bootstrap-destination-probe");
        Assert.Same(fault, Assert.Throws<InvalidOperationException>(() =>
            owner.Run<int>("desktop-entry", () => throw fault)));
        owner.ReportTerminal("clr-terminal", fault);

        AssertBootstrapDestination(stderrAvailable, stderr.ToString(), fallback.ToString());
        Assert.Contains(fault.Message, (stderrAvailable ? stderr : fallback).ToString(), StringComparison.Ordinal);
    }

    /// <summary>TEST-APP-EXCEPTION-001/inventory-and-limitations verifies owner and scope classification.</summary>
    [Theory]
    [InlineData("all")]
    [InlineData("missing-binding")]
    [InlineData("unclassified")]
    [InlineData("missing-limit")]
    public void Inventory_requires_every_boundary_to_be_classified_and_bound(string scenario)
    {
        string[] managed =
        [
            "desktop-entry", "mac-entry", "android-entry", "ios-entry", "helper-entry",
            "console-entry", "console-run", "console-shutdown", "desktop-dispatch",
            "desktop-owned-async", "desktop-shutdown", "host-session", "emulation-worker",
            "pacing-worker", "capture-worker", "capture-async", "clr-terminal", "task-unobserved",
        ];
        var fixture = Fixture("inventory");
        switch (scenario)
        {
            case "missing-binding": fixture.Remove("desktop-owned-async"); break;
            case "unclassified": fixture.Add("new-callback"); break;
            case "missing-limit": fixture.Remove("runtime-limit"); break;
        }

        Verify(scenario, () =>
        {
            Assert.Equal(managed.Length + 2, fixture.Count);
            Assert.All(managed, key => Assert.Contains(key, fixture, StringComparer.Ordinal));
            Assert.Contains("runtime-limit", fixture, StringComparer.Ordinal);
            Assert.Contains("legacy-xbox", fixture, StringComparer.Ordinal);
        }, positive: "all");
    }

    /// <summary>Qualifies each approved lifecycle, recovery and reporting event sequence.</summary>
    [Theory]
    [InlineData("registration-and-task-owner", "correct")]
    [InlineData("registration-and-task-owner", "no-observers")]
    [InlineData("registration-and-task-owner", "duplicate-observers")]
    [InlineData("registration-and-task-owner", "late-logger")]
    [InlineData("registration-and-task-owner", "dropped-task")]
    [InlineData("registration-and-task-owner", "late-task")]
    [InlineData("registration-and-task-owner", "no-cleanup")]
    [InlineData("terminal-and-unobserved", "correct")]
    [InlineData("terminal-and-unobserved", "resume-terminal")]
    [InlineData("terminal-and-unobserved", "unconditional-handled")]
    [InlineData("terminal-and-unobserved", "unobserved-as-fatal")]
    [InlineData("terminal-and-unobserved", "runtime-recovery")]
    [InlineData("success-and-cancel", "correct")]
    [InlineData("success-and-cancel", "normal-log")]
    [InlineData("success-and-cancel", "changed-result")]
    [InlineData("success-and-cancel", "changed-cancellation")]
    [InlineData("recover-eligible", "correct")]
    [InlineData("recover-eligible", "no-attempt")]
    [InlineData("recover-eligible", "retry")]
    [InlineData("recover-eligible", "early-resume")]
    [InlineData("recover-eligible", "wait-on-fault")]
    [InlineData("fault-isolation", "correct")]
    [InlineData("fault-isolation", "reuse-damaged")]
    [InlineData("fault-isolation", "change-healthy")]
    [InlineData("unsafe-and-recovery-failed", "correct")]
    [InlineData("unsafe-and-recovery-failed", "retry-unsafe")]
    [InlineData("unsafe-and-recovery-failed", "continue-failed")]
    [InlineData("unsafe-and-recovery-failed", "changed-exit-semantics")]
    [InlineData("log-before-disposal", "correct")]
    [InlineData("log-before-disposal", "dispose-first")]
    [InlineData("log-before-disposal", "exit-first")]
    [InlineData("log-before-disposal", "unbounded-finalization")]
    public void Lifecycle_assertions_detect_bad_boundary_interactions(string criterion, string scenario)
    {
        var calls = Fixture(criterion);
        switch (scenario)
        {
            case "no-observers": calls.Remove("register-observers"); break;
            case "duplicate-observers": calls.Insert(2, "register-observers"); break;
            case "late-logger": calls.Remove("logger-ready"); calls.Insert(3, "logger-ready"); break;
            case "dropped-task": calls.Remove("task-observed-by-owner"); break;
            case "late-task": calls.Remove("task-observed-by-owner"); calls.Add("task-observed-by-owner"); break;
            case "no-cleanup": calls.Remove("unregister-observers"); break;
            case "resume-terminal": calls.Insert(2, "resume-dispatch"); break;
            case "unconditional-handled": calls[1] = "dispatcher-handled"; break;
            case "unobserved-as-fatal": calls[^1] = "unobserved-terminate"; break;
            case "runtime-recovery": calls.Add("recover-clr"); break;
            default: ApplyRecoveryAndShutdownScenario(calls, scenario); break;
        }

        Verify(scenario, () => AssertLifecycle(criterion, calls));
    }

    private static void ApplyRecoveryAndShutdownScenario(List<string> calls, string scenario)
    {
        switch (scenario)
        {
            case "normal-log": calls.Add("log-cancellation"); break;
            case "changed-result": calls[0] = "success:1"; break;
            case "changed-cancellation": calls[1] = "cancel-as-failure"; break;
            case "no-attempt": calls.Remove("owner-recover"); break;
            case "retry": calls.Insert(2, "owner-recover"); break;
            case "early-resume": calls.Remove("resume"); calls.Insert(2, "resume"); break;
            case "wait-on-fault": calls.Insert(1, "wait-faulted-worker"); break;
            case "reuse-damaged": calls[1] = "attach-damaged"; break;
            case "change-healthy": calls[^1] = "healthy-changed"; break;
            case "retry-unsafe": calls.Insert(0, "recover-unsafe"); break;
            case "continue-failed": calls[^1] = "resume-failed"; break;
            case "changed-exit-semantics": calls[^1] = "complete-failed"; break;
            case "dispose-first": calls.Remove("dispose-logger"); calls.Insert(0, "dispose-logger"); break;
            case "exit-first": calls.Remove("exit:1"); calls.Insert(0, "exit:1"); break;
            case "unbounded-finalization": calls[2] = "finalize-without-budget"; break;
        }
    }

    /// <summary>TEST-APP-EXCEPTION-002 retains original causes across stops and secondary faults.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("replace-primary")]
    [InlineData("lose-primary")]
    [InlineData("lose-secondary")]
    [InlineData("wrong-stop-cause")]
    public void Recovery_retains_the_primary_and_preserves_secondary_faults(string scenario)
    {
        var logger = new RecordingLogger();
        Exception? result = scenario is "wrong-stop-cause" ? Secondary : Primary;
        if (scenario is not "lose-primary")
            Write(logger, 101, LogLevel.Critical, scenario is "replace-primary" ? Secondary : Primary, "stop");
        if (scenario is not "lose-secondary")
            Write(logger, 102, LogLevel.Error, Secondary, "cleanup");

        Verify(scenario, () =>
        {
            Assert.Same(Primary, result);
            Assert.Collection(logger.Calls, call => AssertLog(call, 101, LogLevel.Critical, Primary, "stop"),
                call => AssertLog(call, 102, LogLevel.Error, Secondary, "cleanup"));
        });
    }

    /// <summary>TEST-APP-EXCEPTION-003/record-content-and-context exercises ILogger with both severities.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("no-record")]
    [InlineData("no-original")]
    [InlineData("substitute-original")]
    [InlineData("wrong-level")]
    [InlineData("wrong-event")]
    [InlineData("missing-boundary")]
    [InlineData("missing-disposition")]
    [InlineData("credential-in-context")]
    [InlineData("payload-in-context")]
    public void Logging_assertions_detect_loss_of_context_or_sensitive_context(string scenario)
    {
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Error, Primary, "recovered");
        if (scenario is not "no-record")
        {
            Exception? exception = scenario switch
            {
                "no-original" => null,
                "substitute-original" => Independent,
                _ => Primary,
            };
            Write(logger, scenario is "wrong-event" ? 0 : 101,
                scenario is "wrong-level" ? LogLevel.Error : LogLevel.Critical,
                exception, scenario is "missing-disposition" ? "" : "terminate",
                scenario is "missing-boundary" ? "" : Boundary,
                scenario is "credential-in-context" ? Secret : scenario is "payload-in-context" ? Payload : null);
        }

        Verify(scenario, () => Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Error, Primary, "recovered"),
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate")));
    }

    /// <summary>TEST-APP-EXCEPTION-003/duplicate-incident distinguishes duplicate delivery from a distinct fault.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("duplicate-primary")]
    [InlineData("deduplicate-independent")]
    public void Reporting_keeps_exactly_one_primary_per_incident(string scenario)
    {
        var logger = new RecordingLogger();
        // Local and global callbacks carry the same original incident.
        Action local = () => Write(logger, 101, LogLevel.Critical, Primary, "stop");
        Action global = () =>
        {
            if (scenario is "duplicate-primary")
                Write(logger, 101, LogLevel.Critical, Primary, "stop");
            if (scenario is not "deduplicate-independent")
                Write(logger, 101, LogLevel.Critical, Independent, "stop");
        };
        local();
        global();

        Verify(scenario, () => Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "stop"),
            call => AssertLog(call, 101, LogLevel.Critical, Independent, "stop")));
    }

    /// <summary>TEST-APP-EXCEPTION-003/provider-failure supplies a throwing ILogger and verifies the fallout.</summary>
    [Theory]
    [InlineData("stop", "correct")]
    [InlineData("stop", "recursive-attempt")]
    [InlineData("stop", "masked-original")]
    [InlineData("stop", "blocked-disposition")]
    [InlineData("recover", "correct")]
    [InlineData("recover", "blocked-disposition")]
    public void Provider_failure_preserves_disposition_and_does_not_recurse(string disposition, string scenario)
    {
        var providerFault = new IOException("test sink");
        var logger = new RecordingLogger(providerFault);
        var level = disposition is "stop" ? LogLevel.Critical : LogLevel.Error;
        var failedReport = Record.Exception(() => Write(logger, 101, level, Primary, disposition));
        Assert.Same(providerFault, failedReport);
        if (scenario is "recursive-attempt")
            _ = Record.Exception(() => Write(logger, 102, LogLevel.Error, providerFault, "report"));
        Exception? exitCause = scenario is "masked-original" ? failedReport : Primary;
        string? observedOutcome = scenario is "blocked-disposition" ? null
            : disposition is "stop" ? "exit:1" : "resume-after-verified-recovery";

        Verify(scenario, () =>
        {
            AssertLog(Assert.Single(logger.Calls), 101, level, Primary, disposition);
            Assert.Same(Primary, exitCause);
            Assert.Equal(disposition is "stop" ? "exit:1" : "resume-after-verified-recovery", observedOutcome);
        });
    }

    /// <summary>2026-11-26: binds TEST-APP-EXCEPTION-001 success-and-cancel and registration-and-task-owner
    /// to the production entry and owned-task boundaries, sharing the mock gate's ILogger assertions.</summary>
    [Fact]
    public async Task Bound_entry_and_owned_task_preserve_results_and_report_the_original_failure()
    {
        var logger = new RecordingLogger();
        var owner = new AppExceptionBoundary(logger);
        Assert.Equal(0, owner.Run(Boundary, () => 0));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            owner.ObserveAsync(Boundary, () => Task.FromCanceled(cancellation.Token), cancellation.Token));
        Assert.Empty(logger.Calls);

        Assert.Same(Primary, Assert.Throws<InvalidOperationException>(() =>
            owner.Run<int>(Boundary, () => throw Primary)));
        owner.ReportTerminal(Boundary, Primary); // the local report subsequently reaches a global observer

        var ownedWork = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observed = owner.ObserveAsync(Boundary, () => ownedWork.Task, TestContext.Current.CancellationToken);
        ownedWork.SetException(Independent);
        Assert.Same(Independent, await Assert.ThrowsAsync<InvalidOperationException>(() => observed));
        Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate"),
            call => AssertLog(call, 101, LogLevel.Critical, Independent, "terminate"));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident qualifies
    /// assertions for independently owned failures that share one exception reference.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing-incident")]
    [InlineData("duplicate-primary")]
    [InlineData("wrong-original")]
    [InlineData("missing-secondary")]
    public void Terminal_incident_assertions_reject_cached_exception_deduplication(string scenario)
    {
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Critical, Primary, "terminate", "first-owner");
        if (scenario is not "missing-incident")
            Write(logger, 101, LogLevel.Critical, scenario is "wrong-original" ? Independent : Primary, "terminate", "second-owner");
        if (scenario is "duplicate-primary")
            Write(logger, 101, LogLevel.Critical, Primary, "terminate", "second-owner");
        if (scenario is not "missing-secondary")
            Write(logger, 102, LogLevel.Error, Secondary, "cleanup-failed", "second-owner");

        if (scenario is "correct")
            AssertIndependentTerminalIncidents(logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() => AssertIndependentTerminalIncidents(logger.Calls));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident checks both primary
    /// identities and the separate secondary diagnostic.
    /// </summary>
    private static void AssertIndependentTerminalIncidents(IReadOnlyList<LogCall> calls) =>
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate", "first-owner"),
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate", "second-owner"),
            call => AssertLog(call, 102, LogLevel.Error, Secondary, "cleanup-failed", "second-owner"));

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident and provider-failure
    /// qualify the assertions for terminal reports rejected before admission.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("reported-during-rejection")]
    [InlineData("retry-lost")]
    [InlineData("retry-duplicated")]
    [InlineData("wrong-primary")]
    public void Terminal_admission_assertions_reject_a_false_incident_claim(string scenario)
    {
        var logger = new RecordingLogger();
        if (scenario is not "retry-lost")
            Write(logger, 101, LogLevel.Critical, scenario is "wrong-primary" ? Independent : Primary, "terminate", "retried-owner");
        if (scenario is "retry-duplicated")
            Write(logger, 101, LogLevel.Critical, Primary, "terminate", "retried-owner");

        Verify(scenario, () => AssertTerminalAdmission(
            scenario is "reported-during-rejection", logger.Calls));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident verifies that a
    /// rejected notification leaves its original fault available for one later report.
    /// </summary>
    private static void AssertTerminalAdmission(bool loggedWhileRejected, IReadOnlyList<LogCall> laterReports)
    {
        Assert.False(loggedWhileRejected);
        AssertLog(Assert.Single(laterReports), 101, LogLevel.Critical, Primary, "terminate", "retried-owner");
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident binds admission
    /// to a real reporter while every terminal reservation is occupied.
    /// </summary>
    [Fact]
    public async Task Exhausted_terminal_slots_do_not_claim_a_rejected_incident()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var retried = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource[5];
        for (var i = 0; i < entered.Length; i++)
            entered[i] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var heldCount = 0;
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Primary))
            {
                retried.TrySetResult();
                return;
            }

            entered[Interlocked.Increment(ref heldCount) - 1].TrySetResult();
            HoldTerminalSink(release.Task);
        });
        var reporter = new AppExceptionBoundary(logger);
        var loggedWhileRejected = false;
        try
        {
            await reporter.ObserveAsync("enclosing-owner", async () =>
            {
                for (var i = 0; i < entered.Length; i++)
                {
                    reporter.ReportTerminal("held-terminal", new InvalidOperationException($"held {i}"));
                    await entered[i].Task.WaitAsync(timeout, cancellation).ConfigureAwait(true);
                }

                reporter.ReportTerminal("retried-owner", Primary);
                loggedWhileRejected = retried.Task.IsCompleted;
                release.TrySetResult();

                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                deadline.CancelAfter(timeout);
                while (!retried.Task.IsCompleted)
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    reporter.ReportTerminal("retried-owner", Primary);
                    await Task.Delay(10, deadline.Token).ConfigureAwait(true);
                }

                reporter.ReportTerminal("retried-owner", Primary);
            }, cancellation);
        }
        finally
        {
            release.TrySetResult();
        }

        Assert.Equal(5, heldCount);
        AssertTerminalAdmission(loggedWhileRejected,
            logger.Calls.Where(call => ReferenceEquals(call.Exception, Primary)).ToArray());
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-003/provider-failure holds a real sink attempt.</summary>
    private static void HoldTerminalSink(Task release) =>
        release.WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/provider-failure proves that suppressing
    /// provider reentry leaves the same exception available to its actual owner.
    /// </summary>
    [Fact]
    public void Reentrant_terminal_report_does_not_claim_the_following_owned_incident()
    {
        AppExceptionBoundary? reporter = null;
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Independent))
                reporter!.ReportTerminal("recursive-provider", Primary);
        });
        reporter = new AppExceptionBoundary(logger);
        var loggedWhileRejected = reporter.Run("enclosing-owner", () =>
        {
            reporter.ReportTerminal("provider-entry", Independent);
            var loggedRecursively = logger.Calls.Any(call => ReferenceEquals(call.Exception, Primary));
            reporter.ReportTerminal("retried-owner", Primary);
            reporter.ReportTerminal("retried-owner", Primary);
            return loggedRecursively;
        });

        Assert.Equal(2, logger.Calls.Count);
        AssertTerminalAdmission(loggedWhileRejected,
            logger.Calls.Where(call => ReferenceEquals(call.Exception, Primary)).ToArray());
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident binds the same
    /// cached exception to independent synchronous and asynchronous owners.
    /// </summary>
    [Fact]
    public async Task Independent_terminal_owners_each_report_the_same_cached_exception()
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var cancellation = TestContext.Current.CancellationToken;
        await reporter.ObserveAsync("enclosing-owner", async () =>
        {
            Assert.Same(Primary, Assert.Throws<InvalidOperationException>(() =>
                reporter.Run<int>("first-owner", () => throw Primary)));
            Assert.Same(Primary, await Assert.ThrowsAsync<InvalidOperationException>(() =>
                reporter.ObserveAsync("second-owner", async () =>
                {
                    await Task.Yield();
                    throw Primary;
                }, cancellation)).ConfigureAwait(true));
            reporter.ReportSecondary("second-owner", "cleanup-failed", Secondary);
        }, cancellation);

        AssertIndependentTerminalIncidents(logger.Calls);
    }

    /// <summary>2026-11-26: binds TEST-APP-EXCEPTION-002 to the fallback used by the real desktop owner.</summary>
    [Fact]
    public void Bound_recovery_runs_the_owner_once_and_keeps_cleanup_faults_distinct()
    {
        var logger = new RecordingLogger();
        var owner = new AppExceptionBoundary(logger);
        var events = new List<string> { "isolate" };
        var replacement = new object();
        var result = owner.Recover(Boundary, Primary, () =>
        {
            events.Add("owner-recover");
            return replacement;
        }, candidate =>
        {
            events.Add("verify-usable");
            return ReferenceEquals(replacement, candidate);
        });
        events.Add("resume");
        AssertLifecycle("recover-eligible", events);
        Assert.Same(replacement, result);

        Assert.Same(Independent, Assert.Throws<InvalidOperationException>(() =>
            owner.Recover<int>(Boundary, Independent, () => throw Secondary, _ => true)));
        Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Error, Primary, "recovered"),
            call => AssertLog(call, 101, LogLevel.Critical, Independent, "terminate"),
            call => AssertLog(call, 102, LogLevel.Error, Secondary, "fallback-failed"));
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-002/unsafe-and-recovery-failed rejects an unusable fallback.</summary>
    [Fact]
    public void Bound_recovery_rejects_unusable_state_and_preserves_the_stop_cause()
    {
        var logger = new RecordingLogger();
        var owner = new AppExceptionBoundary(logger);
        var attempts = 0;
        Assert.Same(Primary, Assert.Throws<InvalidOperationException>(() =>
            owner.Recover(Boundary, Primary, () => ++attempts, _ => false)));
        Assert.Equal(1, attempts);
        Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate"),
            call => AssertLog(call, 102, LogLevel.Error, Assert.IsType<InvalidOperationException>(call.Exception), "fallback-failed"));
        Assert.NotSame(Primary, logger.Calls[1].Exception);
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-002/fault-isolation and secondary-failure bind to host startup rollback.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bound_host_startup_releases_damaged_ownership_before_the_caller_can_recover(bool rollbackFails)
    {
        var logger = new RecordingLogger();
        var attempts = 0;
        var damagedHostAttached = true;
        var unsafeState = false;
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ViceSharp.Avalonia.Host.InProcessGrpcHost.WithStartupRollbackAsync(
                () => Task.FromException<int>(Primary),
                () =>
                {
                    attempts++;
                    if (rollbackFails)
                        return Task.FromException(Secondary);
                    damagedHostAttached = false;
                    return Task.CompletedTask;
                },
                new AppExceptionBoundary(logger),
                () => unsafeState = true));

        Assert.Same(Primary, error);
        Assert.Equal(1, attempts);
        Assert.Equal(rollbackFails, damagedHostAttached);
        Assert.Equal(rollbackFails, unsafeState);
        if (rollbackFails)
            Assert.Collection(logger.Calls,
                call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate", "host-startup"),
                call => AssertLog(call, 102, LogLevel.Error, Secondary, "rollback-failed", "host-startup"));
        else
            Assert.Empty(logger.Calls);
    }

    /// <summary>2026-11-26: binds TEST-APP-EXCEPTION-003/provider-failure to a throwing ILogger.</summary>
    [Fact]
    public void Bound_reporting_protects_the_original_disposition_from_a_throwing_provider()
    {
        var logger = new RecordingLogger(new IOException("test sink"));
        var owner = new AppExceptionBoundary(logger);
        Assert.Same(Primary, Assert.Throws<InvalidOperationException>(() =>
            owner.Run<int>(Boundary, () => throw Primary)));
        Assert.Equal(1, owner.Recover(Boundary, Independent, () => 1, candidate => candidate == 1));
        Assert.Collection(logger.Calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate"),
            call => AssertLog(call, 101, LogLevel.Error, Independent, "recovered"));
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-001 terminal-and-unobserved using the real Avalonia dispatcher.</summary>
    [AvaloniaFact]
    public void Bound_dispatcher_leaves_unsafe_fault_unhandled_then_removes_its_observer()
    {
        var dispatcher = Dispatcher.UIThread;
        var logger = new RecordingLogger();
        var detach = ViceSharp.Avalonia.App.ObserveDispatcher(dispatcher, new AppExceptionBoundary(logger));
        var unhandled = new List<Exception>();
        void ContainInTest(object sender, DispatcherUnhandledExceptionEventArgs args)
        {
            if (!args.Handled)
                unhandled.Add(args.Exception);
            args.Handled = true; // The test owns the injected fault and prevents runner exit.
        }

        dispatcher.UnhandledException += ContainInTest;
        try
        {
            dispatcher.Post(() => throw Primary);
            dispatcher.RunJobs();
            detach();
            dispatcher.Post(() => throw Independent);
            dispatcher.RunJobs();
            Assert.Collection(unhandled, fault => Assert.Same(Primary, fault), fault => Assert.Same(Independent, fault));
            AssertLog(Assert.Single(logger.Calls), 101, LogLevel.Critical, Primary, "terminate", "desktop-dispatch");
        }
        finally
        {
            dispatcher.UnhandledException -= ContainInTest;
            detach();
        }
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-003/log-before-disposal verifies real shutdown reporting order.</summary>
    [Fact]
    public void Bound_shutdown_reports_primary_failure_before_returning_control_to_the_exit_path()
    {
        var logger = new RecordingLogger();
        var guard = new AppExceptionBoundary(logger);
        Assert.Same(Primary, Assert.Throws<InvalidOperationException>(() =>
            ViceSharp.Avalonia.App.FinishShutdown(guard, () => Task.FromException(Primary), TimeSpan.FromSeconds(5))));
        AssertLog(Assert.Single(logger.Calls), 101, LogLevel.Critical, Primary, "terminate", "desktop-shutdown");
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-003/log-before-disposal exercises an expired finalization budget.</summary>
    [Fact]
    public void Bound_shutdown_releases_the_exit_path_when_cleanup_exceeds_its_budget()
    {
        var logger = new RecordingLogger();
        var guard = new AppExceptionBoundary(logger);
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            ViceSharp.Avalonia.App.FinishShutdown(guard, () => pending.Task, TimeSpan.Zero);
            Assert.False(pending.Task.IsCompleted);
            var report = Assert.Single(logger.Calls);
            AssertLog(report, 101, LogLevel.Error, Assert.IsType<TimeoutException>(report.Exception),
                "operation-stopped", "desktop-shutdown");
        }
        finally
        {
            pending.SetResult();
        }
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/secondary-failure. After the desktop
    /// exit path is released, preserve its timeout and report a later cleanup
    /// exception once as a separate failure under the same owner.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("wrong-owner")]
    [InlineData("replaces-timeout")]
    public void Late_cleanup_assertions_reject_missing_duplicate_or_misattributed_faults(string scenario)
    {
        var logger = new RecordingLogger();
        if (scenario is not "replaces-timeout")
            Write(logger, 101, LogLevel.Error, new TimeoutException(), "operation-stopped", "desktop-shutdown");
        if (scenario is not "missing")
            Write(logger, 102, LogLevel.Error, Secondary, "late-cleanup-failed",
                scenario is "wrong-owner" ? Boundary : "desktop-shutdown");
        if (scenario is "duplicate")
            Write(logger, 102, LogLevel.Error, Secondary, "late-cleanup-failed", "desktop-shutdown");

        if (scenario is "correct")
            AssertLateCleanupReports(logger.Calls, Secondary);
        else
            Assert.ThrowsAny<XunitException>(() => AssertLateCleanupReports(logger.Calls, Secondary));
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/secondary-failure binds the mock-proven
    /// reporting assertions to a real shutdown whose cleanup faults after timeout.
    /// </summary>
    [Fact]
    public async Task Bound_shutdown_reports_a_cleanup_fault_after_releasing_the_exit_path()
    {
        var secondaryReported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (call.Event.Id == 102)
                secondaryReported.TrySetResult();
        });
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            ViceSharp.Avalonia.App.FinishShutdown(new AppExceptionBoundary(logger), () => pending.Task, TimeSpan.Zero);
            Assert.False(pending.Task.IsCompleted);
            Assert.Single(logger.Calls);
            pending.SetException(Secondary);
            await secondaryReported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            AssertLateCleanupReports(logger.Calls, Secondary);
        }
        finally
        {
            pending.TrySetResult();
        }
    }

    /// <summary>Checks the shutdown outcome and secondary fault identity and disposition.</summary>
    private static void AssertLateCleanupReports(IReadOnlyList<LogCall> calls, Exception secondary)
    {
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Error, Assert.IsType<TimeoutException>(call.Exception),
                "operation-stopped", "desktop-shutdown"),
            call => AssertLog(call, 102, LogLevel.Error, secondary, "late-cleanup-failed", "desktop-shutdown"));
    }

    /// <summary>2026-12-22: TEST-APP-EXCEPTION-002/secondary-failure requires reporting a caught stage fault before a later stage is released.</summary>
    [Theory]
    [InlineData(false, "correct")]
    [InlineData(false, "waited-for-later-stage")]
    [InlineData(false, "missing")]
    [InlineData(false, "duplicate")]
    [InlineData(false, "wrong-owner")]
    [InlineData(true, "correct")]
    [InlineData(true, "waited-for-later-stage")]
    [InlineData(true, "missing")]
    [InlineData(true, "duplicate")]
    [InlineData(true, "wrong-owner")]
    public void Stage_fault_assertions_require_reporting_while_later_cleanup_is_pending(bool startup, string scenario)
    {
        var logger = new RecordingLogger();
        var boundary = startup ? "host-startup" : "desktop-shutdown";
        if (startup)
            Write(logger, 101, LogLevel.Critical, Primary, "terminate", boundary);
        Write(logger, startup ? 102 : 101, LogLevel.Error, new TimeoutException(),
            startup ? "rollback-failed" : "operation-stopped", boundary);

        void WriteStageFault() => Write(logger, 102, LogLevel.Error, Secondary,
            startup ? "rollback-late-failed" : "late-cleanup-failed",
            scenario is "wrong-owner" ? Boundary : boundary);

        if (scenario is not "missing")
            WriteStageFault();
        if (scenario is "duplicate")
            WriteStageFault();

        void Check() => AssertStageFaultBeforeCompletion(logger.Calls, startup, scenario is not "waited-for-later-stage");
        if (scenario is "correct")
            Check();
        else
            Assert.ThrowsAny<XunitException>(Check);
    }

    /// <summary>2026-12-22: checks the recorded owner and fault while the last cleanup stage is still held.</summary>
    private static void AssertStageFaultBeforeCompletion(IReadOnlyList<LogCall> calls, bool startup, bool laterStagePending)
    {
        Assert.True(laterStagePending);
        if (startup)
            AssertLateRollbackReports(calls);
        else
            AssertLateCleanupReports(calls, Secondary);
    }

    /// <summary>2026-12-22: TEST-APP-EXCEPTION-002/secondary-failure binds the qualified assertion to both deadline owners.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bound_cleanup_reports_a_stage_fault_before_the_next_stage_finishes(bool startup)
    {
        var triggerFault = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishCleanup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondaryReported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Secondary))
                secondaryReported.TrySetResult();
        });
        var reporter = new AppExceptionBoundary(logger);
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);

        async Task Cleanup(Action<Exception> recordFault)
        {
            await triggerFault.Task.WaitAsync(timeout, cancellation).ConfigureAwait(false);
            recordFault(Secondary);
            await finishCleanup.Task.WaitAsync(timeout, cancellation).ConfigureAwait(false);
        }

        try
        {
            if (startup)
            {
                var unsafeHost = false;
                var original = await Record.ExceptionAsync(() => ViceSharp.Avalonia.Host.InProcessGrpcHost.WithStartupRollbackAsync(
                    () => Task.FromException<int>(Primary), Cleanup, reporter, () => unsafeHost = true, TimeSpan.Zero));
                Assert.Same(Primary, original);
                Assert.True(unsafeHost);
            }
            else
            {
                ViceSharp.Avalonia.App.FinishShutdown(reporter, Cleanup, TimeSpan.Zero);
            }

            triggerFault.SetResult();
            await secondaryReported.Task.WaitAsync(timeout, cancellation);
            AssertStageFaultBeforeCompletion(logger.Calls, startup, !finishCleanup.Task.IsCompleted);
        }
        finally
        {
            triggerFault.TrySetResult();
            finishCleanup.TrySetResult();
        }
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure binds the same timeout assertions to collected shutdown failures.</summary>
    [Fact]
    public async Task Bound_shutdown_reports_collected_failure_after_its_budget()
    {
        var reported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Secondary))
                reported.TrySetResult();
        });
        var pending = new TaskCompletionSource<IReadOnlyList<Exception>>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            ViceSharp.Avalonia.App.FinishShutdown(new AppExceptionBoundary(logger), () => pending.Task, TimeSpan.Zero);
            Assert.False(pending.Task.IsCompleted);
            Assert.Single(logger.Calls);
            pending.SetResult([Secondary]);
            await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            AssertLateCleanupReports(logger.Calls, Secondary);
        }
        finally
        {
            pending.TrySetResult([]);
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure qualifies the original
    /// failure and later cleanup observations for a desktop window close.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("masked-primary")]
    [InlineData("missing-secondary")]
    [InlineData("duplicate-secondary")]
    [InlineData("wrong-boundary")]
    [InlineData("skipped-later-cleanup")]
    public void Desktop_close_assertions_require_primary_and_later_cleanup(string scenario)
    {
        var clientFault = new IOException("client dispose");
        var subscriptionFault = new InvalidOperationException("warp subscription dispose");
        var logger = new RecordingLogger();
        var escaped = scenario is "masked-primary" ? clientFault : Primary;
        Write(logger, 101, LogLevel.Critical, escaped, "terminate", "desktop-shutdown");
        if (scenario is not "missing-secondary")
            Write(logger, 102, LogLevel.Error, clientFault, "cleanup-failed",
                scenario is "wrong-boundary" ? Boundary : "desktop-shutdown");
        if (scenario is "duplicate-secondary")
            Write(logger, 102, LogLevel.Error, clientFault, "cleanup-failed", "desktop-shutdown");
        Write(logger, 102, LogLevel.Error, subscriptionFault, "cleanup-failed", "desktop-shutdown");
        string[] attempted = scenario is "skipped-later-cleanup" ? ["client"] : ["client", "subscription"];

        void Verify() => AssertDesktopClose(escaped, logger.Calls, attempted, Primary, clientFault, subscriptionFault);
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Checks that desktop shutdown preserves the first exception and attempts the later cleanup.</summary>
    private static void AssertDesktopClose(Exception? escaped, IReadOnlyList<LogCall> calls,
        IReadOnlyList<string> attempted, Exception primary, Exception clientFault, Exception subscriptionFault)
    {
        Assert.Equal(["client", "subscription"], attempted);
        Assert.Same(primary, escaped);
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Critical, primary, "terminate", "desktop-shutdown"),
            call => AssertLog(call, 102, LogLevel.Error, clientFault, "cleanup-failed", "desktop-shutdown"),
            call => AssertLog(call, 102, LogLevel.Error, subscriptionFault, "cleanup-failed", "desktop-shutdown"));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure binds the ordered
    /// shutdown assertions to the actual window owner and cancellation source.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bound_desktop_close_preserves_cancellation_and_later_dispose_failures(bool notificationThrows)
    {
        var primary = new InvalidOperationException("registered cancellation callback");
        var clientFault = new IOException("client dispose");
        var subscriptionFault = new InvalidOperationException("warp subscription dispose");
        var notificationFault = new InvalidOperationException("window closed subscriber");
        var attempted = new List<string>();
        var logger = new RecordingLogger();
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, DesktopCloseClient>();
        ((DesktopCloseClient)(object)host).OnDispose = () =>
        {
            attempted.Add("client");
            throw clientFault;
        };
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var window = new ViceSharp.Avalonia.MainWindow(new ViceSharp.Avalonia.Persistence.SessionPersistence(scratch),
            host, new AppExceptionBoundary(logger));
        var subscription = typeof(ViceSharp.Avalonia.MainWindow).GetField("_warpModeSubscription",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(subscription);
        subscription.SetValue(window, new ShutdownDisposable(() =>
        {
            attempted.Add("subscription");
            throw subscriptionFault;
        }));
        var registration = default(CancellationTokenRegistration);
        var closeNotifications = 0;
        window.Closed += (_, _) =>
        {
            closeNotifications++;
            if (notificationThrows)
                throw notificationFault;
        };
        window.Show();
        try
        {
            await window.RunOwnedDesktopTaskAsync(token =>
            {
                registration = token.Register(() => throw primary);
                return Task.CompletedTask;
            });
            var escaped = Record.Exception(() => window.Close());
            Assert.Equal(notificationThrows ? 4 : 3, logger.Calls.Count);
            AssertDesktopClose(escaped, logger.Calls.Take(3).ToArray(), attempted, primary, clientFault, subscriptionFault);
            Assert.Equal(1, closeNotifications);
            if (notificationThrows)
                AssertLog(logger.Calls[3], 102, LogLevel.Error, notificationFault, "cleanup-failed", "desktop-shutdown");
        }
        finally
        {
            registration.Dispose();
            if (window.IsVisible)
                window.Close();
        }
    }

    private sealed class ShutdownDisposable(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }

    /// <summary>TEST-APP-EXCEPTION-001/notification-semantics binds RPC and local failures to the actual poll owners.</summary>
    [AvaloniaTheory]
    [InlineData("frame-rpc", "desktop-render-tick", true)]
    [InlineData("frame-source", "desktop-render-tick", true)]
    [InlineData("status-rpc", "desktop-status-tick", true)]
    [InlineData("status-view", "desktop-status-tick", true)]
    [InlineData("frame-unavailable", "desktop-render-tick", false)]
    [InlineData("status-unavailable", "desktop-status-tick", false)]
    public async Task Desktop_poll_reports_unexpected_faults_and_keeps_transport_unavailability_quiet(
        string scenario, string boundary, bool reports)
    {
        var logger = new RecordingLogger();
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, DesktopPollClient>();
        var peer = (DesktopPollClient)(object)host;
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var window = new ViceSharp.Avalonia.MainWindow(new ViceSharp.Avalonia.Persistence.SessionPersistence(scratch),
            host, new AppExceptionBoundary(logger));
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (var timerField in new[] { "_renderTimer", "_statusTimer" })
            Assert.IsType<DispatcherTimer>(typeof(ViceSharp.Avalonia.MainWindow).GetField(timerField, fields)!.GetValue(window)).Stop();
        var frame = scenario.StartsWith("frame", StringComparison.Ordinal);
        var fault = scenario.EndsWith("unavailable", StringComparison.Ordinal) || scenario is "frame-source"
            ? new global::Grpc.Core.RpcException(new global::Grpc.Core.Status(global::Grpc.Core.StatusCode.Unavailable, "injected"))
            : (Exception)new InvalidOperationException("injected");
        peer.Scenario = scenario;
        peer.Fault = fault;
        if (scenario is "frame-source")
            typeof(ViceSharp.Avalonia.MainWindow).GetField("_localVideoFrameSource", fields)!
                .SetValue(window, new FaultingLocalFrameSource(fault));
        if (scenario is "status-view")
        {
            var display = Assert.IsType<ViceSharp.Avalonia.ViewModels.StatusBarViewModel>(
                typeof(ViceSharp.Avalonia.MainWindow).GetField("_statusBarViewModel", fields)!.GetValue(window));
            display.PropertyChanged += (_, _) => throw fault;
        }

        var member = typeof(ViceSharp.Avalonia.MainWindow).GetMethod(frame ? "RefreshFrameAsync" : "UpdateStatusAsync", fields);
        Assert.NotNull(member);
        try
        {
            var escaped = await Record.ExceptionAsync(() => Assert.IsAssignableFrom<Task>(member.Invoke(window, null)))
                .ConfigureAwait(true);
            if (reports)
            {
                Assert.Same(fault, escaped);
                AssertLog(Assert.Single(logger.Calls), 101, LogLevel.Critical, fault, "terminate", boundary);
            }
            else
            {
                Assert.Null(escaped);
                Assert.Empty(logger.Calls);
            }
        }
        finally
        {
            window.Close();
        }
    }

    public class DesktopPollClient : DispatchProxy
    {
        private readonly ViceSharp.Avalonia.Host.DisconnectedHostProtocolClient _client = new();
        public string Scenario { get; set; } = string.Empty;
        public Exception Fault { get; set; } = new InvalidOperationException();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
        {
            "get_SessionId" => "desktop-poll-session",
            "GetFrameAsync" when Scenario is "frame-rpc" or "frame-unavailable" => ValueTask.FromException<GetVideoFrameResponse>(Fault),
            "GetStatusAsync" when Scenario is "status-rpc" or "status-unavailable" => ValueTask.FromException<GetEmulatorStatusResponse>(Fault),
            "GetStatusAsync" when Scenario is "status-view" => ValueTask.FromResult(new GetEmulatorStatusResponse(RpcStatus.Unavailable("fresh status"), null)),
            _ => targetMethod?.Invoke(_client, args),
        };
    }

    private sealed class FaultingLocalFrameSource(Exception failure) : ILocalVideoFrameSource
    {
        public ValueTask<GetVideoFrameResponse> GetFrameAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw failure;

        public bool TryCopyFrameInto(string sessionId, Span<byte> destination, out int width, out int height, out long cycle)
            => throw failure;

        public bool TryGetFrameGeometry(string sessionId, out int width, out int height, out int bufferLength)
            => throw failure;
    }

    /// <summary>TEST-APP-EXCEPTION-001/observe-on-owner binds session metadata and late completion to window close.</summary>
    [AvaloniaTheory]
    [InlineData("publication-fault")]
    [InlineData("subscription-fault")]
    [InlineData("close-during-publication")]
    public async Task Desktop_session_change_reports_faults_and_blocks_late_subscription(string scenario)
    {
        var logger = new RecordingLogger();
        var fault = new IOException("injected session diagnostics fault");
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, DesktopPollClient>();
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var window = new ViceSharp.Avalonia.MainWindow(new ViceSharp.Avalonia.Persistence.SessionPersistence(scratch),
            host, new AppExceptionBoundary(logger));
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var subscriptionAttempts = 0;
        var owner = default(CancellationToken);
        window.Show();
        try
        {
            var callback = window.UpdateDiagnosticsSessionAsync(host.SessionId,
                (_, token) =>
                {
                    owner = token;
                    return scenario is "publication-fault" ? ValueTask.FromException(fault) : new ValueTask(release.Task);
                },
                (_, _) =>
                {
                    subscriptionAttempts++;
                    throw fault;
                });

            Assert.True(owner.CanBeCanceled);
            if (scenario is "close-during-publication")
            {
                Assert.False(callback.IsCompleted);
                window.Close();
                Assert.True(owner.IsCancellationRequested);
                release.SetResult();
                await callback.ConfigureAwait(true);
                Assert.Equal(0, subscriptionAttempts);
                Assert.Empty(logger.Calls);
                return;
            }

            release.SetResult();
            var escaped = await Record.ExceptionAsync(() => callback).ConfigureAwait(true);
            Assert.Same(fault, escaped);
            Assert.Equal(scenario is "subscription-fault" ? 1 : 0, subscriptionAttempts);
            AssertLog(Assert.Single(logger.Calls), 101, LogLevel.Critical, fault, "terminate", "desktop-session-changed");
        }
        finally
        {
            release.TrySetResult();
            if (window.IsVisible)
                window.Close();
        }
    }

    /// <summary>Supplies the ordinary disconnected host behavior with an independently controlled disposer.</summary>
    public class DesktopCloseClient : DispatchProxy, IDisposable
    {
        private readonly ViceSharp.Avalonia.Host.DisconnectedHostProtocolClient _client = new();
        public Action OnDispose { get; set; } = null!;
        public void Dispose() => OnDispose();

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Invoke(_client, args);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure qualifies capture
    /// retirement assertions for independently failing video, recorder and stream finalizers.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("replaced-primary")]
    [InlineData("lost-recorder-fault")]
    [InlineData("duplicate-stream-fault")]
    [InlineData("wrong-capture-owner")]
    [InlineData("skipped-stream")]
    public void Capture_retirement_assertions_require_every_original_finalizer_fault(string scenario)
    {
        var videoFault = new InvalidOperationException("video finalizer");
        var recorderFault = new InvalidOperationException("audio recorder finalizer");
        var streamFault = new IOException("audio stream finalizer");
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Error, scenario is "replaced-primary" ? videoFault : Primary,
            "operation-stopped", "emulation-session");
        Write(logger, 102, LogLevel.Error, videoFault, "capture-cleanup-failed", "emulation-session");
        if (scenario is not "lost-recorder-fault")
            Write(logger, 102, LogLevel.Error, recorderFault, "capture-cleanup-failed", "emulation-session");
        Write(logger, 102, LogLevel.Error, streamFault, "capture-cleanup-failed",
            scenario is "wrong-capture-owner" ? "desktop-shutdown" : "emulation-session");
        if (scenario is "duplicate-stream-fault")
            Write(logger, 102, LogLevel.Error, streamFault, "capture-cleanup-failed", "emulation-session");

        string[] attempted = scenario is "skipped-stream" ? ["video", "recorder"] : ["video", "recorder", "stream"];
        void Verify() => AssertCaptureRetirement(logger.Calls, attempted, Primary, videoFault, recorderFault, streamFault);
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Verifies the original emulation fault, every finalizer attempt, and each original cleanup exception.</summary>
    private static void AssertCaptureRetirement(IReadOnlyList<LogCall> calls, IReadOnlyList<string> attempted,
        Exception primary, Exception videoFault, Exception recorderFault, Exception streamFault)
    {
        Assert.Equal(["video", "recorder", "stream"], attempted);
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Error, primary, "operation-stopped", "emulation-session"),
            call => AssertLog(call, 102, LogLevel.Error, videoFault, "capture-cleanup-failed", "emulation-session"),
            call => AssertLog(call, 102, LogLevel.Error, recorderFault, "capture-cleanup-failed", "emulation-session"),
            call => AssertLog(call, 102, LogLevel.Error, streamFault, "capture-cleanup-failed", "emulation-session"));
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation qualifies the stop outcome for a muxed audio accept failure.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("active-registration")]
    [InlineData("active-video")]
    [InlineData("attached-tap")]
    [InlineData("leaked-recorder")]
    [InlineData("stalled-sibling")]
    [InlineData("reported-before-stop")]
    [InlineData("wrong-fault")]
    public void Muxed_audio_failure_assertions_require_an_isolated_stop(string scenario)
    {
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Error, scenario is "wrong-fault" ? Secondary : Primary,
            "operation-stopped", "capture-audio-accept");
        var observation = new MuxedAudioFailureObservation(
            RegisteredActive: scenario is "active-registration",
            VideoActive: scenario is "active-video",
            TapAttached: scenario is "attached-tap",
            RecorderReleased: scenario is not "leaked-recorder",
            HealthySiblingAdvanced: scenario is not "stalled-sibling",
            StoppedBeforeReport: scenario is not "reported-before-stop");

        void Verify() => AssertMuxedAudioFailure(observation, Primary, logger.Calls);
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>
    /// 2026-11-29: TEST-APP-EXCEPTION-002/fault-isolation qualifies the
    /// release assertion when another injected fault occurs during muxed capture teardown.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing-cleanup-report")]
    [InlineData("replaced-cleanup-fault")]
    [InlineData("replaced-primary-fault")]
    [InlineData("incomplete-release")]
    [InlineData("reported-before-stop")]
    [InlineData("stalled-sibling")]
    public void Muxed_audio_release_reports_independent_cleanup_failure(string scenario)
    {
        const string boundary = "capture-audio-accept";
        var logger = new RecordingLogger();
        if (scenario is not "missing-cleanup-report")
            Write(logger, 102, LogLevel.Error, scenario is "replaced-cleanup-fault" ? Primary : Secondary, "cleanup-failed", boundary);
        Write(logger, 101, LogLevel.Error, scenario is "replaced-primary-fault" ? Secondary : Primary, "operation-stopped", boundary);
        var observation = new MuxedAudioFailureObservation(
            RegisteredActive: false, VideoActive: false, TapAttached: false,
            RecorderReleased: scenario is not "incomplete-release",
            HealthySiblingAdvanced: scenario is not "stalled-sibling",
            StoppedBeforeReport: scenario is not "reported-before-stop");

        Verify(scenario, () => AssertMuxedAudioFailure(observation, Primary, logger.Calls, Secondary));
    }

    /// <summary>
    /// TEST-APP-EXCEPTION-002/secondary-failure qualifies ordered startup
    /// cleanup assertions without changing the initiating fault.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing-stream-disposal")]
    [InlineData("replaced-primary")]
    [InlineData("replaced-cleanup")]
    [InlineData("missing-secondary")]
    public void Capture_start_cleanup_assertions_keep_primary_and_both_release_attempts(string scenario)
    {
        var logger = new RecordingLogger();
        if (scenario is not "missing-secondary")
            Write(logger, 102, LogLevel.Error, scenario is "replaced-cleanup" ? Primary : Secondary,
                "rollback-failed", "capture-audio-start");
        string[] released = scenario is "missing-stream-disposal" ? ["recorder"] : ["recorder", "stream"];
        var fault = scenario is "replaced-primary" ? Secondary : Primary;
        Verify(scenario, () => AssertCaptureStartCleanup(fault, released, logger.Calls));
    }

    /// <summary>Checks both cleanup attempts and the original primary and secondary faults.</summary>
    private static void AssertCaptureStartCleanup(Exception fault, IReadOnlyList<string> released, IReadOnlyList<LogCall> calls)
    {
        Assert.Same(Primary, fault);
        Assert.Equal(["recorder", "stream"], released);
        AssertLog(Assert.Single(calls), 102, LogLevel.Error, Secondary, "rollback-failed", "capture-audio-start");
    }

    /// <summary>2026-12-18: qualifies TEST-APP-EXCEPTION-002/secondary-failure at the actual audio service result and ownership boundary.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("wrong-code")]
    [InlineData("wrong-primary")]
    [InlineData("missing-recorder-disposal")]
    [InlineData("missing-stream-disposal")]
    [InlineData("missing-secondary")]
    [InlineData("replaced-secondary")]
    [InlineData("replaced-incumbent")]
    [InlineData("registered-failed-capture")]
    public void Audio_service_start_rejection_assertions_discriminate(string scenario)
    {
        var logger = new RecordingLogger();
        if (scenario is not "missing-secondary")
            Write(logger, 102, LogLevel.Error, scenario is "replaced-secondary" ? Independent : Secondary,
                "rollback-failed", "capture-audio-start");
        var result = new StartCaptureResponse(
            new RpcStatus(scenario is "wrong-code" ? RpcStatusCode.InvalidArgument : RpcStatusCode.FailedPrecondition,
                scenario is "wrong-primary" ? "cleanup exception replaced the rejection" : "Audio is already being recorded for this session."),
            null);
        string[] released = scenario switch
        {
            "missing-recorder-disposal" => ["stream"],
            "missing-stream-disposal" => ["recorder"],
            _ => ["recorder", "stream"],
        };
        Verify(scenario, () => AssertAudioServiceStartRejection(result, released, logger.Calls,
            scenario is not "replaced-incumbent", scenario is "registered-failed-capture" ? 1 : 0));
    }

    /// <summary>2026-12-18: verifies both rejected resources, the original service outcome and the remaining tap owner.</summary>
    private static void AssertAudioServiceStartRejection(StartCaptureResponse result, IReadOnlyList<string> released,
        IReadOnlyList<LogCall> calls, bool incumbentRetained, int registeredCaptures)
    {
        Assert.Equal(RpcStatusCode.FailedPrecondition, result.Status.Code);
        Assert.Equal("Audio is already being recorded for this session.", result.Status.Message, StringComparer.Ordinal);
        Assert.Null(result.Capture);
        Assert.True(incumbentRetained);
        Assert.Equal(0, registeredCaptures);
        Assert.Equal(["recorder", "stream"], released, StringComparer.Ordinal);
        AssertLog(Assert.Single(calls), 102, LogLevel.Error, Secondary, "rollback-failed", "capture-audio-start");
    }

    /// <summary>2026-12-18: exercises TEST-APP-EXCEPTION-002/secondary-failure through StartCaptureAsync and a real session tap.</summary>
    [Fact]
    public async Task Audio_service_rejects_new_recorder_and_releases_both_untransferred_resources()
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var registry = new EmulatorRuntimeRegistry(reporter);
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var tap = new CaptureAudioTap();
        var session = new EmulatorRuntimeSession("audio-reject", architecture, new ArchitectureBuilder().Build(architecture))
        {
            AudioCaptureTap = tap,
        };
        registry.Add(session);
        using var incumbent = new FailingCaptureFinalizer(() => { });
        var released = new List<string>();
        IAudioRecorder CreateCompetingRecorder(StartCaptureRequest request, string format, out Stream? stream)
        {
            tap.AttachRecorder(incumbent);
            stream = new FailingCaptureStream(() => released.Add("stream"));
            return new FailingCaptureFinalizer(() =>
            {
                released.Add("recorder");
                throw Secondary;
            });
        }

        var service = new CaptureServiceHost(registry, CreateCompetingRecorder, reporter);
        var response = await service.StartCaptureAsync(
            new StartCaptureRequest(session.SessionId, CaptureKind.Audio, "capture.wav", "wav"),
            TestContext.Current.CancellationToken);
        AssertAudioServiceStartRejection(response, released, logger.Calls,
            ReferenceEquals(incumbent, tap.DetachRecorder()), session.CaptureSessions.Count);
    }

    /// <summary>2026-12-18: qualifies TEST-APP-EXCEPTION-002/secondary-failure while a created encoder and a pending accept are owned by startup.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("wrong-primary")]
    [InlineData("no-live-encoder")]
    [InlineData("orphaned-encoder")]
    [InlineData("open-listener")]
    [InlineData("no-pending-accept")]
    [InlineData("late-client-left")]
    [InlineData("missing-secondary")]
    [InlineData("wrong-secondary")]
    public void Video_startup_rollback_assertions_discriminate(string scenario)
    {
        var logger = new RecordingLogger();
        if (scenario is not "missing-secondary")
            Write(logger, 102, LogLevel.Error, scenario is "wrong-secondary" ? Independent : Secondary,
                "rollback-failed", "capture-video-start");
        var observation = new VideoStartupRollbackObservation(
            scenario is "wrong-primary" ? Independent : Primary,
            EncoderWasRunning: scenario is not "no-live-encoder",
            EncoderExited: scenario is not "orphaned-encoder",
            AudioListenerClosed: scenario is not "open-listener",
            AcceptPendingAtRollback: scenario is not "no-pending-accept",
            LateClientClosed: scenario is not "late-client-left");
        Verify(scenario, () => AssertVideoStartupRollback(observation, Primary, Secondary, logger.Calls));
    }

    /// <summary>2026-12-18: qualifies the process outcome for TEST-APP-EXCEPTION-002/unsafe-and-recovery-failed after a desktop shutdown fault.</summary>
    [Theory]
    [InlineData(1, true, "", true)]
    [InlineData(0, true, "", false)]
    [InlineData(134, true, "", false)]
    [InlineData(1, false, "", false)]
    [InlineData(1, true, "Unhandled exception. System.ObjectDisposedException", false)]
    [InlineData(1, true, "[Critical 101] Application fault at clr-terminal. Disposition: terminate", false)]
    public void Orderly_desktop_shutdown_failure_assertions_discriminate(
        int exitCode, bool originalRetained, string error, bool expected)
    {
        void Check() => AssertOrderlyDesktopShutdownFailure(exitCode, originalRetained, error);
        if (expected)
            Check();
        else
            Assert.ThrowsAny<XunitException>(Check);
    }

    /// <summary>Qualifies the ownership and original-exception checks for TEST-APP-EXCEPTION-002/unsafe-and-recovery-failed.</summary>
    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, false, false)]
    [InlineData(false, false, false, true)]
    [InlineData(false, true, true, false)]
    [InlineData(false, false, true, false)]
    public void Desktop_shutdown_handoff_assertions_discriminate(
        bool entryConsumesStatus, bool recorded, bool preserved, bool valid)
    {
        void Check() => AssertDesktopShutdownHandoff(entryConsumesStatus, recorded, preserved ? Primary : null);
        if (valid)
            Check();
        else
            Assert.ThrowsAny<XunitException>(Check);
    }

    /// <summary>Checks that only an entry point consuming failure status retains the original exception.</summary>
    private static void AssertDesktopShutdownHandoff(bool entryConsumesStatus, bool recorded, Exception? retained)
    {
        Assert.Equal(entryConsumesStatus, recorded);
        Assert.Same(entryConsumesStatus ? Primary : null, retained);
    }

    /// <summary>Checks the actual application with both direct and status-aware desktop entry points.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Desktop_shutdown_handoff_requires_a_status_aware_entry_point(bool entryConsumesStatus)
    {
        var app = new ViceSharp.Avalonia.App
        {
            ApplicationLifetime = new global::Avalonia.Controls.ApplicationLifetimes.ClassicDesktopStyleApplicationLifetime(),
        };
        if (entryConsumesStatus)
            app.EnableManagedDesktopShutdownStatus();

        var recorded = app.TryRecordDesktopShutdownFault(Primary);
        app.TryRecordDesktopShutdownFault(Secondary);
        AssertDesktopShutdownHandoff(entryConsumesStatus, recorded, app.DesktopShutdownFault);
    }

    /// <summary>TEST-APP-EXCEPTION-002/secondary-failure binds both disposal attempts to capture startup rollback.</summary>
    [Fact]
    public void Audio_start_cleanup_keeps_primary_when_recorder_disposal_throws()
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var released = new List<string>();
        var recorder = new CaptureStartResource(() =>
        {
            released.Add("recorder");
            throw Secondary;
        });
        var stream = new CaptureStartResource(() => released.Add("stream"));

        Action failStart = () =>
        {
            try
            {
                throw Primary;
            }
            finally
            {
                CaptureServiceHost.ReleaseFailedAudioStart(reporter, recorder, stream);
            }
        };
        var fault = Assert.Throws<InvalidOperationException>(failStart);
        AssertCaptureStartCleanup(fault, released, logger.Calls);
    }

    private sealed class CaptureStartResource(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure binds the assertions
    /// to the registry's actual retirement and finalization of video and audio capture.
    /// </summary>
    [Fact]
    public async Task Bound_retirement_reports_every_capture_finalizer_failure()
    {
        var primary = new InvalidOperationException("emulation failure");
        var videoFault = new InvalidOperationException("video finalizer");
        var recorderFault = new InvalidOperationException("audio recorder finalizer");
        var streamFault = new IOException("audio stream finalizer");
        var lastReport = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, streamFault))
                lastReport.TrySetResult();
        });
        var registry = new EmulatorRuntimeRegistry(new AppExceptionBoundary(logger));
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var tap = new CaptureAudioTap();
        var retired = new EmulatorRuntimeSession("retired", architecture, builder.Build(architecture))
        {
            AudioCaptureTap = tap,
        };
        var sibling = new EmulatorRuntimeSession("sibling", architecture, builder.Build(architecture));
        registry.Add(retired);
        registry.Add(sibling);
        var attempted = new List<string>();
        retired.BeginVideoCapture("video", new FailingCaptureFinalizer(() => Fail("video", videoFault)));
        retired.BeginAudioCapture("audio", new FailingCaptureFinalizer(() => Fail("recorder", recorderFault)),
            new FailingCaptureStream(() => Fail("stream", streamFault)));

        registry.DetachFaultedSession(retired, primary);
        await lastReport.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.False(registry.TryGet(retired.SessionId, out _));
        Assert.True(registry.TryGet(sibling.SessionId, out var registered));
        Assert.Same(sibling, registered);
        Assert.False(retired.IsVideoCaptureActive);
        Assert.False(retired.IsAudioCaptureActive);
        Assert.False(tap.IsRecording);
        AssertCaptureRetirement(logger.Calls, attempted, primary, videoFault, recorderFault, streamFault);

        void Fail(string stage, Exception fault)
        {
            attempted.Add(stage);
            throw fault;
        }
    }

    /// <summary>Injects a failure into one actual capture disposal step.</summary>
    private sealed class FailingCaptureFinalizer(Action finalize) : IVideoCaptureSink, IAudioRecorder
    {
        public int FrameCount => 0;
        public string PaletteId { get; set; } = string.Empty;
        public int SampleRate => 44100;
        public int Channels => 1;
        public void CaptureFrame(ReadOnlySpan<byte> bgra, int width, int height) { }
        public void WriteSamples(ReadOnlySpan<short> samples) { }
        public void Stop() => finalize();
        public void Dispose() => Stop();
    }

    /// <summary>Injects a failure after the actual stream has closed.</summary>
    private sealed class FailingCaptureStream(Action finalize) : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                finalize();
        }
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/secondary-failure. Startup rollback
    /// keeps its original failure and reports a later rollback fault separately.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing-late-fault")]
    [InlineData("wrong-owner")]
    [InlineData("missing-timeout")]
    [InlineData("wrong-primary")]
    public void Late_startup_rollback_assertions_reject_bad_reports(string scenario)
    {
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Critical, scenario is "wrong-primary" ? Independent : Primary,
            "terminate", "host-startup");
        if (scenario is not "missing-timeout")
            Write(logger, 102, LogLevel.Error, new TimeoutException(), "rollback-failed", "host-startup");
        if (scenario is not "missing-late-fault")
            Write(logger, 102, LogLevel.Error, Secondary, "rollback-late-failed",
                scenario is "wrong-owner" ? Boundary : "host-startup");

        if (scenario is "correct")
            AssertLateRollbackReports(logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() => AssertLateRollbackReports(logger.Calls));
    }

    /// <summary>Asserts the startup exception, deadline, and later failure in observation order.</summary>
    private static void AssertLateRollbackReports(IReadOnlyList<LogCall> calls)
    {
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Critical, Primary, "terminate", "host-startup"),
            call => AssertLog(call, 102, LogLevel.Error, Assert.IsType<TimeoutException>(call.Exception),
                "rollback-failed", "host-startup"),
            call => AssertLog(call, 102, LogLevel.Error, Secondary, "rollback-late-failed", "host-startup"));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation and secondary-failure
    /// require the rollback deadline to include synchronous cleanup before a task is returned.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("waited-for-cleanup")]
    [InlineData("replaced-primary")]
    [InlineData("allowed-fallback")]
    public void Startup_rollback_deadline_assertions_include_synchronous_cleanup(string scenario)
    {
        var primary = new InvalidOperationException("startup");
        var observed = scenario is "replaced-primary" ? new TimeoutException() : (Exception)primary;
        if (scenario is "correct")
            AssertStartupRollbackDeadline(primary, observed, returnedBeforeRelease: true, fallbackSuppressed: true);
        else
            Assert.ThrowsAny<XunitException>(() => AssertStartupRollbackDeadline(
                primary, observed, scenario is not "waited-for-cleanup", scenario is not "allowed-fallback"));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation verifies bounded
    /// return, primary exception identity, and suppression of unsafe fallback.
    /// </summary>
    private static void AssertStartupRollbackDeadline(
        Exception primary, Exception? observed, bool returnedBeforeRelease, bool fallbackSuppressed)
    {
        Assert.True(returnedBeforeRelease);
        Assert.Same(primary, observed);
        Assert.True(fallbackSuppressed);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation and secondary-failure
    /// bind the qualified deadline assertions to a synchronously blocked cleanup.
    /// </summary>
    [Fact]
    public async Task Bound_startup_rollback_deadline_covers_cleanup_before_a_task_is_returned()
    {
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lateFault = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Secondary))
                lateFault.TrySetResult();
        });
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        var fallbackSuppressed = false;

        Task Rollback()
        {
            entered.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("The regression test did not release the rollback.");
            throw Secondary;
        }

        var startup = Task.Run(() => Record.ExceptionAsync(() =>
            ViceSharp.Avalonia.Host.InProcessGrpcHost.WithStartupRollbackAsync(
                () => Task.FromException<int>(Primary), Rollback,
                new AppExceptionBoundary(logger), () => fallbackSuppressed = true,
                TimeSpan.FromMilliseconds(100))).AsTask(), cancellation);
        try
        {
            await entered.Task.WaitAsync(timeout, cancellation);
            var observed = await startup.WaitAsync(timeout, cancellation);
            AssertStartupRollbackDeadline(Primary, observed, !release.IsSet, fallbackSuppressed);
            Assert.Equal(2, logger.Calls.Count);
        }
        finally
        {
            release.Set();
            await startup.WaitAsync(timeout, cancellation);
            await lateFault.Task.WaitAsync(timeout, cancellation);
        }

        AssertLateRollbackReports(logger.Calls);
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/secondary-failure. The real startup
    /// owner releases the original fault before the delayed rollback completes.
    /// </summary>
    [Fact]
    public async Task Bound_startup_rollback_reports_a_late_fault_after_returning_the_original_failure()
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call =>
        {
            if (ReferenceEquals(call.Exception, Secondary))
                late.TrySetResult();
        });
        var unsafeHost = false;
        try
        {
            var fault = await Record.ExceptionAsync(() => ViceSharp.Avalonia.Host.InProcessGrpcHost.WithStartupRollbackAsync(
                () => Task.FromException<int>(Primary), () => pending.Task,
                new AppExceptionBoundary(logger), () => unsafeHost = true, TimeSpan.Zero));
            Assert.Same(Primary, fault);
            Assert.True(unsafeHost);
            Assert.False(pending.Task.IsCompleted);
            Assert.Equal(2, logger.Calls.Count);

            pending.SetException(Secondary);
            await late.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            AssertLateRollbackReports(logger.Calls);
        }
        finally
        {
            pending.TrySetResult();
        }
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/fault-isolation and
    /// TR-APP-EXCEPTION-002/isolate-before-resume. Qualifies the same assertions
    /// for an emulation-step failure and a failure during per-session pacing.
    /// </summary>
    [Theory]
    [InlineData("emulation", "correct")]
    [InlineData("emulation", "faulted-still-registered")]
    [InlineData("emulation", "faulted-retried")]
    [InlineData("emulation", "healthy-stopped")]
    [InlineData("emulation", "worker-waited")]
    [InlineData("emulation", "wrong-fault")]
    [InlineData("pacing", "correct")]
    [InlineData("pacing", "faulted-still-registered")]
    [InlineData("pacing", "faulted-retried")]
    [InlineData("pacing", "healthy-stopped")]
    [InlineData("pacing", "worker-waited")]
    [InlineData("pacing", "wrong-fault")]
    public void Session_isolation_assertions_reject_retry_shared_stop_and_lost_reporting(string phase, string scenario)
    {
        var fault = new InvalidOperationException(phase);
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Error, scenario is "wrong-fault" ? Independent : fault,
            "operation-stopped", "emulation-session");
        var observations = new SessionIsolationObservations(
            FaultedStillRegistered: scenario is "faulted-still-registered",
            FaultedAttempts: scenario is "faulted-retried" ? 2 : 1,
            SameHealthySessionStillRunning: scenario is not "healthy-stopped",
            HealthyAdvances: scenario is "healthy-stopped" ? 0 : 2,
            TwoTicksReturnedWithoutWaiting: scenario is not "worker-waited",
            Reports: logger.Calls);

        if (scenario is "correct")
            AssertSessionIsolation(observations, fault);
        else
            Assert.ThrowsAny<XunitException>(() => AssertSessionIsolation(observations, fault));
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation qualifies the assertions
    /// for an RPC that found a live session but must wait while it is detached.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("accepted-request")]
    [InlineData("advanced-clock")]
    [InlineData("resumed-session")]
    [InlineData("reattached-session")]
    [InlineData("lost-sibling")]
    public void Queued_session_rpc_assertions_reject_damage_after_detachment(string scenario)
    {
        var observations = new QueuedSessionRpcObservations(
            ReturnedMissing: scenario is not "accepted-request",
            CycleBefore: 18,
            CycleAfter: scenario is "advanced-clock" ? 19 : 18,
            RunState: scenario is "resumed-session" ? EmulatorRunState.Running : EmulatorRunState.Stopped,
            FaultedStillRegistered: scenario is "reattached-session",
            HealthySessionStillRegistered: scenario is not "lost-sibling");

        if (scenario is "correct")
            AssertQueuedSessionRpc(observations);
        else
            Assert.ThrowsAny<XunitException>(() => AssertQueuedSessionRpc(observations));
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation binds the qualified
    /// assertions to requests blocked at the real emulation session lock.
    /// </summary>
    [Theory]
    [InlineData("step")]
    [InlineData("resume")]
    [InlineData("restart-settings")]
    public async Task Bound_queued_session_rpc_cannot_use_the_detached_instance(string operation)
    {
        var registry = new EmulatorRuntimeRegistry(new AppExceptionBoundary(new RecordingLogger()));
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var faulted = new EmulatorRuntimeSession("faulted", architecture, builder.Build(architecture))
        {
            RunState = EmulatorRunState.Running,
        };
        var healthy = new EmulatorRuntimeSession("healthy", architecture, builder.Build(architecture));
        registry.Add(faulted);
        registry.Add(healthy);

        var host = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        var settings = new SettingsServiceHost(registry);
        var completion = new TaskCompletionSource<RpcStatusCode>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var status = operation switch
                {
                    "step" => host.StepCycleAsync(new StepCycleRequest(faulted.SessionId)).AsTask().GetAwaiter().GetResult().Status,
                    "resume" => host.ResumeAsync(new SessionRequest(faulted.SessionId)).AsTask().GetAwaiter().GetResult().Status,
                    _ => settings.UpdateSettingsAsync(new UpdateSettingsRequest(
                        faulted.SessionId, RestartSession: true)).AsTask().GetAwaiter().GetResult().Status,
                };
                completion.SetResult(status.Code);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };

        var cycleBefore = faulted.Machine.Clock.TotalCycles;
        var timeout = TimeSpan.FromSeconds(5);
        lock (faulted.SyncRoot)
        {
            caller.Start();
            // The caller has no other blocking operation while the registry is idle.
            Assert.True(SpinWait.SpinUntil(
                () => (caller.ThreadState & ThreadState.WaitSleepJoin) == ThreadState.WaitSleepJoin || completion.Task.IsCompleted,
                timeout), "The RPC must reach the session lock.");
            Assert.False(completion.Task.IsCompleted, "The RPC must wait behind detachment.");
            registry.DetachFaultedSession(faulted, new InvalidOperationException("controlled session failure"));
        }

        var statusCode = await completion.Task.WaitAsync(timeout, TestContext.Current.CancellationToken);
        AssertQueuedSessionRpc(new QueuedSessionRpcObservations(
            ReturnedMissing: statusCode == RpcStatusCode.NotFound,
            CycleBefore: cycleBefore,
            CycleAfter: faulted.Machine.Clock.TotalCycles,
            RunState: faulted.RunState,
            FaultedStillRegistered: registry.TryGet(faulted.SessionId, out _),
            HealthySessionStillRegistered: registry.TryGet(healthy.SessionId, out var remaining) &&
                ReferenceEquals(healthy, remaining)));
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation verifies the documented
    /// missing-session outcome and preserves both session states after detachment.
    /// </summary>
    private static void AssertQueuedSessionRpc(QueuedSessionRpcObservations observations)
    {
        Assert.True(observations.ReturnedMissing);
        Assert.Equal(observations.CycleBefore, observations.CycleAfter);
        Assert.Equal(EmulatorRunState.Stopped, observations.RunState);
        Assert.False(observations.FaultedStillRegistered);
        Assert.True(observations.HealthySessionStillRegistered);
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation records the same
    /// observations for independently scripted and real queued RPCs.
    /// </summary>
    private sealed record QueuedSessionRpcObservations(
        bool ReturnedMissing,
        long CycleBefore,
        long CycleAfter,
        EmulatorRunState RunState,
        bool FaultedStillRegistered,
        bool HealthySessionStillRegistered);

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation qualifies the
    /// gate's assertions for the interval between a worker fault and detachment.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("unprotected-fault")]
    [InlineData("accepted-queued-rpc")]
    [InlineData("missing-original-fault")]
    public void Worker_fault_assertions_reject_unlock_before_isolation(string scenario)
    {
        var queuedRpc = new QueuedSessionRpcObservations(
            ReturnedMissing: scenario is not "accepted-queued-rpc",
            CycleBefore: 18,
            CycleAfter: 18,
            RunState: EmulatorRunState.Stopped,
            FaultedStillRegistered: false,
            HealthySessionStillRegistered: true);

        if (scenario is "correct")
            AssertWorkerFaultIsolation(queuedRpc, heldAtFault: true, originalFaultReported: true);
        else
            Assert.ThrowsAny<XunitException>(() => AssertWorkerFaultIsolation(
                queuedRpc, scenario is not "unprotected-fault", scenario is not "missing-original-fault"));
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation requires the
    /// emulation lock at the fault, rejection of the queued RPC and original reporting.
    /// </summary>
    private static void AssertWorkerFaultIsolation(
        QueuedSessionRpcObservations queuedRpc, bool heldAtFault, bool originalFaultReported)
    {
        Assert.True(heldAtFault);
        AssertQueuedSessionRpc(queuedRpc);
        Assert.True(originalFaultReported);
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation qualifies the assertions
    /// for a damaged session whose input owner is still holding its own lock.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("worker-blocked")]
    [InlineData("queued-input-accepted")]
    [InlineData("key-state-written")]
    public void Fault_detachment_assertions_reject_waiting_for_the_input_owner(string scenario)
    {
        var workerContinued = scenario is not "worker-blocked";
        var status = scenario is "queued-input-accepted" ? RpcStatusCode.Ok : RpcStatusCode.NotFound;
        var keyCount = scenario is "key-state-written" ? 1 : 0;

        if (scenario is "correct")
            AssertInputOwnerIsolation(workerContinued, status, keyCount);
        else
            Assert.ThrowsAny<XunitException>(() => AssertInputOwnerIsolation(workerContinued, status, keyCount));
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation requires healthy
    /// advancement during a stalled owner and rejection of stale input.
    /// </summary>
    private static void AssertInputOwnerIsolation(bool workerContinued, RpcStatusCode status, int keyCount)
    {
        Assert.True(workerContinued);
        Assert.Equal(RpcStatusCode.NotFound, status);
        Assert.Equal(0, keyCount);
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation binds a queued input
    /// request to each live desktop gate while the damaged input owner is busy.
    /// </summary>
    [Theory]
    [InlineData(EmulationGateStrategies.Semaphore)]
    [InlineData(EmulationGateStrategies.Vice)]
    public async Task Bound_faulted_input_owner_does_not_stall_the_healthy_session(string strategy)
    {
        var registry = new EmulatorRuntimeRegistry(new AppExceptionBoundary(new RecordingLogger()));
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var broken = CreateRunningUnthrottledSession("faulted", architecture, builder.Build(architecture));
        var healthy = CreateRunningUnthrottledSession("healthy", architecture, builder.Build(architecture));
        registry.Add(broken);
        registry.Add(healthy);
        var healthyStart = healthy.Machine.Clock.TotalCycles;
        var service = new InputServiceHost(registry);
        var completion = new TaskCompletionSource<RpcStatusCode>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = CreateRpcCaller(completion, () =>
            service.SetKeyStateAsync(new SetKeyStateRequest(broken.SessionId, "A", true))
                .AsTask().GetAwaiter().GetResult().Status.Code);

        using var gate = EmulationGateStrategies.CreateGate(strategy);
        var timeout = TimeSpan.FromSeconds(5);
        var cancellation = TestContext.Current.CancellationToken;
        Task<bool> tick;
        bool workerContinued;
        lock (broken.InputStateSyncRoot)
        {
            caller.Start();
            Assert.True(SpinWait.SpinUntil(
                () => (caller.ThreadState & ThreadState.WaitSleepJoin) == ThreadState.WaitSleepJoin || completion.Task.IsCompleted,
                timeout), "The input RPC must reach its session lock.");
            Assert.False(completion.Task.IsCompleted, "The input RPC must wait behind its current owner.");
            tick = Task.Run(() => gate.Tick(registry, (session, cycles) =>
            {
                if (ReferenceEquals(session, broken))
                    throw new InvalidOperationException("controlled session failure");

                session.Machine.Clock.Step(cycles);
                return cycles;
            }), cancellation);

            workerContinued = SpinWait.SpinUntil(() => tick.IsCompleted, timeout)
                && tick.IsCompletedSuccessfully
                && healthy.Machine.Clock.TotalCycles > healthyStart
                && !registry.TryGet(broken.SessionId, out _);
        }

        await tick.WaitAsync(timeout, cancellation);
        var status = await completion.Task.WaitAsync(timeout, cancellation);
        AssertInputOwnerIsolation(workerContinued, status, broken.KeyStates.Count);
    }

    private static EmulatorRuntimeSession CreateRunningUnthrottledSession(
        string id, IArchitectureDescriptor architecture, IMachine machine) =>
        new(id, architecture, machine)
        {
            RunState = EmulatorRunState.Running,
            LimiterEnabled = false,
        };

    private static Thread CreateRpcCaller(TaskCompletionSource<RpcStatusCode> completion, Func<RpcStatusCode> invoke)
    {
        return new Thread(() =>
        {
            try
            {
                completion.SetResult(invoke());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
    }

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation queues a real step
    /// request while a desktop gate is about to throw on its worker.
    /// </summary>
    [Theory]
    [InlineData(EmulationGateStrategies.Semaphore, "emulation")]
    [InlineData(EmulationGateStrategies.Vice, "emulation")]
    [InlineData(EmulationGateStrategies.Semaphore, "pacing")]
    [InlineData(EmulationGateStrategies.Vice, "pacing")]
    public async Task Bound_worker_fault_detaches_before_a_waiting_rpc_can_step(string strategy, string phase)
    {
        var timeout = TimeSpan.FromSeconds(5);
        var cancellation = TestContext.Current.CancellationToken;
        var fault = new InvalidOperationException(phase);
        var reported = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: call => reported.TrySetResult(call.Exception));
        var registry = new EmulatorRuntimeRegistry(new AppExceptionBoundary(logger));
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var machine = builder.Build(architecture);
        var faultReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var releaseFault = new ManualResetEventSlim();
        EmulatorRuntimeSession? broken = null;
        void StageFault() => SignalWorkerFault(broken!, faultReady, releaseFault, timeout);

        var faultMachine = new PacingFaultMachine(machine, phase is "pacing" ? fault : null, StageFault);
        broken = CreateRunningUnthrottledSession("faulted", architecture, faultMachine);
        var healthy = CreateRunningUnthrottledSession("healthy", architecture, builder.Build(architecture));
        registry.Add(broken);
        registry.Add(healthy);
        var cycleBefore = machine.Clock.TotalCycles;
        var host = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        using var gate = EmulationGateStrategies.CreateGate(strategy);
        var completed = new TaskCompletionSource<RpcStatusCode>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = CreateRpcCaller(completed, () =>
            host.StepCycleAsync(new StepCycleRequest(broken.SessionId)).AsTask().GetAwaiter().GetResult().Status.Code);

        var tick = StartTickWithStagedFault(gate, registry, broken, StageFault, fault, cancellation);

        bool heldAtFault;
        try
        {
            heldAtFault = await faultReady.Task.WaitAsync(timeout, cancellation);
            caller.Start();
            Assert.True(SpinWait.SpinUntil(
                () => (caller.ThreadState & ThreadState.WaitSleepJoin) == ThreadState.WaitSleepJoin || completed.Task.IsCompleted,
                timeout), "The RPC must reach the worker-owned session lock.");
            Assert.False(completed.Task.IsCompleted, "The RPC must wait for the faulting worker.");
        }
        finally
        {
            releaseFault.Set();
            await tick.WaitAsync(timeout, cancellation);
        }

        var status = await completed.Task.WaitAsync(timeout, cancellation);
        var primary = await reported.Task.WaitAsync(timeout, cancellation);
        AssertWorkerFaultIsolation(new QueuedSessionRpcObservations(
            ReturnedMissing: status == RpcStatusCode.NotFound,
            CycleBefore: cycleBefore,
            CycleAfter: machine.Clock.TotalCycles,
            RunState: broken.RunState,
            FaultedStillRegistered: registry.TryGet(broken.SessionId, out _),
            HealthySessionStillRegistered: registry.TryGet(healthy.SessionId, out var remaining) &&
                ReferenceEquals(healthy, remaining)), heldAtFault, ReferenceEquals(primary, fault));
    }

    private static void SignalWorkerFault(
        EmulatorRuntimeSession broken, TaskCompletionSource<bool> faultReady,
        ManualResetEventSlim releaseFault, TimeSpan timeout)
    {
        faultReady.TrySetResult(System.Threading.Monitor.IsEntered(broken.SyncRoot));
        if (!releaseFault.Wait(timeout))
            throw new TimeoutException("The test did not release the staged worker fault.");
    }

    private static Task<bool> StartTickWithStagedFault(
        IEmulationGate gate, EmulatorRuntimeRegistry registry, EmulatorRuntimeSession broken,
        Action stageFault, Exception fault, CancellationToken cancellation)
    {
        return Task.Run(() => gate.Tick(registry, (session, cycles) =>
        {
            if (ReferenceEquals(session, broken))
            {
                stageFault();
                throw fault;
            }

            session.Machine.Clock.Step(cycles);
            return cycles;
        }), cancellation);
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/fault-isolation exercises both production
    /// desktop gates and a real registry with two independent registered sessions.
    /// </summary>
    [Theory]
    [InlineData(EmulationGateStrategies.Semaphore, "emulation")]
    [InlineData(EmulationGateStrategies.Vice, "emulation")]
    [InlineData(EmulationGateStrategies.Semaphore, "pacing")]
    [InlineData(EmulationGateStrategies.Vice, "pacing")]
    public async Task Bound_session_isolation_keeps_the_healthy_session_advancing(string strategy, string phase)
    {
        var fault = new InvalidOperationException(phase);
        var reported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: _ => reported.TrySetResult());
        var registry = new EmulatorRuntimeRegistry(new AppExceptionBoundary(logger));
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var source = new ArchitectureBuilder();
        var brokenMachine = new PacingFaultMachine(source.Build(architecture), phase is "pacing" ? fault : null);
        var broken = CreateRunningUnthrottledSession("faulted", architecture, brokenMachine);
        var healthy = CreateRunningUnthrottledSession("healthy", architecture, source.Build(architecture));
        registry.Add(broken);
        registry.Add(healthy);
        var capture = new HeldCaptureFinalizer();
        broken.BeginVideoCapture("faulted-capture", capture);
        using var gate = EmulationGateStrategies.CreateGate(strategy);
        var stepFaults = 0;
        var healthyAdvances = 0;
        var startCycle = healthy.Machine.Clock.TotalCycles;

        long Advance(EmulatorRuntimeSession session, long cycles)
        {
            if (ReferenceEquals(session, broken))
            {
                ++stepFaults;
                throw fault;
            }

            session.Machine.Clock.Step(cycles);
            ++healthyAdvances;
            return cycles;
        }

        var cancellation = TestContext.Current.CancellationToken;
        try
        {
            var firstTick = await Task.Run(() => gate.Tick(registry, Advance), cancellation)
                .WaitAsync(TimeSpan.FromSeconds(5), cancellation);
            await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
            await capture.FinalizerEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
            var secondTick = await Task.Run(() => gate.Tick(registry, Advance), cancellation)
                .WaitAsync(TimeSpan.FromSeconds(5), cancellation);

            AssertSessionIsolation(new SessionIsolationObservations(
                FaultedStillRegistered: registry.TryGet(broken.SessionId, out _),
                FaultedAttempts: stepFaults + brokenMachine.PacingFaults,
                SameHealthySessionStillRunning: registry.TryGet(healthy.SessionId, out var remaining) &&
                    ReferenceEquals(remaining, healthy) && healthy.RunState == EmulatorRunState.Running,
                HealthyAdvances: healthyAdvances,
                TwoTicksReturnedWithoutWaiting: firstTick && secondTick,
                Reports: logger.Calls), fault);
            Assert.False(broken.IsVideoCaptureActive);
            Assert.Equal(EmulatorRunState.Stopped, broken.RunState);
            Assert.True(healthy.Machine.Clock.TotalCycles > startCycle);
        }
        finally
        {
            capture.Release.TrySetResult();
        }
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-002/fault-isolation holds the faulted
    /// session's recorder open until both gate ticks have returned.
    /// </summary>
    private sealed class HeldCaptureFinalizer : IVideoCaptureSink
    {
        /// <summary>Signals that the real session closed its capture and entered sink disposal.</summary>
        public TaskCompletionSource FinalizerEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>Allows the test to release the background capture owner.</summary>
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public int FrameCount => 0;
        /// <inheritdoc />
        public string PaletteId { get; set; } = string.Empty;
        /// <inheritdoc />
        public void CaptureFrame(ReadOnlySpan<byte> bgra, int width, int height) { }
        /// <inheritdoc />
        public void Dispose()
        {
            FinalizerEntered.TrySetResult();
            Release.Task.GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// Raises a deterministic fault when the gate queries one session's pacing clock.
    /// 2026-11-27: TEST-APP-EXCEPTION-002/fault-isolation can coordinate an RPC before throwing.
    /// </summary>
    private sealed class PacingFaultMachine(IMachine machine, Exception? pacingFault, Action? beforeFault = null) : IMachine
    {
        /// <summary>Counts pacing accesses that actually throw the injected fault.</summary>
        public int PacingFaults { get; private set; }

        /// <inheritdoc />
        public IClock Clock
        {
            get
            {
                if (pacingFault is null)
                    return machine.Clock;
                ++PacingFaults;
                beforeFault?.Invoke();
                throw pacingFault;
            }
        }

        /// <inheritdoc />
        public IBus Bus => machine.Bus;
        /// <inheritdoc />
        public IDeviceRegistry Devices => machine.Devices;
        /// <inheritdoc />
        public IArchitectureDescriptor Architecture => machine.Architecture;
        /// <inheritdoc />
        public void RunFrame() => machine.RunFrame();
        /// <inheritdoc />
        public void StepInstruction() => machine.StepInstruction();
        /// <inheritdoc />
        public MachineState GetState() => machine.GetState();
        /// <inheritdoc />
        public void Reset() => machine.Reset();
    }

    /// <summary>Checks session detachment, continued sibling progress, and the original fault identity.</summary>
    private static void AssertSessionIsolation(SessionIsolationObservations observations, Exception fault)
    {
        Assert.True(observations.TwoTicksReturnedWithoutWaiting);
        Assert.False(observations.FaultedStillRegistered);
        Assert.Equal(1, observations.FaultedAttempts);
        Assert.True(observations.SameHealthySessionStillRunning);
        Assert.Equal(2, observations.HealthyAdvances);
        AssertLog(Assert.Single(observations.Reports), 101, LogLevel.Error, fault,
            "operation-stopped", "emulation-session");
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-001/success-and-cancel. Qualifies the
    /// UI-owner assertions for expected cancellation and escaping faults.
    /// </summary>
    [Theory]
    [InlineData("desktop-owned-async", "correct-cancellation")]
    [InlineData("helper-open", "correct-cancellation")]
    [InlineData("helper-save", "correct-cancellation")]
    [InlineData("helper-save-as", "correct-cancellation")]
    [InlineData("desktop-owned-async", "untouched-success")]
    [InlineData("desktop-owned-async", "already-closed")]
    [InlineData("helper-save-as", "correct-mismatch")]
    [InlineData("desktop-owned-async", "propagated-cancellation")]
    [InlineData("helper-open", "reported-cancellation")]
    [InlineData("helper-save", "lost-fault")]
    [InlineData("helper-save-as", "wrong-fault")]
    [InlineData("desktop-owned-async", "started-after-close")]
    public void Owner_cancellation_assertions_reject_reporting_expected_cancellation_or_losing_other_faults(
        string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var wrongTokenFault = new OperationCanceledException("not the owner's cancellation");
        var expectedError = scenario is "lost-fault" or "wrong-fault" or "correct-mismatch" ? wrongTokenFault : null;
        var expectedInvocations = scenario is "started-after-close" or "already-closed" ? 0 : 1;
        if (scenario is "reported-cancellation" or "wrong-fault")
            Write(logger, 101, LogLevel.Critical, Primary, "terminate", boundary);
        if (scenario is "correct-mismatch")
            Write(logger, 101, LogLevel.Critical, wrongTokenFault, "terminate", boundary);

        var observed = new CallbackObservation(scenario is "already-closed" ? 0 : 1,
            scenario is "propagated-cancellation" or "correct-mismatch" ? wrongTokenFault : null, logger.Calls);

        if (scenario is "correct-cancellation" or "untouched-success" or "already-closed" or "correct-mismatch")
            AssertCallbackOutcome(boundary, expectedInvocations, expectedError, observed);
        else
            Assert.ThrowsAny<XunitException>(() =>
                AssertCallbackOutcome(boundary, expectedInvocations, expectedError, observed));
    }

    /// <summary>Checks callback invocation, escaped exception identity, and local log disposition.</summary>
    private static void AssertCallbackOutcome(string boundary, int invocations, Exception? expectedFault,
        CallbackObservation observed)
    {
        Assert.Equal(invocations, observed.Invocations);
        Assert.Same(expectedFault, observed.EscapedFault);
        if (expectedFault is null)
            Assert.Empty(observed.Calls);
        else
            AssertLog(Assert.Single(observed.Calls), 101, LogLevel.Critical, expectedFault, "terminate", boundary);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel qualifies
    /// attribution of client token cancellation and a server cancellation response.
    /// </summary>
    [Theory]
    [InlineData("correct-owner")]
    [InlineData("correct-server")]
    [InlineData("wrong-token")]
    [InlineData("converted-server")]
    [InlineData("wrong-status")]
    public void Grpc_cancellation_assertions_require_transport_attribution(string scenario)
    {
        using var owner = new CancellationTokenSource();
        owner.Cancel();
        var expectedOwner = scenario is "correct-owner" or "wrong-token";
        Exception observed = scenario switch
        {
            "correct-owner" or "converted-server" => new OperationCanceledException(owner.Token),
            "wrong-token" => new OperationCanceledException(new CancellationToken(canceled: true)),
            "wrong-status" => new global::Grpc.Core.RpcException(new global::Grpc.Core.Status(
                global::Grpc.Core.StatusCode.Unavailable, "server canceled independently")),
            _ => new global::Grpc.Core.RpcException(new global::Grpc.Core.Status(
                global::Grpc.Core.StatusCode.Cancelled, "server canceled independently")),
        };

        if (scenario.StartsWith("correct-", StringComparison.Ordinal))
            AssertGrpcCancellation(expectedOwner, owner.Token, observed);
        else
            Assert.ThrowsAny<XunitException>(() => AssertGrpcCancellation(expectedOwner, owner.Token, observed));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel requires
    /// the exact owner token or an unchanged server cancel status and detail.
    /// </summary>
    private static void AssertGrpcCancellation(bool canceledByOwner, CancellationToken owner, Exception? observed)
    {
        Assert.True(owner.IsCancellationRequested);
        if (canceledByOwner)
        {
            var canceled = Assert.IsAssignableFrom<OperationCanceledException>(observed);
            Assert.Equal(owner, canceled.CancellationToken);
        }
        else
        {
            var failure = Assert.IsType<global::Grpc.Core.RpcException>(observed);
            Assert.Equal(global::Grpc.Core.StatusCode.Cancelled, failure.StatusCode);
            Assert.Equal("server canceled independently", failure.Status.Detail);
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/registration-and-task-owner qualifies
    /// log assertions for a server cancellation during window close or limiter supersession.
    /// </summary>
    [Theory]
    [InlineData("desktop-owned-async", "correct")]
    [InlineData("live-limiter", "correct")]
    [InlineData("desktop-owned-async", "silenced")]
    [InlineData("live-limiter", "silenced")]
    [InlineData("live-limiter", "wrong-original")]
    public void Owner_race_assertions_require_original_server_cancellation(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var fault = new global::Grpc.Core.RpcException(new global::Grpc.Core.Status(
            global::Grpc.Core.StatusCode.Cancelled, "server canceled independently"));
        var isWindow = boundary is "desktop-owned-async";
        if (scenario is not "silenced")
            Write(logger, 101, isWindow ? LogLevel.Critical : LogLevel.Error,
                scenario is "wrong-original" ? Primary : fault, isWindow ? "terminate" : "operation-stopped", boundary);

        Verify(scenario, () => AssertServerCancellationReport(boundary, fault, logger.Calls));
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-001/registration-and-task-owner checks server fault ownership.</summary>
    private static void AssertServerCancellationReport(string boundary, Exception fault, IReadOnlyList<LogCall> calls)
    {
        var isWindow = boundary is "desktop-owned-async";
        AssertLog(Assert.Single(calls), 101, isWindow ? LogLevel.Critical : LogLevel.Error, fault,
            isWindow ? "terminate" : "operation-stopped", boundary);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel binds both
    /// cancellation outcomes through the real gRPC channel.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Grpc_client_distinguishes_caller_token_from_server_cancel(bool canceledByOwner)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        using var owner = new CancellationTokenSource();
        var handler = new CancellationResponseHandler(canceledByOwner);
        using var rpc = new ViceSharp.Avalonia.Host.GrpcHostProtocolClient(
            new Uri("http://localhost"), "test-session", handler);
        var request = rpc.GetStatusAsync(owner.Token).AsTask();
        await handler.RequestStarted.Task.WaitAsync(timeout, cancellation);
        if (canceledByOwner)
            owner.Cancel();

        var failure = await Record.ExceptionAsync(() => request.WaitAsync(timeout, cancellation));
        if (!canceledByOwner)
            owner.Cancel();
        Assert.NotNull(failure);
        AssertGrpcCancellation(canceledByOwner, owner.Token, failure);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel preserves
    /// a cancellation received by the gRPC client before window close and
    /// keeps cancellation initiated by the window quiet.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Closing_window_preserves_server_cancel(bool canceledByOwner)
    {
        const string boundary = "desktop-owned-async";
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        var handler = new CancellationResponseHandler(canceledByOwner);
        using var rpc = new ViceSharp.Avalonia.Host.GrpcHostProtocolClient(
            new Uri("http://localhost"), "test-session", handler);
        var logger = new RecordingLogger();
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var window = new ViceSharp.Avalonia.MainWindow(new ViceSharp.Avalonia.Persistence.SessionPersistence(scratch),
            new ViceSharp.Avalonia.Host.DisconnectedHostProtocolClient(), new AppExceptionBoundary(logger));
        var received = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var deliver = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = CancellationToken.None;
        window.Show();
        try
        {
            var running = window.RunOwnedDesktopTaskAsync(async token =>
            {
                owner = token;
                try
                {
                    await rpc.GetStatusAsync(token).ConfigureAwait(false);
                }
                catch (Exception fault)
                {
                    received.TrySetResult(fault);
                    await deliver.Task.WaitAsync(timeout, cancellation).ConfigureAwait(false);
                    throw;
                }
            });

            await handler.RequestStarted.Task.WaitAsync(timeout, cancellation);
            if (canceledByOwner)
                Assert.False(received.Task.IsCompleted);
            else
                await received.Task.WaitAsync(timeout, cancellation);
            Assert.False(owner.IsCancellationRequested);
            window.Close();
            Assert.True(owner.IsCancellationRequested);
            var failure = await received.Task.WaitAsync(timeout, cancellation);
            AssertGrpcCancellation(canceledByOwner, owner, failure);
            deliver.SetResult();
            var escaped = await Record.ExceptionAsync(() => running.WaitAsync(timeout, cancellation));
            AssertClosingWindowOutcome(canceledByOwner, boundary, failure, escaped, logger);
        }
        finally
        {
            deliver.TrySetResult();
            if (window.IsVisible)
                window.Close();
        }
    }

    private static void AssertClosingWindowOutcome(
        bool canceledByOwner, string boundary, Exception failure, Exception? escaped, RecordingLogger logger)
    {
        if (canceledByOwner)
        {
            Assert.Null(escaped);
            Assert.Empty(logger.Calls);
        }
        else
        {
            Assert.Same(failure, escaped);
            AssertServerCancellationReport(boundary, failure, logger.Calls);
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/registration-and-task-owner binds
    /// server cancellation to the actual limiter owner during supersession.
    /// </summary>
    [Fact]
    public async Task Superseded_limiter_still_reports_its_independent_server_cancel()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        var handler = new CancellationResponseHandler(cancelLocally: false);
        using var rpc = new ViceSharp.Avalonia.Host.GrpcHostProtocolClient(
            new Uri("http://localhost"), "test-session", handler);
        var received = new TaskCompletionSource<(CancellationToken Owner, Exception Fault)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var deliver = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var successor = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger(onLog: _ => logged.TrySetResult());
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, ControlledLimiterClient>();
        var proxy = (ControlledLimiterClient)(object)host;
        proxy.Apply = async (rate, token) =>
        {
            if (rate == 150)
            {
                successor.TrySetResult();
                return new EmulatorCommandResponse(RpcStatus.Ok(), null);
            }

            try
            {
                return await rpc.SetLimiterRateAsync(rate, token).ConfigureAwait(true);
            }
            catch (Exception fault)
            {
                received.TrySetResult((token, fault));
                await deliver.Task.WaitAsync(timeout, cancellation).ConfigureAwait(true);
                throw;
            }
        };
        var panel = new ViceSharp.Avalonia.ViewModels.AttachPanelViewModel(host, new AppExceptionBoundary(logger));
        try
        {
            panel.LimiterRatePercent = 125;
            var (token, failure) = await received.Task.WaitAsync(timeout, cancellation);
            Assert.False(token.IsCancellationRequested);
            panel.LimiterRatePercent = 150;
            AssertGrpcCancellation(canceledByOwner: false, token, failure);
            deliver.SetResult();
            await logged.Task.WaitAsync(timeout, cancellation);
            await successor.Task.WaitAsync(timeout, cancellation);
            AssertServerCancellationReport("live-limiter", failure, logger.Calls);
        }
        finally
        {
            deliver.TrySetResult();
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel supplies HTTP/2
    /// cancellation responses through the real gRPC client parser without a listening socket.
    /// </summary>
    private sealed class CancellationResponseHandler(bool cancelLocally) : HttpMessageHandler
    {
        public TaskCompletionSource RequestStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestStarted.TrySetResult();
            if (cancelLocally)
            {
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
                throw new TimeoutException("gRPC did not cancel the HTTP request.");
            }

            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Version = System.Net.HttpVersion.Version20,
                Content = new ByteArrayContent([]),
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/grpc");
            response.Headers.TryAddWithoutValidation("grpc-status", "1");
            response.Headers.TryAddWithoutValidation("grpc-message", "server canceled independently");
            return response;
        }
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel controls limiter completion order.</summary>
    public class ControlledLimiterClient : DispatchProxy
    {
        public Func<double, CancellationToken, ValueTask<EmulatorCommandResponse>> Apply { get; set; } = null!;

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name is "SetLimiterRateAsync" && args is [double rate, CancellationToken token]
                ? Apply(rate, token)
                : throw new InvalidOperationException($"Unexpected client call: {targetMethod?.Name}");
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-001/success-and-cancel. Exercise the
    /// real window owners, including shutdown and cancellation during a callback.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("desktop-owned-async")]
    [InlineData("desktop-grpc")]
    [InlineData("helper-open")]
    [InlineData("helper-save")]
    [InlineData("helper-save-as")]
    public async Task Bound_window_owner_cancels_its_callback_and_reports_an_unrelated_token(string route)
    {
        var boundary = route is "desktop-grpc" ? "desktop-owned-async" : route;
        var log = new RecordingLogger();
        var reporter = new AppExceptionBoundary(log);
        var (window, runCallback) = CreateCallbackWindow(boundary, reporter);

        var completeCanceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completeUnrelated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var unrelated = new OperationCanceledException(new CancellationToken(canceled: true));
        var canceledCalls = 0;
        var unrelatedCalls = 0;
        var ownerToken = CancellationToken.None;
        window.Show();
        try
        {
            await AssertCallbackInvocationsAsync(runCallback, boundary, log, 1);

            var canceled = runCallback(async token =>
            {
                ++canceledCalls;
                ownerToken = token;
                await completeCanceled.Task.ConfigureAwait(true);
                Assert.True(token.IsCancellationRequested);
                if (route is "desktop-grpc")
                    throw new OperationCanceledException("owner closed", token);
                token.ThrowIfCancellationRequested();
            });
            var mismatched = runCallback(async _ =>
            {
                ++unrelatedCalls;
                await completeUnrelated.Task.ConfigureAwait(true);
                throw unrelated;
            });
            Assert.True(ownerToken.CanBeCanceled);
            Assert.False(ownerToken.IsCancellationRequested);
            window.Close();

            completeCanceled.SetResult();
            var canceledFault = await Record.ExceptionAsync(() => canceled);
            AssertCallbackOutcome(boundary, 1, null, new CallbackObservation(canceledCalls, canceledFault, log.Calls));
            await AssertCallbackInvocationsAsync(runCallback, boundary, log, 0);

            completeUnrelated.SetResult();
            var unrelatedFault = await Record.ExceptionAsync(() => mismatched);
            AssertCallbackOutcome(boundary, 1, unrelated, new CallbackObservation(unrelatedCalls, unrelatedFault, log.Calls));
        }
        finally
        {
            CloseCallbackWindow(window, completeCanceled, completeUnrelated);
        }
    }

    private static async Task AssertCallbackInvocationsAsync(Func<Func<CancellationToken, Task>, Task> runCallback,
        string boundary, RecordingLogger log, int expectedCalls)
    {
        var calls = 0;
        await runCallback(_ => { ++calls; return Task.CompletedTask; }).ConfigureAwait(true);
        AssertCallbackOutcome(boundary, expectedCalls, null, new CallbackObservation(calls, null, log.Calls));
    }

    private static void CloseCallbackWindow(global::Avalonia.Controls.Window window,
        TaskCompletionSource completeCanceled, TaskCompletionSource completeUnrelated)
    {
        if (window.IsVisible)
            window.Close();
        completeCanceled.TrySetResult();
        completeUnrelated.TrySetResult();
    }

    private static (global::Avalonia.Controls.Window Window, Func<Func<CancellationToken, Task>, Task> RunCallback)
        CreateCallbackWindow(string boundary, AppExceptionBoundary reporter)
    {
        if (boundary is "desktop-owned-async")
        {
            var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
            var desktop = new ViceSharp.Avalonia.MainWindow(new ViceSharp.Avalonia.Persistence.SessionPersistence(scratch),
                new ViceSharp.Avalonia.Host.DisconnectedHostProtocolClient(), reporter);
            return (desktop, desktop.RunOwnedDesktopTaskAsync);
        }

        var helper = new ViceSharp.AdhocHelper.MainWindow(reporter);
        return (helper, operation => helper.RunOwnedFileTaskAsync(boundary, operation));
    }

    /// <summary>Results observed at the UI callback boundary.</summary>
    private sealed record CallbackObservation(int Invocations, Exception? EscapedFault, IReadOnlyList<LogCall> Calls);

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-001/registration-and-task-owner qualifies
    /// the observation of faults in detached Lists initialization and refresh.
    /// </summary>
    [Theory]
    [InlineData("lists-initialize", "correct")]
    [InlineData("lists-refresh", "correct")]
    [InlineData("lists-refresh", "successful")]
    [InlineData("lists-initialize", "lost-log")]
    [InlineData("lists-refresh", "wrong-fault")]
    [InlineData("lists-refresh", "escaped")]
    [InlineData("lists-initialize", "silent")]
    public void Lists_task_assertions_reject_lost_or_escaping_faults(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var expected = scenario is "successful" ? null : Primary;
        if (scenario is not ("successful" or "lost-log"))
            Write(logger, 101, LogLevel.Error, scenario is "wrong-fault" ? Independent : Primary,
                "operation-stopped", boundary);
        var status = scenario is "silent" or "successful" ? null : "List operation failed: original";
        var escaped = scenario is "escaped" ? Primary : null;

        if (scenario is "correct" or "successful")
            AssertListsTaskOutcome(boundary, expected, escaped, status, logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() => AssertListsTaskOutcome(boundary, expected, escaped, status, logger.Calls));
    }

    /// <summary>Verifies the Lists owner stopped the operation, kept the fault, and updated status.</summary>
    private static void AssertListsTaskOutcome(string boundary, Exception? expectedFault, Exception? escaped,
        string? status, IReadOnlyList<LogCall> calls)
    {
        Assert.Null(escaped);
        if (expectedFault is null)
        {
            Assert.Null(status);
            Assert.Empty(calls);
        }
        else
        {
            Assert.Equal($"List operation failed: {expectedFault.Message}", status);
            AssertLog(Assert.Single(calls), 101, LogLevel.Error, expectedFault, "operation-stopped", boundary);
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure qualifies the
    /// detached Lists operation and its independently failing status callback.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("escaped-task")]
    [InlineData("dropped-secondary")]
    [InlineData("substituted-primary")]
    [InlineData("wrong-secondary-owner")]
    [InlineData("wrong-secondary-fault")]
    [InlineData("retried-status")]
    public void Detached_status_failure_assertions_require_both_original_faults(string scenario)
    {
        const string boundary = "lists-refresh";
        var logger = new RecordingLogger();
        Write(logger, 101, LogLevel.Error, scenario is "substituted-primary" ? Secondary : Primary,
            "operation-stopped", boundary);
        if (scenario is not "dropped-secondary")
        {
            Write(logger, 102, LogLevel.Error, scenario is "wrong-secondary-fault" ? Independent : Secondary,
                "status-notification-failed", scenario is "wrong-secondary-owner" ? Boundary : boundary);
        }
        var escaped = scenario is "escaped-task" ? Secondary : null;
        var attempts = scenario is "retried-status" ? 2 : 1;

        void Verify() => AssertDetachedStatusFailure(boundary, Primary, Secondary, attempts, escaped, logger.Calls);
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Verifies that the failed operation stays stopped and both exceptions are recorded under the same owner.</summary>
    private static void AssertDetachedStatusFailure(string boundary, Exception primary, Exception secondary,
        int attempts, Exception? escaped, IReadOnlyList<LogCall> calls)
    {
        Assert.Null(escaped);
        Assert.Equal(1, attempts);
        Assert.Collection(calls,
            call => AssertLog(call, 101, LogLevel.Error, primary, "operation-stopped", boundary),
            call => AssertLog(call, 102, LogLevel.Error, secondary, "status-notification-failed", boundary));
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure binds the assertions to real detached UI boundaries.</summary>
    [Theory]
    [InlineData("lists-refresh")]
    [InlineData("peripheral-attach")]
    public async Task Bound_detached_owner_retains_a_failing_status_notification(string boundary)
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        string? status = null;
        Task owned;
        if (boundary is "lists-refresh")
        {
            owned = ViceSharp.Avalonia.Views.ListsView.RunOwnedRailTaskAsync(
                boundary, () => pending.Task, FailNotification, reporter);
        }
        else
        {
            var panel = new ViceSharp.Avalonia.ViewModels.AttachPanelViewModel(
                new ViceSharp.Avalonia.Host.DisconnectedHostProtocolClient(), reporter);
            var slot = panel.Slots[0];
            slot.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(slot.ValidationError))
                    FailNotification(slot.ValidationError!);
            };
            owned = panel.RunOwnedMediaAsync(boundary, slot, () => pending.Task);
        }

        Assert.False(owned.IsCompleted);
        pending.SetException(Primary);
        var escaped = await Record.ExceptionAsync(() => owned.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        var expectedPrefix = boundary is "lists-refresh" ? "List" : "Media";
        Assert.Equal($"{expectedPrefix} operation failed: {Primary.Message}", status);
        AssertDetachedStatusFailure(boundary, Primary, Secondary, attempts, escaped, logger.Calls);

        void FailNotification(string message)
        {
            ++attempts;
            status = message;
            throw Secondary;
        }
    }

    /// <summary>2026-11-26: binds TEST-APP-EXCEPTION-001/registration-and-task-owner to the Lists rail boundary.</summary>
    [Theory]
    [InlineData("lists-initialize")]
    [InlineData("lists-refresh")]
    public async Task Bound_lists_owner_observes_a_fault_after_the_task_yields(string boundary)
    {
        var work = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        string? status = null;
        var runs = 0;
        var observation = ViceSharp.Avalonia.Views.ListsView.RunOwnedRailTaskAsync(boundary, () =>
        {
            ++runs;
            return work.Task;
        }, message => status = message, reporter);
        Assert.False(observation.IsCompleted);
        work.SetException(Primary);
        var escaped = await Record.ExceptionAsync(() => observation);
        Assert.Equal(1, runs);
        AssertListsTaskOutcome(boundary, Primary, escaped, status, logger.Calls);

        var laterLogger = new RecordingLogger();
        string? laterStatus = null;
        var later = await Record.ExceptionAsync(() => ViceSharp.Avalonia.Views.ListsView.RunOwnedRailTaskAsync(
            boundary, static () => Task.CompletedTask, message => laterStatus = message,
            new AppExceptionBoundary(laterLogger)));
        AssertListsTaskOutcome(boundary, null, later, laterStatus, laterLogger.Calls);
    }

    /// <summary>Observations of two consecutive passes over a damaged session and its sibling.</summary>
    private sealed record SessionIsolationObservations(
        bool FaultedStillRegistered,
        int FaultedAttempts,
        bool SameHealthySessionStillRunning,
        int HealthyAdvances,
        bool TwoTicksReturnedWithoutWaiting,
        IReadOnlyList<LogCall> Reports);

    /// <summary>
    /// 2026-11-27: TEST-APP-EXCEPTION-001/registration-and-task-owner and
    /// success-and-cancel. Qualify detached desktop RPC failure reporting.
    /// </summary>
    [Theory]
    [InlineData("keyboard-map", "correct")]
    [InlineData("live-limiter", "correct")]
    [InlineData("tick-history-refresh", "correct")]
    [InlineData("tick-history-inspect", "correct")]
    [InlineData("settings-validate", "correct")]
    [InlineData("settings-apply", "correct")]
    [InlineData("settings-apply-restart", "correct")]
    [InlineData("settings-warp", "correct")]
    [InlineData("settings-cycle-speed", "correct")]
    [InlineData("live-limiter", "superseded")]
    [InlineData("keyboard-map", "lost-log")]
    [InlineData("tick-history-inspect", "wrong-exception")]
    [InlineData("live-limiter", "extra-log")]
    [InlineData("tick-history-refresh", "wrong-status")]
    [InlineData("settings-validate", "lost-log")]
    [InlineData("settings-apply", "wrong-exception")]
    [InlineData("settings-apply-restart", "wrong-status")]
    public void Detached_rpc_assertions_reject_dropped_faults_and_false_reporting(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var expected = scenario is "superseded" ? null : Primary;
        if (scenario is not ("lost-log" or "superseded"))
            Write(logger, 101, LogLevel.Error, scenario is "wrong-exception" ? Independent : Primary,
                "operation-stopped", boundary);
        if (scenario is "extra-log")
            Write(logger, 101, LogLevel.Error, Primary, "operation-stopped", boundary);
        var status = scenario is "wrong-status" ? "Unchanged" : expected is null ? null : $"Host operation failed: {Primary.Message}";

        if (scenario is "correct" or "superseded")
            AssertDetachedRpcOutcome(boundary, expected, status, logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() => AssertDetachedRpcOutcome(boundary, expected, status, logger.Calls));
    }

    /// <summary>Checks the original host failure and the operation's existing status surface.</summary>
    private static void AssertDetachedRpcOutcome(string boundary, Exception? fault, string? status,
        IReadOnlyList<LogCall> calls)
    {
        if (fault is null)
        {
            Assert.Null(status);
            Assert.Empty(calls);
        }
        else
        {
            Assert.Equal($"Host operation failed: {fault.Message}", status);
            AssertLog(Assert.Single(calls), 101, LogLevel.Error, fault, "operation-stopped", boundary);
        }
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-001/registration-and-task-owner exercises the actual Settings markup callbacks.</summary>
    [AvaloniaTheory]
    [InlineData("Settings.Validate", "settings-validate", "ValidateSettingsResourcesAsync")]
    [InlineData("Settings.Apply", "settings-apply", "UpdateSettingsAsync")]
    [InlineData("Settings.ApplyRestart", "settings-apply-restart", "UpdateSettingsAsync")]
    [InlineData("Limiter.WarpToggle", "settings-warp", "UpdateSettingsAsync")]
    [InlineData("Limiter.SpeedCycle", "settings-cycle-speed", "UpdateSettingsAsync")]
    public async Task Bound_settings_markup_callback_reports_its_rpc_failure(string id, string boundary, string expectedMethod)
    {
        var logger = new RecordingLogger();
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, SettingsRpcHost>();
        var panel = new ViceSharp.Avalonia.ViewModels.AttachPanelViewModel(host, new AppExceptionBoundary(logger));
        var view = new ViceSharp.Avalonia.Views.SettingsView { DataContext = panel };
        panel.SelectedDisplayScale = panel.DisplayScales.First(scale => !Equals(scale, panel.SelectedDisplayScale));
        var completed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        panel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(panel.SettingsStatusText))
                completed.TrySetResult(panel.SettingsStatusText);
        };
        var button = Assert.Single(view.GetLogicalDescendants().OfType<global::Avalonia.Controls.Button>(),
            control => string.Equals(global::Avalonia.Automation.AutomationProperties.GetAutomationId(control), id, StringComparison.Ordinal));

        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));
        Assert.Equal(expectedMethod, Assert.Single(((SettingsRpcHost)(object)host).Calls));
        var status = await completed.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        AssertDetachedRpcOutcome(boundary, Primary, status, logger.Calls);
    }

    /// <summary>Provides a failing Settings RPC and lets the separate live limiter update complete.</summary>
    public class SettingsRpcHost : DispatchProxy
    {
        private readonly List<string> _calls = [];

        /// <summary>Records the attempted Settings RPCs.</summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name is "get_SessionId")
                return "settings-owner-test";
            if (targetMethod?.Name is "SetLimiterRateAsync")
                return ValueTask.FromResult(new EmulatorCommandResponse(RpcStatus.Ok(), null));

            _calls.Add(targetMethod?.Name ?? "<missing>");
            throw Primary;
        }
    }

    /// <summary>2026-11-27: bind detached failure checks to the actual desktop RPC caller.</summary>
    [Theory]
    [InlineData("keyboard-map", "SetKeyboardMapAsync")]
    [InlineData("live-limiter", "SetLimiterRateAsync")]
    [InlineData("tick-history-refresh", "GetTickHistoryAsync")]
    [InlineData("tick-history-inspect", "ReadMemoryAtTickAsync")]
    public async Task Bound_desktop_rpc_owner_reports_the_original_fault(string boundary, string expectedMethod)
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, DetachedRpcHost>();
        var peer = (DetachedRpcHost)(object)host;
        peer.Failure = Primary;
        var panel = new ViceSharp.Avalonia.ViewModels.AttachPanelViewModel(host, reporter);

        string status;
        if (boundary is "keyboard-map" or "live-limiter")
        {
            var changed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            panel.PropertyChanged += (_, args) =>
            {
                var value = args.PropertyName switch
                {
                    nameof(panel.KeyboardMapStatus) => panel.KeyboardMapStatus,
                    nameof(panel.StatusText) => panel.StatusText,
                    _ => string.Empty,
                };
                if (value.StartsWith("Host operation failed:", StringComparison.Ordinal))
                    changed.TrySetResult(value);
            };
            if (boundary is "keyboard-map")
                panel.SelectedKeyboardMap = new KeyboardMapDto("test", "Test", "C64", "builtin", "", false, true);
            else
            {
                panel.LimiterRatePercent = 125;
                panel.LimiterRatePercent = 150;
            }

            status = await changed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
        else
        {
            var history = panel.TickHistory;
            history.IsPaused = true;
            await history.RunOwnedHistoryAsync(boundary, () => boundary is "tick-history-refresh"
                ? history.RefreshAsync()
                : history.InspectAsync(new ViceSharp.Avalonia.ViewModels.TickRowViewModel(0, 0, 0, 0, 0, 0, 0, 0, 0, 0)));
            status = history.StatusText;
        }

        Assert.Equal(expectedMethod, Assert.Single(peer.Calls));
        AssertDetachedRpcOutcome(boundary, Primary, status, logger.Calls);
    }

    /// <summary>2026-11-27: bind the quiet owner-cancellation observation to the contained callback guard.</summary>
    [Fact]
    public async Task Bound_detached_rpc_owner_treats_its_own_cancellation_as_quiet()
    {
        using var owner = new CancellationTokenSource();
        var logger = new RecordingLogger();
        string? status = null;
        await new AppExceptionBoundary(logger).ObserveStoppedAsync("live-limiter", () =>
        {
            owner.Cancel();
            return Task.FromCanceled(owner.Token);
        }, fault => status = fault.Message, owner.Token);
        AssertDetachedRpcOutcome("live-limiter", null, status, logger.Calls);
    }

    /// <summary>Supplies a controlled RPC exception and records the exact production client method called.</summary>
    public class DetachedRpcHost : DispatchProxy
    {
        private readonly List<string> _calls = [];

        /// <summary>The exception injected by the host.</summary>
        public Exception Failure { get; set; } = new InvalidOperationException();

        /// <summary>The calls received by this isolated client.</summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            _calls.Add(targetMethod?.Name ?? "<missing>");
            throw Failure;
        }
    }

    /// <summary>2026-11-27: TEST-APP-EXCEPTION-001/registration-and-task-owner and success-and-cancel.</summary>
    [Theory]
    [InlineData("peripheral-attach", "correct")]
    [InlineData("peripheral-eject", "correct")]
    [InlineData("peripheral-recent", "correct")]
    [InlineData("peripheral-attach", "dismissed")]
    [InlineData("peripheral-attach", "lost-log")]
    [InlineData("peripheral-eject", "wrong-slot")]
    [InlineData("peripheral-recent", "wrong-exception")]
    public void Peripheral_owner_assertions_reject_wrong_slot_or_lost_fault(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var fault = scenario is "dismissed" ? null : Primary;
        var status = fault is null ? null : $"Media operation failed: {fault.Message}";
        if (fault is not null && scenario is not "lost-log")
            Write(logger, 101, LogLevel.Error, scenario is "wrong-exception" ? Independent : fault, "operation-stopped", boundary);
        var slotError = scenario is "wrong-slot" ? null : status;
        var siblingError = scenario is "wrong-slot" ? status : null;

        if (scenario is "correct" or "dismissed")
            AssertPeripheralOutcome(boundary, fault, status, slotError, siblingError, logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() =>
                AssertPeripheralOutcome(boundary, fault, status, slotError, siblingError, logger.Calls));
    }

    /// <summary>Checks the operation outcome and confines the error status to the initiating card.</summary>
    private static void AssertPeripheralOutcome(string boundary, Exception? fault, string? status, string? slotError,
        string? siblingError, IReadOnlyList<LogCall> calls)
    {
        if (fault is null)
        {
            Assert.Null(status);
            Assert.Empty(calls);
        }
        else
        {
            Assert.Equal($"Media operation failed: {fault.Message}", status);
            AssertLog(Assert.Single(calls), 101, LogLevel.Error, fault, "operation-stopped", boundary);
        }
        Assert.Equal(status, slotError);
        Assert.Null(siblingError);
    }

    /// <summary>2026-11-27: bind peripheral failure and dismissal assertions to the real panel owner.</summary>
    [Theory]
    [InlineData("peripheral-attach", "picker-fault")]
    [InlineData("peripheral-attach", "attach-rpc")]
    [InlineData("peripheral-recent", "attach-rpc")]
    [InlineData("peripheral-eject", "detach-rpc")]
    [InlineData("peripheral-attach", "dismissed")]
    public async Task Bound_peripheral_owner_keeps_the_existing_mount_and_reports_only_its_fault(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var host = DispatchProxy.Create<ViceSharp.Avalonia.Host.IHostProtocolClient, DetachedRpcHost>();
        var peer = (DetachedRpcHost)(object)host;
        peer.Failure = Primary;
        var panel = new ViceSharp.Avalonia.ViewModels.AttachPanelViewModel(host, new AppExceptionBoundary(logger));
        var slot = panel.Slots[0];
        var sibling = panel.Slots[1];
        slot.ApplyAttachment(new MediaAttachmentDto(slot.Slot, "mounted.d64", "mounted", true, false, true));
        var priorStatus = panel.StatusText;
        var priorCardStatus = slot.StatusText;
        var priorSiblingStatus = sibling.StatusText;
        var missingPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.d64");
        panel.FilePicker = _ => scenario switch
        {
            "picker-fault" => Task.FromException<string?>(Primary),
            "dismissed" => Task.FromResult<string?>(null),
            _ => Task.FromResult<string?>(missingPath),
        };
        Func<Task> operation = boundary switch
        {
            "peripheral-attach" => () => panel.AttachFromPickerAsync(slot),
            "peripheral-recent" => () => panel.AttachAsync(slot, missingPath),
            _ => () => panel.EjectAsync(slot),
        };

        await panel.RunOwnedMediaAsync(boundary, slot, operation);
        var status = string.Equals(panel.StatusText, priorStatus, StringComparison.Ordinal) ? null : panel.StatusText;
        var slotError = string.IsNullOrEmpty(slot.ValidationError) ? null : slot.ValidationError;
        var siblingError = string.IsNullOrEmpty(sibling.ValidationError) ? null : sibling.ValidationError;
        AssertPeripheralOutcome(boundary, scenario is "dismissed" ? null : Primary, status, slotError, siblingError, logger.Calls);
        Assert.True(slot.IsAttached);
        Assert.Equal("mounted.d64", slot.FilePath);
        Assert.Equal(priorSiblingStatus, sibling.StatusText);
        if (scenario is "dismissed")
            Assert.Equal(priorCardStatus, slot.StatusText);
        if (scenario is "attach-rpc" or "detach-rpc")
            Assert.Equal(scenario is "attach-rpc" ? "AttachMediaAsync" : "DetachMediaAsync", Assert.Single(peer.Calls));
        else
            Assert.Empty(peer.Calls);
    }

    /// <summary>2026-11-27: qualify RomM under TEST-APP-EXCEPTION-001/registration-and-task-owner and success-and-cancel.</summary>
    [Theory]
    [InlineData("romm-detail", "correct")]
    [InlineData("romm-auto-connect", "correct")]
    [InlineData("romm-detail-cover", "correct")]
    [InlineData("romm-tile-cover", "correct")]
    [InlineData("romm-cover-release", "correct")]
    [InlineData("romm-cover-load", "correct")]
    [InlineData("romm-cover-load", "cancelled")]
    [InlineData("romm-cover-load", "false-log")]
    [InlineData("romm-cover-release", "missing-log")]
    [InlineData("romm-detail", "wrong-context")]
    public void Romm_owner_assertions_reject_unobserved_faults_and_false_cancellation_reports(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var fault = scenario is "cancelled" or "false-log" ? null : Primary;
        if (scenario is not ("cancelled" or "missing-log"))
            Write(logger, 101, LogLevel.Error, Primary, "operation-stopped", scenario is "wrong-context" ? Boundary : boundary);
        var status = fault is not null && !boundary.StartsWith("romm-cover-", StringComparison.Ordinal)
            ? "Library operation failed: original" : null;
        if (scenario is "correct" or "cancelled")
            AssertRommTaskOutcome(boundary, fault, status, logger.Calls);
        else
            Assert.ThrowsAny<XunitException>(() => AssertRommTaskOutcome(boundary, fault, status, logger.Calls));
    }

    /// <summary>Checks the error channel while retaining ordinary cover fallback and cancellation behavior.</summary>
    private static void AssertRommTaskOutcome(string boundary, Exception? fault, string? status, IReadOnlyList<LogCall> calls)
    {
        Assert.Equal(fault is not null && !boundary.StartsWith("romm-cover-", StringComparison.Ordinal)
            ? $"Library operation failed: {fault.Message}" : null, status);
        if (fault is null)
            Assert.Empty(calls);
        else
            AssertLog(Assert.Single(calls), 101, LogLevel.Error, fault, "operation-stopped", boundary);
    }

    /// <summary>2026-11-27: bind each detached RomM route to the view's real status surface.</summary>
    [AvaloniaTheory]
    [InlineData("romm-detail")]
    [InlineData("romm-auto-connect")]
    [InlineData("romm-detail-cover")]
    [InlineData("romm-tile-cover")]
    public async Task Bound_romm_library_owner_reports_a_later_fault(string boundary)
    {
        var logger = new RecordingLogger();
        var reporter = new AppExceptionBoundary(logger);
        var launchTarget = DispatchProxy.Create<ViceSharp.Avalonia.ViewModels.IGameLaunchTarget, DetachedRpcHost>();
        var cache = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"), "cache");
        var view = new ViceSharp.Avalonia.Views.LibraryView(
            new ViceSharp.Avalonia.ViewModels.RomMLibraryViewModel(launchTarget, cache), reporter);
        var status = Assert.Single(view.GetLogicalDescendants().OfType<global::Avalonia.Controls.TextBlock>(),
            text => text.Name is "RomMStatus");
        var work = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observed = view.RunOwnedLibraryAsync(boundary, () => work.Task);
        Assert.False(observed.IsCompleted);
        work.SetException(Primary);
        await observed;
        AssertRommTaskOutcome(boundary, Primary, status.Text, logger.Calls);
    }

    /// <summary>2026-11-27: inject a cover loader or cancellation callback fault while keeping the bitmap fallback intact.</summary>
    [AvaloniaTheory]
    [InlineData("romm-cover-load", "failed")]
    [InlineData("romm-cover-release", "callback-failed")]
    [InlineData("romm-cover-load", "cancelled")]
    public async Task Bound_romm_cover_keeps_fallback_on_failure_or_expected_cancellation(string boundary, string scenario)
    {
        var logger = new RecordingLogger();
        var image = new ViceSharp.Avalonia.Views.LibraryCoverImage(new AppExceptionBoundary(logger));
        if (scenario is "failed")
        {
            await image.LoadAsync(_ => Task.FromException<global::Avalonia.Media.Imaging.Bitmap?>(Primary));
        }
        else if (scenario is "callback-failed")
        {
            var work = new TaskCompletionSource<global::Avalonia.Media.Imaging.Bitmap?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = image.LoadAsync(async token =>
            {
                using var registration = token.Register(static () => throw Primary);
                return await work.Task.ConfigureAwait(true);
            });
            try
            {
                image.Clear();
            }
            finally
            {
                work.SetResult(null);
                await pending;
            }
        }
        else
        {
            var pending = image.LoadAsync(async token =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(true);
                return null;
            });
            image.Clear();
            await pending;
        }

        Assert.Null(image.Source);
        AssertRommTaskOutcome(boundary, scenario is "cancelled" ? null : Primary, null, logger.Calls);
    }


    /// <summary>Independent expected interactions for the approved lifecycle assertions.</summary>
    private static void AssertLifecycle(string criterion, List<string> calls)
    {
        switch (criterion)
        {
            case "registration-and-task-owner":
                Assert.Equal(["logger-ready", "register-observers", "startup-fault", "log-startup", "task-fault", "task-observed-by-owner", "unregister-observers"], calls);
                break;
            case "terminal-and-unobserved":
                Assert.Equal(["dispatcher-fault", "dispatcher-unhandled", "stop-dispatch", "contained-dispatch-handled", "clr-log-only", "unobserved-report-only"], calls);
                break;
            case "success-and-cancel":
                Assert.Equal(["success:0", "expected-cancellation"], calls);
                break;
            case "recover-eligible":
                Assert.Equal(["isolate", "owner-recover", "verify-usable", "resume"], calls);
                break;
            case "fault-isolation":
                Assert.Equal(["detach-damaged", "attach-replacement", "healthy-unchanged"], calls);
                break;
            case "unsafe-and-recovery-failed":
                Assert.Equal(["stop-unsafe", "attempt-recovery", "recovery-failed", "stop-failed"], calls);
                break;
            case "log-before-disposal":
                Assert.Equal(["log-startup", "log-terminal", "finalize-with-budget", "dispose-logger", "exit:1"], calls);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(criterion), criterion, "Unknown criterion");
        }
    }

    /// <summary>Provides standalone scripted boundary observations for testing the assertions.</summary>
    private static List<string> Fixture(string criterion) => criterion switch
    {
        "inventory" =>
        [
            "desktop-entry", "desktop-dispatch", "desktop-owned-async", "desktop-shutdown", "host-session",
            "console-entry", "console-run", "console-shutdown", "mac-entry", "android-entry", "ios-entry",
            "helper-entry", "capture-worker", "capture-async", "pacing-worker", "emulation-worker",
            "task-unobserved", "clr-terminal", "legacy-xbox", "runtime-limit",
        ],
        "registration-and-task-owner" => ["logger-ready", "register-observers", "startup-fault", "log-startup", "task-fault", "task-observed-by-owner", "unregister-observers"],
        "terminal-and-unobserved" => ["dispatcher-fault", "dispatcher-unhandled", "stop-dispatch", "contained-dispatch-handled", "clr-log-only", "unobserved-report-only"],
        "success-and-cancel" => ["success:0", "expected-cancellation"],
        "recover-eligible" => ["isolate", "owner-recover", "verify-usable", "resume"],
        "fault-isolation" => ["detach-damaged", "attach-replacement", "healthy-unchanged"],
        "unsafe-and-recovery-failed" => ["stop-unsafe", "attempt-recovery", "recovery-failed", "stop-failed"],
        "log-before-disposal" => ["log-startup", "log-terminal", "finalize-with-budget", "dispose-logger", "exit:1"],
        _ => throw new ArgumentOutOfRangeException(nameof(criterion), criterion, "Unknown fixture"),
    };

    /// <summary>Checks positive observations and requires each deliberately bad fixture to be rejected.</summary>
    private static void Verify(string scenario, Action assert, string positive = "correct")
    {
        if (string.Equals(scenario, positive, StringComparison.Ordinal))
            assert();
        else
            Assert.ThrowsAny<XunitException>(assert);
    }

    /// <summary>Sends mock observations through the real ILogger contract and structured state.</summary>
    private static void Write(ILogger logger, int eventId, LogLevel level, Exception? exception,
        string disposition, string boundary = Boundary, string? addedContext = null)
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Boundary"] = boundary,
            ["Disposition"] = disposition,
        };
        if (addedContext is not null)
            context["AddedContext"] = addedContext;
        logger.Log(level, new EventId(eventId), context, exception, static (state, _) => state["Disposition"]);
    }
}
