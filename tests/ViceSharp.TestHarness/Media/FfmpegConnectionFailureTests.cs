namespace ViceSharp.TestHarness.Media;

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using ViceSharp.Abstractions;
using ViceSharp.Core.Media;
using Xunit;
using Xunit.Sdk;

/// <summary>2026-11-28: TEST-APP-EXCEPTION-002/secondary-failure covers the video accept deadline.</summary>
public sealed class FfmpegConnectionFailureTests
{
    private const string DeadlineMessage = "video connection deadline";
    private const string Boundary = "capture-video-accept";
    private const string Disposition = "late-connect-failed";

    /// <summary>Qualifies independent observations of the startup timeout and the later original failure.</summary>
    [Theory]
    [InlineData("correct")]
    [InlineData("lost-timeout")]
    [InlineData("lost-late-failure")]
    [InlineData("wrong-failure")]
    [InlineData("wrong-owner")]
    [InlineData("wrong-disposition")]
    [InlineData("duplicate")]
    public void Video_deadline_assertions_require_the_original_late_failure(string variant)
    {
        var lateFault = new IOException("listener failed after deadline");
        Exception timeout = variant is "lost-timeout" ? lateFault : new InvalidOperationException(DeadlineMessage);
        var report = new LogObservation(102, LogLevel.Error,
            variant is "wrong-failure" ? new IOException(lateFault.Message) : lateFault,
            variant is "wrong-owner" ? "capture-audio-accept" : Boundary,
            variant is "wrong-disposition" ? "operation-stopped" : Disposition);
        LogObservation[] observed = variant switch
        {
            "lost-late-failure" => [],
            "duplicate" => [report, report],
            _ => [report],
        };

        void Verify() => AssertLateVideoFailure(timeout, lateFault, observed);
        if (variant is "correct")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    /// <summary>Checks both dispositions without conflating the timeout and its secondary failure.</summary>
    private static void AssertLateVideoFailure(Exception timeout, Exception lateFault, IReadOnlyList<LogObservation> observed)
    {
        Assert.Equal(DeadlineMessage, Assert.IsType<InvalidOperationException>(timeout).Message);
        var secondary = Assert.Single(observed);
        Assert.Equal(102, secondary.EventId);
        Assert.Equal(LogLevel.Error, secondary.Level);
        Assert.Equal(Boundary, secondary.Owner);
        Assert.Equal(Disposition, secondary.Disposition);
        Assert.Same(lateFault, secondary.Fault);
    }

    /// <summary>2026-11-28: binds the assertions to the actual FFmpeg startup connection owner.</summary>
    [Fact]
    public async Task Bound_video_deadline_observes_later_original_failure()
    {
        var pending = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reporter = new RecordingLogger();
        var owner = CancellationToken.None;
        var timeout = Assert.IsType<InvalidOperationException>(Record.Exception(() => FfmpegVideoRecorder.ConnectVideo(token =>
        {
            owner = token;
            return pending.Task;
        }, TimeSpan.Zero, () => DeadlineMessage, new AppExceptionBoundary(reporter))));
        Assert.False(pending.Task.IsCompleted);

        var lateFault = new IOException("listener failed after deadline");
        pending.SetException(lateFault);
        try
        {
            await reporter.Written.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            AssertLateVideoFailure(timeout, lateFault, reporter.Calls.ToArray());
            Assert.True(owner.IsCancellationRequested);
        }
        finally
        {
            // Observe the fixture task even when the pre-fix product leaves it unowned.
            _ = pending.Task.Exception;
        }
    }

    /// <summary>2026-11-28: verifies that the startup owner propagates a completed failure as its original exception.</summary>
    [Fact]
    public void Completed_video_accept_fault_remains_the_startup_failure()
    {
        var logger = new RecordingLogger();
        var original = new IOException("could not accept video");
        var caught = Record.Exception(() => FfmpegVideoRecorder.ConnectVideo(
            _ => Task.FromException<TcpClient>(original), TimeSpan.Zero, () => DeadlineMessage, new AppExceptionBoundary(logger)));

        Assert.Same(original, caught);
        Assert.Empty(logger.Calls);
    }

    /// <summary>2026-11-28: verifies quiet owner cancellation of an actual pending socket.</summary>
    [Fact]
    public async Task Native_video_accept_cancels_quietly_for_its_owner()
    {
        var logger = new RecordingLogger();
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var owner = new CancellationTokenSource();
            var pending = listener.AcceptTcpClientAsync(owner.Token).AsTask();
            var retirement = FfmpegVideoRecorder.RetireVideoAcceptAsync(pending, owner, new AppExceptionBoundary(logger));
            listener.Stop();
            await retirement.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            Assert.True(pending.IsCanceled);
            Assert.Empty(logger.Calls);
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>2026-11-28: verifies that a successful late accept closes the connected client's stream.</summary>
    [Fact]
    public async Task Bound_video_deadline_closes_a_late_connected_client()
    {
        var logger = new RecordingLogger();
        var pending = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = Record.Exception(() => FfmpegVideoRecorder.ConnectVideo(
            _ => pending.Task, TimeSpan.Zero, () => DeadlineMessage, new AppExceptionBoundary(logger)));
        Assert.Equal(DeadlineMessage, Assert.IsType<InvalidOperationException>(timeout).Message);

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(5));
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var peer = new TcpClient();
            var endpoint = (IPEndPoint)listener.LocalEndpoint;
            await peer.ConnectAsync(endpoint.Address, endpoint.Port, budget.Token);
            using var accepted = await listener.AcceptTcpClientAsync(budget.Token);
            pending.SetResult(accepted);

            Assert.Equal(0, await peer.GetStream().ReadAsync(new byte[1], budget.Token));
            Assert.Empty(logger.Calls);
        }
        finally
        {
            pending.TrySetCanceled(TestContext.Current.CancellationToken);
            listener.Stop();
        }
    }

    private sealed record LogObservation(int EventId, LogLevel Level, Exception? Fault, string Owner, string Disposition);

    private sealed class RecordingLogger : ILogger
    {
        public ConcurrentQueue<LogObservation> Calls { get; } = new();
        public TaskCompletionSource Written { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var context = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(state)
                .ToDictionary(field => field.Key, field => field.Value, StringComparer.Ordinal);
            Calls.Enqueue(new LogObservation(eventId.Id, logLevel, exception,
                Assert.IsType<string>(context["Boundary"]), Assert.IsType<string>(context["Disposition"])));
            Written.TrySetResult();
        }
    }
}
