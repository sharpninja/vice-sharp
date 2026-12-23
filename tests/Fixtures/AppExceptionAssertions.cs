using Microsoft.Extensions.Logging;
using Xunit;

namespace ViceSharp.AppExceptionTesting;

/// <summary>Shared observations and assertions for mock-first exception tests and real process fixtures.</summary>
internal static class AppExceptionAssertions
{
    internal const string Boundary = "desktop-operation";
    internal const string Secret = "planted-test-secret";
    internal const string Payload = "planted-test-payload";

    /// <summary>
    /// 2026-11-29: TEST-APP-EXCEPTION-002/fault-isolation verifies release
    /// and sibling progress before the primary report, including after a separate cleanup fault.
    /// </summary>
    internal static void AssertMuxedAudioFailure(MuxedAudioFailureObservation observation, Exception fault,
        IReadOnlyList<LogCall> calls, Exception? cleanupFault = null)
    {
        Assert.False(observation.RegisteredActive);
        Assert.False(observation.VideoActive);
        Assert.False(observation.TapAttached);
        Assert.True(observation.RecorderReleased);
        Assert.True(observation.HealthySiblingAdvanced);
        Assert.True(observation.StoppedBeforeReport);
        if (cleanupFault is null)
        {
            AssertLog(Assert.Single(calls), 101, LogLevel.Error, fault, "operation-stopped", "capture-audio-accept");
            return;
        }

        Assert.Collection(calls,
            call => AssertLog(call, 102, LogLevel.Error, cleanupFault, "cleanup-failed", "capture-audio-accept"),
            call => AssertLog(call, 101, LogLevel.Error, fault, "operation-stopped", "capture-audio-accept"));
    }

    internal sealed record MuxedAudioFailureObservation(bool RegisteredActive, bool VideoActive, bool TapAttached,
        bool RecorderReleased, bool HealthySiblingAdvanced, bool StoppedBeforeReport);

    /// <summary>2026-12-18: TEST-APP-EXCEPTION-002/secondary-failure checks release before registration and cleanup of a late accept.</summary>
    internal static void AssertVideoStartupRollback(VideoStartupRollbackObservation observation, Exception original,
        Exception cancellationFault, IReadOnlyList<LogCall> calls)
    {
        Assert.Same(original, observation.Escaped);
        Assert.True(observation.EncoderWasRunning);
        Assert.True(observation.EncoderExited);
        Assert.True(observation.AudioListenerClosed);
        Assert.True(observation.AcceptPendingAtRollback);
        Assert.True(observation.LateClientClosed);
        AssertLog(Assert.Single(calls), 102, LogLevel.Error, cancellationFault, "rollback-failed", "capture-video-start");
    }

    /// <summary>2026-12-18: records native release evidence for TEST-APP-EXCEPTION-002/secondary-failure.</summary>
    internal sealed record VideoStartupRollbackObservation(Exception Escaped, bool EncoderWasRunning, bool EncoderExited,
        bool AudioListenerClosed, bool AcceptPendingAtRollback, bool LateClientClosed);

    /// <summary>2026-12-18: TEST-APP-EXCEPTION-002/unsafe-and-recovery-failed requires a failed desktop exit without an exception escaping native window code.</summary>
    internal static void AssertOrderlyDesktopShutdownFailure(int exitCode, bool originalRetained, string childError)
    {
        Assert.Equal(1, exitCode);
        Assert.True(originalRetained);
        Assert.DoesNotContain("Unhandled exception.", childError, StringComparison.Ordinal);
        Assert.DoesNotContain("Application fault at clr-terminal.", childError, StringComparison.Ordinal);
    }

    /// <summary>Asserts exception identity, severity, stable event and the allowed structured context.</summary>
    internal static void AssertLog(LogCall call, int eventId, LogLevel level, Exception exception, string disposition,
        string boundary = Boundary)
    {
        Assert.Same(exception, call.Exception);
        Assert.Equal(eventId, call.Event.Id);
        Assert.Equal(level, call.Level);
        Assert.Equal(boundary, call.Context["Boundary"]);
        Assert.Equal(disposition, call.Context["Disposition"]);
        Assert.DoesNotContain(call.Context.Values, value => value is Secret);
        Assert.DoesNotContain(call.Context.Values, value => value is Payload);
        Assert.Equal(2, call.Context.Count);
    }

    /// <summary>Captures the state sent to ILogger independently of the formatted message.</summary>
    internal sealed record LogCall(EventId Event, LogLevel Level, Exception? Exception, IReadOnlyDictionary<string, string> Context);

    /// <summary>Records ILogger calls, including attempts before a configured sink failure.</summary>
    internal sealed class RecordingLogger(Exception? providerFault = null, Action<LogCall>? onLog = null) : ILogger
    {
        /// <summary>Calls seen by the provider, in order.</summary>
        public List<LogCall> Calls { get; } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var context = state is IReadOnlyDictionary<string, string> scripted
                ? scripted
                : Assert.IsAssignableFrom<IReadOnlyList<KeyValuePair<string, object?>>>(state)
                    .Where(field => field.Key is not "{OriginalFormat}")
                    .ToDictionary(field => field.Key, field => Assert.IsType<string>(field.Value), StringComparer.Ordinal);
            var call = new LogCall(eventId, logLevel, exception, context);
            Calls.Add(call);
            onLog?.Invoke(call);
            if (providerFault is not null)
                throw providerFault;
        }
    }
}
