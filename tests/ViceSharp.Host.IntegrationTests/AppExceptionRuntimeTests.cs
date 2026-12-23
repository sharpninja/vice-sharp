using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ViceSharp.Avalonia.Host;
using ViceSharp.Host.Diagnostics;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>
/// Exercises the real CLR notifications outside the primary test process.
/// 2026-11-26: TEST-APP-EXCEPTION-001 terminal-and-unobserved and registration-and-task-owner,
/// and TEST-APP-EXCEPTION-003 log-before-disposal and duplicate-incident.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AppExceptionRuntimeTests(ITestOutputHelper output)
{
    private const string WorkerMarker = "vicesharp-test-fatal-worker";
    private const string TaskMarker = "vicesharp-test-unobserved-task";
    private const string ContinuedMarker = "vicesharp-test-child-continued";
    private const string HelperCloseFault = "vicesharp-test-helper-close-callback";
    private const string HelperClosed = "vicesharp-test-helper-close-completed";
    private const string HelperShutdownReport = "[Error 101] Application fault at helper-shutdown. Disposition: operation-stopped";
    private const string InvalidDesktopStateDiagnostic = "VICESHARP_DESKTOP_STATE_DIR must be an absolute directory path.";

    /// <summary>Qualifies TEST-APP-EXCEPTION-001/desktop-state-config diagnostics and process status.</summary>
    [Theory]
    [InlineData(2, InvalidDesktopStateDiagnostic, false, true)]
    [InlineData(134, InvalidDesktopStateDiagnostic, false, false)]
    [InlineData(0, InvalidDesktopStateDiagnostic, false, false)]
    [InlineData(2, "unrelated diagnostic", false, false)]
    [InlineData(2, InvalidDesktopStateDiagnostic, true, false)]
    public void Desktop_state_configuration_assertions_discriminate(int exitCode, string diagnostic, bool unhandled, bool expected)
    {
        var error = unhandled ? "Unhandled exception. " + diagnostic : diagnostic;
        if (expected)
            AssertDesktopStateConfigurationFailure(exitCode, error);
        else
            Assert.ThrowsAny<XunitException>(() => AssertDesktopStateConfigurationFailure(exitCode, error));
    }

    /// <summary>Exercises the shipped desktop entry point for TEST-APP-EXCEPTION-001/desktop-state-config.</summary>
    [Fact]
    public async Task Desktop_entry_rejects_relative_state_override_without_abort()
    {
        var child = await RunChildAsync("relative-state", runDesktopEntry: true);
        AssertDesktopStateConfigurationFailure(child.ExitCode, child.Error);
    }

    private static void AssertDesktopStateConfigurationFailure(int exitCode, string error)
    {
        Assert.Equal(2, exitCode);
        Assert.Contains(InvalidDesktopStateDiagnostic, error, StringComparison.Ordinal);
        Assert.DoesNotContain("Unhandled exception.", error, StringComparison.Ordinal);
    }

    /// <summary>Qualifies the host content-root and startup checks for TEST-CFG-001/desktop-host-config-root.</summary>
    [Theory]
    [InlineData(0, "settings", true)]
    [InlineData(0, "launch", false)]
    [InlineData(1, "settings", false)]
    public void Desktop_host_root_assertions_discriminate(int exitCode, string root, bool expected)
    {
        void Verify() => AssertDesktopHostConfigRoot(exitCode, $"Content root path: {root}", "settings");
        if (expected)
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Checks that a launch directory with malformed configuration does not affect the real desktop host.</summary>
    [Fact]
    public async Task Desktop_host_uses_settings_directory_instead_of_working_directory()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-host-config-");
        try
        {
            var child = await RunChildAsync("desktop-host-config-root", scratch.FullName);
            AssertDesktopHostConfigRoot(child.ExitCode, child.Output, Path.Combine(scratch.FullName, "state", "settings"));
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    private static void AssertDesktopHostConfigRoot(int exitCode, string output, string expectedRoot)
    {
        Assert.Equal(0, exitCode);
        Assert.Contains(output.Split('\n'), line =>
            string.Equals(line.Trim(), $"Content root path: {expectedRoot}", StringComparison.Ordinal));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation qualifies the
    /// host handoff assertions before binding them to a published loopback host.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("never-published")]
    [InlineData("still-listening")]
    [InlineData("attach-file-left")]
    [InlineData("wrong-fault")]
    public void Post_publication_rollback_assertions_reject_unreleased_host(string scenario)
    {
        var primary = new InvalidOperationException("client construction failed");
        var observed = scenario is "wrong-fault" ? new TimeoutException() : (Exception)primary;
        var published = scenario is not "never-published";
        var released = scenario is not "still-listening";
        var attachRemoved = scenario is not "attach-file-left";

        if (scenario is "correct")
            AssertPublishedHostRollback(primary, observed, published, released, attachRemoved);
        else
            Assert.ThrowsAny<XunitException>(() =>
                AssertPublishedHostRollback(primary, observed, published, released, attachRemoved));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation requires the same
    /// initiating exception and verifies listener and discovery ownership release.
    /// </summary>
    private static void AssertPublishedHostRollback(
        Exception primary, Exception? observed, bool published, bool listenerReleased, bool attachRemoved)
    {
        Assert.True(published);
        Assert.True(listenerReleased);
        Assert.True(attachRemoved);
        Assert.Same(primary, observed);
    }

    /// <summary>2026-12-18: qualifies TEST-APP-EXCEPTION-002/recover-eligible and fault-isolation for the desktop window.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("never-published")]
    [InlineData("listener-left")]
    [InlineData("publication-left")]
    [InlineData("wrong-fault")]
    [InlineData("duplicate-recovery")]
    [InlineData("premature-open")]
    [InlineData("missing-disconnected-reason")]
    [InlineData("missing-close")]
    [InlineData("nonzero-exit")]
    public void Window_fallback_assertions_reject_incomplete_isolation(string scenario)
    {
        var events = new List<string>
        {
            $"desktop-fallback published {scenario is not "never-published"} True",
            $"desktop-fallback recovered {scenario is not "wrong-fault"} {scenario is "publication-left"} {scenario is "listener-left"}",
            $"desktop-fallback opened {scenario is not "missing-disconnected-reason"}",
        };
        if (scenario is "duplicate-recovery")
            events.Insert(2, events[1]);
        if (scenario is "premature-open")
            (events[1], events[2]) = (events[2], events[1]);
        if (scenario is not "missing-close")
            events.Add("desktop-fallback closed");

        var exitCode = scenario is "nonzero-exit" ? 17 : 0;
        if (scenario is "correct")
            AssertDesktopFallback(exitCode, string.Join('\n', events));
        else
            Assert.ThrowsAny<XunitException>(() => AssertDesktopFallback(exitCode, string.Join('\n', events)));
    }

    /// <summary>2026-12-18: checks recovery of the original fault after host release and before the window opens.</summary>
    private static void AssertDesktopFallback(int exitCode, string output)
    {
        Assert.Equal(0, exitCode);
        Assert.Equal(
            [
                "desktop-fallback published True True",
                "desktop-fallback recovered True False False",
                "desktop-fallback opened True",
                "desktop-fallback closed",
            ],
            ReportLines(output, "desktop-fallback "), StringComparer.Ordinal);
    }

    /// <summary>2026-12-18: binds TEST-APP-EXCEPTION-002/recover-eligible and fault-isolation to the native desktop window.</summary>
    [Fact]
    [Trait("Category", "Diagnostic")]
    public async Task Native_window_binding_failure_opens_disconnected_after_host_rollback()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-window-fallback-");
        try
        {
            var child = await RunChildAsync("native-desktop-fallback", scratch.FullName).ConfigureAwait(true);
            AssertDesktopFallback(child.ExitCode, child.Output);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    /// <summary>2026-12-18: qualifies TEST-APP-EXCEPTION-002/secondary-failure when publication cannot be removed.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("returned")]
    [InlineData("fallback-opened")]
    [InlineData("listener-left")]
    [InlineData("wrong-primary")]
    [InlineData("missing-primary-report")]
    [InlineData("missing-cleanup-report")]
    [InlineData("duplicate-cleanup-report")]
    public void Window_fallback_rejection_assertions_require_the_original_startup_fault(string scenario)
    {
        var trace = $"desktop-fallback published True True\ndesktop-fallback rejected {scenario is not "wrong-primary"} True {scenario is "listener-left"}";
        if (scenario is "fallback-opened")
            trace += "\ndesktop-fallback opened True";
        const string report = "[Error 102] Secondary application fault at host-startup. Disposition: rollback-failed";
        var cleanup = scenario switch
        {
            "missing-cleanup-report" => string.Empty,
            "duplicate-cleanup-report" => report + "\n" + report,
            _ => report,
        };
        var error = scenario is "missing-primary-report" ? cleanup :
            "[Critical 101] Application fault at host-startup. Disposition: terminate\n" + cleanup;
        var exitCode = scenario is "returned" ? 0 : 17;
        if (scenario is "correct")
            AssertDesktopFallbackRejected(exitCode, trace, error);
        else
            Assert.ThrowsAny<XunitException>(() => AssertDesktopFallbackRejected(exitCode, trace, error));
    }

    /// <summary>2026-12-18: verifies separate cleanup reporting and prevents resumption when isolation fails.</summary>
    private static void AssertDesktopFallbackRejected(int exitCode, string output, string error)
    {
        Assert.Equal(17, exitCode);
        Assert.Equal(
            ["desktop-fallback published True True", "desktop-fallback rejected True True False"],
            ReportLines(output, "desktop-fallback "), StringComparer.Ordinal);
        Assert.Equal("[Critical 101] Application fault at host-startup. Disposition: terminate",
            Assert.Single(ReportLines(error, "[Critical 101]")));
        Assert.Equal("[Error 102] Secondary application fault at host-startup. Disposition: rollback-failed",
            Assert.Single(ReportLines(error, "[Error 102]")));
    }

    /// <summary>2026-12-18: exercises TEST-APP-EXCEPTION-002/secondary-failure in the actual startup owner.</summary>
    [Fact]
    [Trait("Category", "Diagnostic")]
    public async Task Native_window_binding_failure_does_not_recover_after_publication_cleanup_fails()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-window-fallback-rejected-");
        try
        {
            var child = await RunChildAsync("native-desktop-fallback-rejected", scratch.FullName).ConfigureAwait(true);
            AssertDesktopFallbackRejected(child.ExitCode, child.Output, child.Error);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    /// <summary>2026-12-18: qualifies TEST-APP-EXCEPTION-002/secondary-failure and TEST-APP-EXCEPTION-003/log-before-disposal for nested desktop shutdown.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("never-attached")]
    [InlineData("no-stop")]
    [InlineData("no-dispose")]
    [InlineData("wrong-primary")]
    [InlineData("wrong-secondary")]
    [InlineData("late-report")]
    [InlineData("duplicate-close")]
    [InlineData("listener-left")]
    [InlineData("wrong-publication")]
    [InlineData("returned")]
    [InlineData("late-exit")]
    public void Real_host_close_assertions_reject_incomplete_shutdown(string scenario)
    {
        var trace = new List<string>
        {
            $"desktop-shutdown-probe attached {scenario is not "never-attached"} True",
            "desktop-shutdown-probe stop",
            "desktop-shutdown-probe dispose",
            $"desktop-shutdown-probe primary {scenario is not "wrong-primary"}",
            $"desktop-shutdown-probe secondary stop {scenario is not "wrong-secondary"}",
            "desktop-shutdown-probe secondary dispose True",
            "desktop-shutdown-probe closed",
            $"desktop-shutdown-probe exit {scenario is not "wrong-publication"} {scenario is "listener-left"}",
        };
        if (scenario is "no-stop")
            trace.RemoveAt(1);
        if (scenario is "no-dispose")
            trace.RemoveAt(2);
        if (scenario is "late-report")
            (trace[5], trace[6]) = (trace[6], trace[5]);
        if (scenario is "duplicate-close")
            trace.Insert(7, trace[6]);

        var exitCode = scenario is "returned" ? 0 : 17;
        var closeDuration = TimeSpan.FromSeconds(scenario is "late-exit" ? 10 : 1);
        var probeOutput = string.Join('\n', trace);
        if (scenario is "correct")
            AssertNestedDesktopShutdown(exitCode, probeOutput, closeDuration);
        else
            Assert.ThrowsAny<XunitException>(() => AssertNestedDesktopShutdown(exitCode, probeOutput, closeDuration));
    }

    /// <summary>2026-12-18: requires both later stages and reports, exactly one close notification, and listener release.</summary>
    private static void AssertNestedDesktopShutdown(int exitCode, string output, TimeSpan closeDuration)
    {
        Assert.NotEqual(0, exitCode);
        Assert.InRange(closeDuration, TimeSpan.Zero, TimeSpan.FromSeconds(7));
        Assert.Equal(
            [
                "desktop-shutdown-probe attached True True",
                "desktop-shutdown-probe stop",
                "desktop-shutdown-probe dispose",
                "desktop-shutdown-probe primary True",
                "desktop-shutdown-probe secondary stop True",
                "desktop-shutdown-probe secondary dispose True",
                "desktop-shutdown-probe closed",
                "desktop-shutdown-probe exit True False",
            ],
            ReportLines(output, "desktop-shutdown-probe "), StringComparer.Ordinal);
    }

    /// <summary>
    /// 2026-12-19: TEST-APP-EXCEPTION-002/secondary-failure and TEST-APP-EXCEPTION-003/log-before-disposal.
    /// Qualifies the original cleanup fault and the deadline as separate outcomes when a later stage stalls.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("successful-exit")]
    [InlineData("substituted-primary")]
    [InlineData("missing-timeout")]
    [InlineData("late-primary")]
    [InlineData("duplicate-primary")]
    [InlineData("unbounded")]
    public void Shutdown_deadline_assertions_reject_losing_a_known_original_fault(string scenario)
    {
        var lines = new List<string>
        {
            "desktop-shutdown-probe attached True True",
            "desktop-shutdown-probe stop",
            "desktop-shutdown-probe dispose-held",
            $"desktop-shutdown-probe primary {scenario is not "substituted-primary"}",
            "desktop-shutdown-probe secondary stop True",
            "desktop-shutdown-probe secondary timeout True",
            "desktop-shutdown-probe closed",
        };
        if (scenario is "missing-timeout")
            lines.RemoveAt(5);
        if (scenario is "late-primary")
            (lines[3], lines[6]) = (lines[6], lines[3]);
        if (scenario is "duplicate-primary")
            lines.Insert(4, lines[3]);

        var exitCode = scenario is "successful-exit" ? 0 : 1;
        var retained = scenario is not "substituted-primary";
        var duration = TimeSpan.FromSeconds(scenario is "unbounded" ? 15 : 5);
        var probeOutput = string.Join('\n', lines);
        if (scenario is "correct")
            AssertKnownFaultAtShutdownDeadline(exitCode, retained, probeOutput, string.Empty, duration);
        else
            Assert.ThrowsAny<XunitException>(() =>
                AssertKnownFaultAtShutdownDeadline(exitCode, retained, probeOutput, string.Empty, duration));
    }

    /// <summary>2026-12-19: Checks the bounded, orderly shutdown and the recorded original fault before lifetime exit.</summary>
    private static void AssertKnownFaultAtShutdownDeadline(int exitCode, bool retained, string output, string error, TimeSpan duration)
    {
        ViceSharp.AppExceptionTesting.AppExceptionAssertions.AssertOrderlyDesktopShutdownFailure(exitCode, retained, error);
        Assert.InRange(duration, TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(10));
        Assert.Equal(
            [
                "desktop-shutdown-probe attached True True",
                "desktop-shutdown-probe stop",
                "desktop-shutdown-probe dispose-held",
                "desktop-shutdown-probe primary True",
                "desktop-shutdown-probe secondary stop True",
                "desktop-shutdown-probe secondary timeout True",
                "desktop-shutdown-probe closed",
            ],
            ReportLines(output, "desktop-shutdown-probe "), StringComparer.Ordinal);
    }

    /// <summary>2026-12-19: TEST-APP-EXCEPTION-002/secondary-failure retains the original fault before native exit despite stalled disposal.</summary>
    [Fact]
    [Trait("Category", "Diagnostic")]
    public async Task Native_window_preserves_a_known_fault_when_later_shutdown_exceeds_the_deadline()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-window-shutdown-deadline-");
        try
        {
            var child = await RunChildAsync("native-desktop-shutdown-deadline", scratch.FullName).ConfigureAwait(true);
            const string durationPrefix = "desktop-shutdown-duration ";
            const string retainedPrefix = "desktop-shutdown-retained ";
            var duration = Assert.Single(ReportLines(child.Output, durationPrefix));
            var retained = Assert.Single(ReportLines(child.Output, retainedPrefix));
            AssertKnownFaultAtShutdownDeadline(
                child.ExitCode, bool.Parse(retained.AsSpan(retainedPrefix.Length)), child.Output, child.Error,
                TimeSpan.FromMilliseconds(long.Parse(duration.AsSpan(durationPrefix.Length), CultureInfo.InvariantCulture)));
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    /// <summary>2026-12-22: TEST-APP-EXCEPTION-002/secondary-failure verifies a real pre-handoff publication fault,
    /// a separate hosted-service stop fault and the timeout of the independently held disposal stage.</summary>
    [Fact]
    [Trait("Category", "Diagnostic")]
    public async Task Native_host_startup_reports_prepublication_cleanup_fault_before_held_disposal()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-prepublication-rollback-");
        try
        {
            var child = await RunChildAsync("native-host-prepublication-rollback", scratch.FullName).ConfigureAwait(true);
            Assert.Equal(0, child.ExitCode);
            Assert.Single(ReportLines(child.Output, "desktop-shutdown-probe stop"));
            Assert.Single(ReportLines(child.Output, "desktop-shutdown-probe dispose-held"));
            Assert.Single(ReportLines(child.Output, "desktop-prepublication-fallback-suppressed True"));
            Assert.Single(ReportLines(child.Output, "desktop-prepublication-original True"));
            Assert.Single(ReportLines(child.Error, "[Critical 101] Application fault at host-startup. Disposition: terminate"));
            const string rollbackFailed = "[Error 102] Secondary application fault at host-startup. Disposition: rollback-failed";
            Assert.Equal([rollbackFailed, rollbackFailed], ReportLines(child.Error, rollbackFailed), StringComparer.Ordinal);
            Assert.Contains("Hosted service stop probe fault.", child.Error, StringComparison.Ordinal);
            Assert.Contains("Host startup rollback exceeded its exit budget.", child.Error, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception.", child.Error, StringComparison.Ordinal);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    /// <summary>2026-12-18: binds the qualified nested shutdown assertions to the actual native window and desktop host.</summary>
    [Fact]
    [Trait("Category", "Diagnostic")]
    public async Task Native_window_close_releases_host_after_three_nested_shutdown_faults()
    {
        var scratch = Directory.CreateTempSubdirectory("vicesharp-window-nested-shutdown-");
        try
        {
            var child = await RunChildAsync("native-desktop-nested-shutdown", scratch.FullName).ConfigureAwait(true);
            const string durationPrefix = "desktop-shutdown-duration ";
            var duration = Assert.Single(ReportLines(child.Output, durationPrefix));
            var milliseconds = long.Parse(duration.AsSpan(durationPrefix.Length), CultureInfo.InvariantCulture);
            AssertNestedDesktopShutdown(child.ExitCode, child.Output, TimeSpan.FromMilliseconds(milliseconds));
            const string retainedPrefix = "desktop-shutdown-retained ";
            var retained = Assert.Single(ReportLines(child.Output, retainedPrefix));
            ViceSharp.AppExceptionTesting.AppExceptionAssertions.AssertOrderlyDesktopShutdownFailure(
                child.ExitCode, bool.Parse(retained.AsSpan(retainedPrefix.Length)), child.Error);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation binds a desktop
    /// connection failure after real host publication and verifies release before fallback.
    /// </summary>
    [Fact]
    public async Task Desktop_binding_failure_releases_published_listener_and_discovery_file()
    {
        var primary = new InvalidOperationException("client construction failed");
        var path = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException",
            Guid.NewGuid().ToString("N"), "debug-attach.json");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        Uri? endpoint = null;
        var published = false;
        var fallbackSuppressed = false;

        var observed = await Record.ExceptionAsync(() => InProcessGrpcHost.StartForDesktopAsync<int>(
            host =>
            {
                endpoint = host.Endpoint;
                published = endpoint.IsLoopback && endpoint.Port > 0 && File.Exists(path);
                throw primary;
            },
            () => fallbackSuppressed = true, provisionDefaultRoms: false,
            cancellationToken: deadline.Token, debugAttachPath: path));

        var listenerReleased = false;
        if (endpoint is not null)
        {
            using var client = new TcpClient();
            try
            {
                await client.ConnectAsync(endpoint.Host, endpoint.Port, deadline.Token);
            }
            catch (SocketException error) when (error.SocketErrorCode == SocketError.ConnectionRefused)
            {
                listenerReleased = true;
            }
        }

        AssertPublishedHostRollback(primary, observed, published, listenerReleased, !File.Exists(path));
        Assert.False(fallbackSuppressed);
    }

    /// <summary>TEST-APP-EXCEPTION-002/secondary-failure exercises publication cleanup on a live desktop host.</summary>
    [Fact]
    public async Task Desktop_host_shutdown_releases_listener_after_publication_cleanup_fails()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var path = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException",
            Guid.NewGuid().ToString("N"), "debug-attach.json");
        var host = await InProcessGrpcHost.StartAsync(cancellation, path).ConfigureAwait(true);
        const BindingFlags instanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
        var app = Assert.IsType<WebApplication>(typeof(InProcessGrpcHost).GetField("_app", instanceFields)!.GetValue(host));
        try
        {
            Assert.True(File.Exists(path));
            using (var client = new TcpClient())
                await client.ConnectAsync(host.Endpoint.Host, host.Endpoint.Port, cancellation).ConfigureAwait(true);

            var publisher = Assert.IsType<DebugAttachFilePublisher>(
                typeof(InProcessGrpcHost).GetField("_debugAttachFilePublisher", instanceFields)!.GetValue(host));
            var writeLock = Assert.IsType<SemaphoreSlim>(
                typeof(DebugAttachFilePublisher).GetField("_writeLock", instanceFields)!.GetValue(publisher));
            writeLock.Dispose();

            var fault = await Record.ExceptionAsync(() => host.DisposeAsync().AsTask()).ConfigureAwait(true);
            Assert.IsType<ObjectDisposedException>(fault);
            using var retry = new TcpClient();
            var refused = await Assert.ThrowsAsync<SocketException>(() =>
                retry.ConnectAsync(host.Endpoint.Host, host.Endpoint.Port, cancellation).AsTask()).ConfigureAwait(true);
            Assert.Equal(SocketError.ConnectionRefused, refused.SocketErrorCode);
        }
        finally
        {
            await app.DisposeAsync().ConfigureAwait(true);
            File.Delete(path);
        }
    }

    /// <summary>TEST-APP-EXCEPTION-002/secondary-failure binds independent faults to real host stop and disposal.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Desktop_host_shutdown_keeps_original_stop_and_disposal_faults(bool failStop, bool failDisposal)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        var events = new List<string>();
        var stopFault = failStop ? new InvalidOperationException("hosted service stop") : null;
        var disposeFault = failDisposal ? new IOException("hosted service disposal") : null;
        var service = new ShutdownFaultService(events, stopFault, disposeFault);
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [] });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<IHostedService>(_ => service);
        var app = builder.Build();
        var path = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"), "debug-attach.json");
        try
        {
            await app.StartAsync(deadline.Token).ConfigureAwait(true);
            var endpoint = new Uri(Assert.Single(app.Urls));
            var diagnostics = new HostDiagnosticsState();
            diagnostics.UpdateEndpoint(endpoint);
            var publication = new DebugAttachFilePublisher(path, diagnostics);
            await publication.WriteAsync(deadline.Token).ConfigureAwait(true);
            var constructor = typeof(InProcessGrpcHost).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null, [typeof(WebApplication), typeof(Uri), typeof(bool), typeof(DebugAttachFilePublisher)], modifiers: null);
            Assert.NotNull(constructor);
            var host = Assert.IsType<InProcessGrpcHost>(constructor.Invoke([app, endpoint, false, publication]));

            var faults = await host.CollectShutdownFaultsAsync().WaitAsync(deadline.Token).ConfigureAwait(true);
            var expected = new Exception?[] { stopFault, disposeFault }.OfType<Exception>();
            Assert.Equal(expected, faults, ReferenceEqualityComparer.Instance);
            Assert.Equal(["stop", "dispose"], events);
            Assert.False(File.Exists(path));
            using var client = new TcpClient();
            var refused = await Assert.ThrowsAsync<SocketException>(() =>
                client.ConnectAsync(endpoint.Host, endpoint.Port, deadline.Token).AsTask()).ConfigureAwait(true);
            Assert.Equal(SocketError.ConnectionRefused, refused.SocketErrorCode);
        }
        finally
        {
            if (!events.Contains("dispose", StringComparer.Ordinal))
                await app.DisposeAsync().ConfigureAwait(true);
            File.Delete(path);
        }
    }

    private sealed class ShutdownFaultService(List<string> events, Exception? stopFault, Exception? disposeFault)
        : IHostedService, IAsyncDisposable
    {
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken)
        {
            events.Add("stop");
            return stopFault is null ? Task.CompletedTask : Task.FromException(stopFault);
        }

        public ValueTask DisposeAsync()
        {
            events.Add("dispose");
            return disposeFault is null ? ValueTask.CompletedTask : ValueTask.FromException(disposeFault);
        }
    }

    /// <summary>TEST-APP-EXCEPTION-002/fault-isolation checks real startup host rollback before process exit.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_native_window_failure_rolls_back_the_host_handoff()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var result = await RunChildAsync("native-desktop-startup-rollback", scratch).ConfigureAwait(true);
        Assert.Equal(17, result.ExitCode);
        Assert.Contains("handoff-published True True", result.Output, StringComparison.Ordinal);
        Assert.Contains("handoff-rollback False False", result.Output, StringComparison.Ordinal);
        Assert.Equal("[Critical 101] Application fault at desktop-entry. Disposition: terminate",
            Assert.Single(ReportLines(result.Error, "[Critical 101]")));
        Assert.Contains("System.IO.IOException: vicesharp-test-window-handoff-fault", result.Error, StringComparison.Ordinal);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident qualifies the
    /// assertions for an owned fault that escapes to the real CLR observer.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("duplicate")]
    [InlineData("wrong-owner")]
    [InlineData("lost-original")]
    [InlineData("continued")]
    public void Propagating_terminal_assertions_reject_duplicate_or_missing_owner(string scenario)
    {
        const string original = "vicesharp-test-propagating-worker";
        var childOutput = scenario is "continued" ? ContinuedMarker : string.Empty;
        var owner = scenario is "wrong-owner" ? "clr-terminal" : "owned-worker";
        var body = scenario is "lost-original" ? "alternate-fault" : original;
        var log = $"[Critical 101] Application fault at {owner}. Disposition: terminate\nInvalidOperationException: {body}\n";
        if (scenario is "duplicate")
            log += "[Critical 101] Application fault at clr-terminal. Disposition: terminate\n";

        if (scenario is "correct")
            AssertOwnedClrPropagation(134, childOutput, log);
        else
            Assert.ThrowsAny<XunitException>(() => AssertOwnedClrPropagation(134, childOutput, log));
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident asserts one original owned report.</summary>
    private static void AssertOwnedClrPropagation(int exitCode, string output, string error)
    {
        Assert.NotEqual(0, exitCode);
        Assert.DoesNotContain(ContinuedMarker, output, StringComparison.Ordinal);
        Assert.Equal("[Critical 101] Application fault at owned-worker. Disposition: terminate",
            Assert.Single(ReportLines(error, "[Critical 101]")));
        Assert.Contains("InvalidOperationException: vicesharp-test-propagating-worker", error, StringComparison.Ordinal);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/duplicate-incident sends a nested
    /// owned worker failure through the actual CLR unhandled observer.
    /// </summary>
    [Fact]
    public async Task Owned_worker_fault_propagates_to_clr_with_one_primary_record()
    {
        var child = await RunChildAsync("vicesharp-test-propagating-worker");
        AssertOwnedClrPropagation(child.ExitCode, child.Output, child.Error);
    }

    /// <summary>Proves the AppDomain-only path logs before CLR termination.</summary>
    [Fact]
    public async Task Clr_terminal_worker_fault_reports_once_and_stops_the_process()
    {
        var result = await RunChildAsync(WorkerMarker);
        Assert.NotEqual(0, result.ExitCode);
        Assert.DoesNotContain(ContinuedMarker, result.Output, StringComparison.Ordinal);
        Assert.Single(ReportLines(result.Error, "[Critical 101] Application fault at clr-terminal."));
        Assert.Contains("InvalidOperationException: " + WorkerMarker, result.Error, StringComparison.Ordinal);
    }

    /// <summary>Proves the process observer registers only once and an unobserved task is report-only.</summary>
    [Fact]
    public async Task Unobserved_task_reports_once_and_keeps_the_process_alive()
    {
        var result = await RunChildAsync(TaskMarker);
        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains(ContinuedMarker, result.Output, StringComparison.Ordinal);
        Assert.Single(ReportLines(result.Error, "[Error 101] Application fault at task-unobserved. Disposition: report-only"));
        Assert.Contains("InvalidOperationException: " + TaskMarker, result.Error, StringComparison.Ordinal);
        Assert.Empty(ReportLines(result.Error, "[Critical 101]"));
    }

    /// <summary>Proves normal native Win32 window startup, close, and settings persistence in isolation.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_desktop_opens_and_closes_with_isolated_settings()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var result = await RunChildAsync("native-desktop", scratch);
        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("vicesharp-test-desktop-opened", result.Output, StringComparison.Ordinal);
        Assert.Contains("vicesharp-test-desktop-closed", result.Output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(scratch, "vice-sharp-ui.ini")), "The close path did not persist into its isolated directory.");
        Assert.Empty(ReportLines(result.Error, "[Critical 101]"));
    }

    /// <summary>2026-11-26: TEST-APP-EXCEPTION-003/log-before-disposal exercises the native missing-stderr route.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_startup_fault_with_no_stderr_is_retained_before_exit()
    {
        const string mode = "vicesharp-test-no-stderr";
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var result = await RunChildAsync(mode, scratch);
        Assert.Equal(17, result.ExitCode);
        Assert.Empty(result.Error);
        var log = Assert.Single(Directory.GetFiles(scratch, "application-faults-*.log"));
        var report = await File.ReadAllTextAsync(log, TestContext.Current.CancellationToken);
        Assert.Equal("[Critical 101] Application fault at desktop-entry. Disposition: terminate",
            Assert.Single(ReportLines(report, "[Critical 101]")));
        Assert.Contains("InvalidOperationException: " + mode, report, StringComparison.Ordinal);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure qualifies the native
    /// helper's cancellation-report and close order independently of its lifetime.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("dropped-report")]
    [InlineData("duplicate-report")]
    [InlineData("substituted-fault")]
    [InlineData("closed-first")]
    [InlineData("terminal-report")]
    [InlineData("failed-exit")]
    public void Helper_shutdown_assertions_reject_missing_or_misattributed_callback_failure(string scenario)
    {
        var lines = new List<string>();
        if (scenario is "closed-first")
            lines.Add(HelperClosed);
        if (scenario is not "dropped-report")
        {
            lines.Add(HelperShutdownReport);
            lines.Add("System.InvalidOperationException: " +
                (scenario is "substituted-fault" ? "a different callback" : HelperCloseFault));
        }
        if (scenario is "duplicate-report")
            lines.Add(HelperShutdownReport);
        if (scenario is "terminal-report")
            lines.Add("[Critical 101] Application fault at helper-entry. Disposition: terminate");
        if (scenario is not "closed-first")
            lines.Add(HelperClosed);

        void Verify() => AssertHelperShutdown(scenario is "failed-exit" ? 17 : 0, string.Join('\n', lines));
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure binds the mock to the native Win32 helper.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_native_helper_reports_delayed_cancellation_before_closing()
    {
        var result = await RunChildAsync("native-helper-close");
        AssertHelperShutdown(result.ExitCode, result.Error);
    }

    /// <summary>Qualifies the terminal assertions for TEST-APP-EXCEPTION-001 with scripted outcomes.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("missing-callback")]
    [InlineData("missing-report")]
    [InlineData("wrong-boundary")]
    [InlineData("duplicate-report")]
    [InlineData("replaced-fault")]
    [InlineData("continued")]
    [InlineData("handled")]
    [InlineData("returned")]
    public void Helper_dispatcher_assertions_reject_incomplete_terminal_outcomes(string scenario)
    {
        const string boundary = "helper-entry";
        var lines = new List<string>();
        if (scenario is not "missing-callback")
            lines.Add("dispatcher-entered");
        if (scenario is "wrong-boundary")
            lines.Add("dispatcher-report clr-terminal True");
        else if (scenario is not "missing-report")
            lines.Add($"dispatcher-report {boundary} {scenario is not "replaced-fault"}");
        if (scenario is "duplicate-report")
            lines.Add("dispatcher-report clr-terminal True");
        lines.Add($"dispatcher-observed {scenario is "handled"} True");
        if (scenario is "continued")
            lines.Add("dispatcher-continued");

        void Verify() => AssertNativeDispatcherFault(scenario is "returned" ? 0 : 17, string.Join('\n', lines), boundary);
        if (scenario is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Exercises the actual Win32 helper dispatcher for TEST-APP-EXCEPTION-001/terminal-and-unobserved.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_native_helper_dispatcher_fault_reaches_its_entry_boundary()
    {
        var result = await RunChildAsync("native-helper-dispatcher-fault");
        AssertNativeDispatcherFault(result.ExitCode, result.Error, "helper-entry");
    }

    /// <summary>TEST-APP-EXCEPTION-001/terminal-and-unobserved verifies the running desktop dispatcher.</summary>
    [Fact]
    [Trait("Host", "Windows")]
    public async Task Windows_native_desktop_dispatcher_fault_remains_terminal() =>
        await VerifyNativeDesktopDispatcherAsync();

    /// <summary>TEST-APP-EXCEPTION-001/terminal-and-unobserved uses an explicitly provisioned X display.</summary>
    [Fact]
    [Trait("Host", "Linux")]
    [Trait("Category", "Diagnostic")]
    public async Task Linux_native_desktop_dispatcher_fault_remains_terminal() =>
        await VerifyNativeDesktopDispatcherAsync();

    private async Task VerifyNativeDesktopDispatcherAsync()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "ViceSharp.AppException", Guid.NewGuid().ToString("N"));
        var result = await RunChildAsync("native-desktop-dispatcher-fault", scratch).ConfigureAwait(false);
        AssertNativeDispatcherFault(result.ExitCode, result.Error, "desktop-dispatch");
    }

    /// <summary>Requires original logger identity, unchanged framework disposition, and no continuation before exit.</summary>
    private static void AssertNativeDispatcherFault(int exitCode, string error, string boundary)
    {
        Assert.NotEqual(0, exitCode);
        var lines = error.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        const string entered = "dispatcher-entered";
        var report = $"dispatcher-report {boundary} True";
        Assert.Single(lines, line => line is entered);
        Assert.Equal(report, Assert.Single(ReportLines(error, "dispatcher-report ")));
        var reportIndex = Array.IndexOf(lines, report);
        Assert.True(Array.IndexOf(lines, entered) < reportIndex);
        Assert.Equal("dispatcher-observed False True", Assert.Single(ReportLines(error, "dispatcher-observed ")));
        Assert.DoesNotContain(lines, line => line is "dispatcher-continued");
    }

    /// <summary>Checks that the original delayed callback failure was reported once before the helper closed cleanly.</summary>
    private static void AssertHelperShutdown(int exitCode, string error)
    {
        Assert.Equal(0, exitCode);
        var lines = error.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        Assert.Single(lines, line => line is HelperShutdownReport);
        Assert.Single(lines, line => line is HelperClosed);
        const string originalFault = "System.InvalidOperationException: " + HelperCloseFault;
        Assert.Single(lines, line => line is originalFault);
        var reportIndex = Array.IndexOf(lines, HelperShutdownReport);
        var originalIndex = Array.IndexOf(lines, originalFault);
        var closedIndex = Array.IndexOf(lines, HelperClosed);
        Assert.True(reportIndex < originalIndex && originalIndex < closedIndex,
            "The original callback failure must reach the helper log before the close completes.");
        Assert.Empty(ReportLines(error, "[Critical 101]"));
    }

    /// <summary>
    /// 2026-11-26: TEST-APP-EXCEPTION-003/provider-failure. Proves the bounded
    /// reporting assertions reject a lost attempt, duplicate report, altered
    /// outcome, misrouted output, and delay after a logging provider blocks.
    /// </summary>
    [Theory]
    [InlineData("provider", "correct")]
    [InlineData("stderr", "correct")]
    [InlineData("fallback", "correct")]
    [InlineData("provider", "lost")]
    [InlineData("provider", "recursive")]
    [InlineData("stderr", "wrong-disposition")]
    [InlineData("fallback", "wrong-route")]
    [InlineData("fallback", "excessive-wait")]
    public void Bounded_reporting_assertions_reject_bad_outcomes(string route, string scenario)
    {
        var expectedExitCode = route is "provider" ? 73 : 17;
        var observed = new BlockedLogObservation(
            Route: scenario is "wrong-route" ? "stderr" : route,
            Attempts: scenario is "lost" ? 0 : scenario is "recursive" ? 2 : 1,
            PreservedDisposition: scenario is not "wrong-disposition",
            WaitMilliseconds: scenario is "excessive-wait" ? 2_001 : 250);

        if (scenario is "correct")
            AssertBoundedLogging(route, expectedExitCode, observed);
        else
            Assert.ThrowsAny<XunitException>(() => AssertBoundedLogging(route, expectedExitCode, observed));
    }

    /// <summary>2026-11-26: binds the mock-proven bounded reporting assertions to disposable child processes.</summary>
    [Theory]
    [InlineData("provider")]
    [InlineData("stderr")]
    [InlineData("fallback")]
    public async Task Blocked_logging_cannot_prevent_recovery_or_the_original_exit(string route)
    {
        var child = await RunChildAsync("blocked-log", route);
        var fields = Assert.Single(ReportLines(child.Output, "bounded-log ")).Split(' ');
        Assert.Equal(5, fields.Length);
        var observed = new BlockedLogObservation(fields[1],
            int.Parse(fields[2], CultureInfo.InvariantCulture),
            bool.Parse(fields[3]),
            long.Parse(fields[4], CultureInfo.InvariantCulture));
        AssertBoundedLogging(route, child.ExitCode, observed);
        Assert.Empty(child.Error);
    }

    /// <summary>Checks the observed report attempt, original disposition, and elapsed wait.</summary>
    private static void AssertBoundedLogging(string route, int exitCode, BlockedLogObservation observed)
    {
        Assert.Equal(route, observed.Route);
        Assert.Equal(1, observed.Attempts);
        Assert.True(observed.PreservedDisposition);
        Assert.Equal(route is "provider" ? 73 : 17, exitCode);
        Assert.InRange(observed.WaitMilliseconds, 0, 2_000);
    }

    /// <summary>Observation from one child process in which a logging attempt is held open.</summary>
    private sealed record BlockedLogObservation(string Route, int Attempts, bool PreservedDisposition, long WaitMilliseconds);

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/provider-failure and duplicate-incident
    /// qualify the saturation and overlapping-notification assertions.
    /// </summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("not-saturated")]
    [InlineData("fatal-dropped")]
    [InlineData("duplicate-fatal")]
    [InlineData("changed-exit")]
    [InlineData("wrong-primary")]
    [InlineData("excessive-wait")]
    public void Saturated_logging_assertions_reject_missing_or_duplicate_fatal_attempts(string scenario)
    {
        var recoverableAttempts = scenario is "not-saturated" ? 3 : 4;
        var criticalAttempts = scenario is "fatal-dropped" ? 0 : scenario is "duplicate-fatal" ? 2 : 1;
        var exitCode = scenario is "changed-exit" ? 1 : 17;
        var observed = new BlockedLogObservation("saturated", criticalAttempts, scenario is not "wrong-primary",
            scenario is "excessive-wait" ? 2_001 : 250);

        if (scenario is "correct")
            AssertSaturatedLogging(recoverableAttempts, exitCode, observed);
        else
            Assert.ThrowsAny<XunitException>(() => AssertSaturatedLogging(recoverableAttempts, exitCode, observed));
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/provider-failure confirms the four
    /// recoverable attempts are still blocked and reuses the bounded fatal assertions.
    /// </summary>
    private static void AssertSaturatedLogging(int recoverableAttempts, int exitCode, BlockedLogObservation observed)
    {
        Assert.Equal(4, recoverableAttempts);
        AssertBoundedLogging("saturated", exitCode, observed);
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-003/provider-failure and duplicate-incident
    /// exercise the available Critical destination with and without saturated capacity.
    /// </summary>
    [Theory]
    [InlineData("saturated-log", 4)]
    [InlineData("overlapping-terminal", 0)]
    public async Task Terminal_report_survives_blocked_recoverable_sinks_and_overlapping_delivery(string mode, int blockedReports)
    {
        var child = await RunChildAsync(mode);
        var fields = Assert.Single(ReportLines(child.Output, "saturated-log ")).Split(' ');
        Assert.Equal(5, fields.Length);
        var attempts = int.Parse(fields[1], CultureInfo.InvariantCulture);
        var observed = new BlockedLogObservation("saturated", int.Parse(fields[2], CultureInfo.InvariantCulture),
            bool.Parse(fields[3]), long.Parse(fields[4], CultureInfo.InvariantCulture));
        if (blockedReports == 4)
            AssertSaturatedLogging(attempts, child.ExitCode, observed);
        else
        {
            Assert.Equal(0, attempts);
            AssertBoundedLogging("saturated", child.ExitCode, observed);
        }

        Assert.Empty(child.Error);
    }

    /// <summary>Starts the selected probe in a disposable CLR child and captures its raw process streams.</summary>
    private async Task<(int ExitCode, string Output, string Error)> RunChildAsync(string mode, string? scratch = null,
        bool runDesktopEntry = false)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
        var start = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsLinux() ? "prlimit" : dotnet,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        if (OperatingSystem.IsLinux())
        {
            start.ArgumentList.Add("--core=0");
            start.ArgumentList.Add("--");
            start.ArgumentList.Add(dotnet);
        }

        if (runDesktopEntry)
        {
            start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "ViceSharp.Avalonia.dll"));
            start.Environment["VICESHARP_DESKTOP_STATE_DIR"] = mode;
            start.Environment.Remove("DISPLAY");
            start.Environment.Remove("WAYLAND_DISPLAY");
        }
        else
        {
            start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "ViceSharp.AppException.Probe.dll"));
            start.ArgumentList.Add(mode);
            if (scratch is not null)
                start.ArgumentList.Add(scratch);
        }
        start.Environment["DOTNET_DbgEnableMiniDump"] = "0";
        start.Environment["VICESHARP_REMOTECONTROL_ENABLE"] = "0";

        using var child = Process.Start(start) ?? throw new InvalidOperationException("The CLR probe could not start.");
        var stdout = child.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = child.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await child.WaitForExitAsync(timeout.Token).ConfigureAwait(true);
            var result = (child.ExitCode, Output: await stdout.ConfigureAwait(true), Error: await stderr.ConfigureAwait(true));
            output.WriteLine($"Child exit {result.ExitCode}\nstdout:\n{result.Output}\nstderr:\n{result.Error}");
            return result;
        }
        catch (OperationCanceledException fault) when (!cancellationToken.IsCancellationRequested)
        {
            if (!child.HasExited)
                child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync(cancellationToken).ConfigureAwait(true);
            throw new TimeoutException($"CLR probe '{mode}' timed out.\nstdout:\n{await stdout.ConfigureAwait(true)}\nstderr:\n{await stderr.ConfigureAwait(true)}", fault);
        }
        finally
        {
            if (!child.HasExited)
                child.Kill(entireProcessTree: true);
        }
    }

    /// <summary>Selects only structured report lines from the bootstrap logger.</summary>
    private static IEnumerable<string> ReportLines(string output, string prefix) =>
        output.Split('\n').Select(line => line.TrimEnd('\r'))
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal));
}
