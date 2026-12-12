using System.Diagnostics;
using System.Net.Sockets;
using System.Reflection;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using static ViceSharp.AppExceptionTesting.AppExceptionAssertions;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>2026-11-28: TEST-APP-EXCEPTION-002/fault-isolation with native FFmpeg transport.</summary>
[Trait("Category", "Integration")]
[Trait("Capability", "Ffmpeg")]
public sealed class AppExceptionMuxedCaptureTests
{
    /// <summary>
    /// 2026-11-29: TEST-APP-EXCEPTION-002/fault-isolation verifies that a
    /// separate cancellation callback fault cannot prevent native process and listener release.
    /// </summary>
    [Theory]
    [InlineData("semaphore", false, false)]
    [InlineData("vice", false, false)]
    [InlineData("semaphore", true, false)]
    [InlineData("vice", true, false)]
    [InlineData("semaphore", false, true)]
    [InlineData("vice", false, true)]
    [InlineData("semaphore", true, true)]
    [InlineData("vice", true, true)]
    public async Task Audio_accept_failure_releases_active_muxed_capture(
        string strategy, bool unrelatedCancellation, bool failCancelCallback)
    {
        var ffmpeg = FfmpegLocator.Locate();
        if (ffmpeg is null)
        {
            Assert.Skip("An installed FFmpeg is required for native muxed capture.");
            return;
        }

        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var tap = new CaptureAudioTap();
        var owner = new EmulatorRuntimeSession("capture", architecture, builder.Build(architecture))
        {
            AudioCaptureTap = tap,
        };
        var sibling = new EmulatorRuntimeSession("sibling", architecture, builder.Build(architecture))
        {
            RunState = EmulatorRunState.Running,
            LimiterEnabled = false,
        };
        var target = Path.Combine(Path.GetTempPath(), $"vice-muxed-fault-{Guid.NewGuid():N}.mp4");
        var request = new StartCaptureRequest(owner.SessionId, CaptureKind.Video, target, "mp4");
        const string captureId = "video";
        var accept = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reported = new TaskCompletionSource<MuxedAudioFailureObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fault = unrelatedCancellation
            ? (Exception)new OperationCanceledException("unrelated accept cancellation", new CancellationToken(true))
            : new IOException("controlled native audio accept failure");
        var cleanupFault = failCancelCallback ? new InvalidOperationException("controlled audio cancellation callback failure") : null;
        Process? process = null;
        TcpListener? listener = null;
        SafeSocketHandle? listenerHandle = null;
        CancellationTokenRegistration cancellationRegistration = default;
        var logger = new RecordingLogger(onLog: call =>
        {
            if (!ReferenceEquals(call.Exception, fault))
                return;

            lock (owner.SyncRoot)
            {
                var registeredActive = owner.CaptureSessions[captureId].IsActive;
                var videoActive = owner.IsVideoCaptureActive;
                var tapAttached = tap.IsRecording;
                reported.TrySetResult(new MuxedAudioFailureObservation(
                    registeredActive, videoActive, tapAttached,
                    RecorderReleased: process is { HasExited: true } && listenerHandle is { IsClosed: true },
                    HealthySiblingAdvanced: false,
                    StoppedBeforeReport: !registeredActive && !videoActive && !tapAttached));
            }
        });
        var reporter = new AppExceptionBoundary(logger);
        var registry = new EmulatorRuntimeRegistry(reporter);
        registry.Add(owner);
        registry.Add(sibling);
        using var gate = EmulationGateStrategies.CreateGate(strategy);
        using var recorder = new FfmpegVideoRecorder(ffmpeg, FfmpegVideoFormats.Mp4, 64, 64, 50, target,
            includeAudio: true, sampleRate: 44100, channels: 1);
        try
        {
            recorder.StartForRegistration((audioListener, token) =>
            {
                listener = audioListener;
                listenerHandle = audioListener.Server.SafeHandle;
                if (cleanupFault is not null)
                    cancellationRegistration = token.Register(() => throw cleanupFault);
                return accept.Task;
            });
            var ownedProcess = Assert.IsType<Process>(typeof(FfmpegVideoRecorder)
                .GetField("_ffmpeg", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(recorder));
            process = Process.GetProcessById(ownedProcess.Id);

            var start = CaptureServiceHost.RegisterFfmpegVideo(owner, request, captureId, recorder, includeAudio: true, reporter);
            Assert.True(start.Capture?.IsActive);
            Assert.True(owner.IsVideoCaptureActive);
            Assert.True(tap.IsRecording);
            Assert.False(process.HasExited);
            Assert.True(listenerHandle is { IsClosed: false });
            owner.RecordVideoFrameIfActive(new byte[64 * 64 * 4], 64, 64);
            Assert.Equal(1, owner.VideoCaptureFrameCount);

            var siblingStart = sibling.Machine.Clock.TotalCycles;
            accept.SetException(fault);
            gate.Tick(registry, (session, cycles) =>
            {
                session.Machine.Clock.Step(cycles);
                return cycles;
            });
            var observation = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            AssertMuxedAudioFailure(observation with
            {
                HealthySiblingAdvanced = sibling.Machine.Clock.TotalCycles > siblingStart,
            }, fault, logger.Calls, cleanupFault);
            var service = new CaptureServiceHost(registry);
            var stopped = await service.StopCaptureAsync(new StopCaptureRequest(owner.SessionId, captureId),
                TestContext.Current.CancellationToken);
            Assert.False(stopped.Capture?.IsActive);
            Assert.Equal(cleanupFault is null ? 1 : 2, logger.Calls.Count);
        }
        finally
        {
            accept.TrySetCanceled(TestContext.Current.CancellationToken);
            owner.EndVideoCapture();
            cancellationRegistration.Dispose();
            listener?.Stop();
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
            process?.Dispose();
            if (File.Exists(target))
                File.Delete(target);
        }
    }
}
