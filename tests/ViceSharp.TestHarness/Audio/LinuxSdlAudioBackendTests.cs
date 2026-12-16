namespace ViceSharp.TestHarness.Audio;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Audio;
using Xunit;
using Xunit.Sdk;

/// <summary>
/// FR-SID-013 / TR-PLAT-001 / TEST-SID-001 / TR-QA-TESTSILENCE-001:
/// Linux selection and PCM/backpressure/lifecycle behavior without opening any native audio device.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-SID-013, TEST-SID-001, TR-PLAT-001, TR-QA-TESTSILENCE-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-2, FR-SID-013/ac-3, FR-SID-013/ac-4, FR-SID-013/ac-5, TEST-SID-001/ac-2, TEST-SID-001/ac-linux-dummy-pacing. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class LinuxSdlAudioBackendTests
{
    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-2, FR-SID-013/ac-4, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void EnabledLinuxFactory_SelectsLinuxDevice_WithoutOpeningWindowsDevice()
    {
        var device = new FakeDevice();
        using var expected = LinuxSdlAudioBackend.TryCreate(() => device);
        int linuxCalls = 0;
        var actual = AudioBackendFactory.SelectBackend(true, false, true,
            () => throw new InvalidOperationException("Windows factory must not run on Linux."),
            () => { linuxCalls++; return expected; });
        Assert.Equal(1, linuxCalls);
        Assert.NotNull(actual);
        Assert.Same(expected, actual);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <param name="enabled">The existing enabled input to DisabledOrUnsupportedFactory_NeverOpensADevice; values, defaults and evaluation order are preserved.</param>
    /// <param name="windows">The existing windows input to DisabledOrUnsupportedFactory_NeverOpensADevice; values, defaults and evaluation order are preserved.</param>
    /// <param name="linux">The existing linux input to DisabledOrUnsupportedFactory_NeverOpensADevice; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-2, FR-SID-013/ac-4, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    public void DisabledOrUnsupportedFactory_NeverOpensADevice(bool enabled, bool windows, bool linux)
    {
        IAudioBackend? Unexpected() => throw new InvalidOperationException("No device may be opened.");
        Assert.Null(AudioBackendFactory.SelectBackend(enabled, windows, linux, Unexpected, Unexpected));
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <param name="throws">The existing throws input to InitializationFailure_ReturnsNullAndReleasesPartialDevice; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-5, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InitializationFailure_ReturnsNullAndReleasesPartialDevice(bool throws)
    {
        var device = new FakeDevice { OpenSucceeds = false, ThrowOnOpen = throws };
        Assert.Null(LinuxSdlAudioBackend.TryCreate(() => device));
        Assert.Equal(1, device.DisposeCount);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-2, FR-SID-013/ac-4, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void Submit_Uses44100MonoPcm16_AndAppliesMasterGainExactlyOnce()
    {
        var device = new FakeDevice();
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        Assert.Equal((44100, 1, 256), device.OpenFormat);
        float oldVolume = MasterAudioControl.Volume;
        bool oldMute = MasterAudioControl.Muted;
        try
        {
            MasterAudioControl.Volume = 0.5f;
            MasterAudioControl.Muted = false;
            backend.SubmitSamples([1f, -1f, 0.25f]);
            Assert.Equal(new byte[] { 0xFF, 0x3F, 0x01, 0xC0, 0xFF, 0x0F }, device.Writes.Single());
            Assert.False(device.Paused);
            MasterAudioControl.Muted = true;
            backend.SubmitSamples([1f, -1f]);
            Assert.All(device.Writes.Last(), value => Assert.Equal(0, value));
        }
        finally
        {
            MasterAudioControl.Volume = oldVolume;
            MasterAudioControl.Muted = oldMute;
        }
    }

    /// <summary>
    /// FR: FR-SID-013, TR: TR-PLAT-001, TEST: TEST-SID-001.
    /// Use case: Distinguish a successful dummy open from a device that can pace playback.
    /// Acceptance: A dummy sink stays available, reports no audio timing and discards
    /// fragments without filling a device queue. Positive playback keeps its bounded queue.
    /// 2026-11-23, pin the VICE dummy-driver timing and write behavior.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-4, TEST-SID-001/ac-linux-dummy-pacing. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void QueueDepthAndCapacity_FollowTheDeviceDrain()
    {
        // Pinned VICE's dummy device opens successfully, is_timing_source is false,
        // and dummy_write returns success without taking the submitted fragment.
        var reference = new SilentPlaybackObservation(Available: true, TimingSource: false, Queued: 0, Writes: 0);
        AssertSilentPlayback(reference);
        Assert.ThrowsAny<XunitException>(() => AssertSilentPlayback(reference with { Available = false }));
        Assert.ThrowsAny<XunitException>(() => AssertSilentPlayback(reference with { TimingSource = true }));
        Assert.ThrowsAny<XunitException>(() => AssertSilentPlayback(reference with { Writes = 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertSilentPlayback(reference with { Queued = 256 }));

        var device = new FakeDevice();
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        Assert.True(backend.IsTimingSource);
        backend.SubmitSamples(new float[256]);
        Assert.Equal(256, backend.QueuedSampleCount);
        Assert.Equal(LinuxSdlAudioBackend.QueueCapacitySamples - 256, backend.AvailableSampleCount);
        device.BufferedBytes = 128;
        Assert.Equal(64, backend.QueuedSampleCount);
        Assert.Equal(LinuxSdlAudioBackend.QueueCapacitySamples - 64, backend.AvailableSampleCount);

        var dummyDevice = new FakeDevice { DriverName = "dummy", BufferedBytes = LinuxSdlAudioBackend.QueueCapacitySamples * 2 };
        using var dummyBackend = LinuxSdlAudioBackend.TryCreate(() => dummyDevice);
        Assert.NotNull(dummyBackend);
        var tap = new CaptureAudioTap(dummyBackend);
        var sid = new Sid6581(new BasicBus(), tap);
        sid.ConfigureAudioClock(985_248);
        tap.SubmitSamples(new float[256]);
        var actual = new SilentPlaybackObservation(tap.IsAvailable, sid.IsAudioTimingSource,
            tap.QueuedSampleCount, dummyDevice.Writes.Count);
        AssertSilentPlayback(actual);
        Assert.Equal(int.MaxValue, tap.AvailableSampleCount);
        Assert.False(dummyDevice.QueueRead.IsSet);
    }

    private readonly record struct SilentPlaybackObservation(bool Available, bool TimingSource, int Queued, int Writes);

    private static void AssertSilentPlayback(SilentPlaybackObservation observation)
    {
        Assert.True(observation.Available);
        Assert.False(observation.TimingSource);
        Assert.Equal(0, observation.Queued);
        Assert.Equal(0, observation.Writes);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-2, FR-SID-013/ac-4, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task FullQueue_WaitsWithoutDroppingThenQueuesTheOriginalFragment()
    {
        var device = new FakeDevice { BufferedBytes = LinuxSdlAudioBackend.QueueCapacitySamples * 2 };
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        var submission = Task.Run(() => backend.SubmitSamples(new float[256]), TestContext.Current.CancellationToken);
        try
        {
            Assert.True(device.QueueRead.Wait(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
            Assert.False(submission.IsCompleted);
            Assert.Empty(device.Writes);
            device.BufferedBytes = 0;
            await submission.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.Single(device.Writes);
            Assert.Equal(512, device.Writes[0].Length);
        }
        finally { backend.Dispose(); }
    }

    /// <summary>Preserves the original LifecycleChange_ReleasesFullQueueWaitWithoutSubmittingStaleSamples test or fixture sequence.</summary>
    /// <param name="action">The original action test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-SID-013, TEST-SID-001, TR-PLAT-001, TR-QA-TESTSILENCE-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-3, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Theory]
    [InlineData("pause")]
    [InlineData("stop")]
    [InlineData("dispose")]
    public async Task LifecycleChange_ReleasesFullQueueWaitWithoutSubmittingStaleSamples(string action)
    {
        var device = new FakeDevice { BufferedBytes = LinuxSdlAudioBackend.QueueCapacitySamples * 2 };
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        var submission = Task.Run(() => backend.SubmitSamples(new float[256]), TestContext.Current.CancellationToken);
        try
        {
            Assert.True(device.QueueRead.Wait(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
            if (string.Equals(action, "pause", global::System.StringComparison.Ordinal)) { backend.Pause(); backend.Resume(); }
            else if (string.Equals(action, "stop", global::System.StringComparison.Ordinal)) backend.Stop();
            else backend.Dispose();
            await submission.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.Empty(device.Writes);
            if (!string.Equals(action, "dispose", global::System.StringComparison.Ordinal))
            {
                device.BufferedBytes = 0;
                backend.SubmitSamples([0.1f]);
                Assert.Single(device.Writes);
            }
        }
        finally { backend.Dispose(); }
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-3, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void PausePreservesQueue_StopClearsIt_AndDisposeClosesOnce()
    {
        var device = new FakeDevice();
        var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        using (backend)
        {
            backend.SubmitSamples(new float[64]);
            backend.Pause();
            Assert.True(device.Paused);
            Assert.Equal(64, backend.QueuedSampleCount);
            backend.SubmitSamples([0.5f]);
            Assert.Single(device.Writes);
            backend.Resume();
            Assert.False(device.Paused);
            backend.Stop();
            Assert.Equal(0, backend.QueuedSampleCount);
            Assert.True(device.Paused);
            backend.SubmitSamples([0.5f]);
            Assert.False(device.Paused);
        }
        backend.Dispose();
        Assert.Equal(1, device.DisposeCount);
        Assert.Equal(0, backend.QueuedSampleCount);
        Assert.Equal(int.MaxValue, backend.AvailableSampleCount);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <param name="throws">The existing throws input to DeviceWriteFailure_DisablesOutputAndReleasesDeviceWithoutThrowing; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-5, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeviceWriteFailure_DisablesOutputAndReleasesDeviceWithoutThrowing(bool throws)
    {
        var device = new FakeDevice { QueueSucceeds = false, ThrowOnQueue = throws };
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        backend.SubmitSamples([1f]);
        backend.SubmitSamples([1f]);
        backend.Pause(); backend.Resume(); backend.Stop();
        Assert.False(backend.IsAvailable);
        Assert.False(backend.IsTimingSource);
        Assert.Equal(1, device.DisposeCount);
        Assert.Equal(0, backend.QueuedSampleCount);
        Assert.Equal(int.MaxValue, backend.AvailableSampleCount);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-5, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task StalledDevice_BoundsTheWaitAndDisablesTheAudioTimingSource()
    {
        var device = new FakeDevice { BufferedBytes = LinuxSdlAudioBackend.QueueCapacitySamples * 2 };
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device, TimeSpan.FromMilliseconds(10));
        Assert.NotNull(backend);
        Assert.True(backend.IsAvailable);
        await Task.Run(() => backend.SubmitSamples(new float[256]), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
        Assert.False(backend.IsAvailable);
        Assert.Empty(device.Writes);
        Assert.Equal(1, device.DisposeCount);
    }

    /// <summary>Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise Linux output selection, headless opt-out, PCM format and gain, bounded FIFO/back-pressure, pause/stop/disposal and device-loss isolation using a fake SDL boundary. Current effective canonical context: FR-SID-013/ac-5, TEST-SID-001/ac-2. Scope: Fake-device regressions do not demonstrate installed-device playback or SID synthesis. The dummy-pacing criterion applies specifically to QueueDepthAndCapacity_FollowTheDeviceDrain and its companion retained tests. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void StoppedDeviceQuery_DisablesTimingBeforeQueueingMoreSamples()
    {
        var device = new FakeDevice();
        using var backend = LinuxSdlAudioBackend.TryCreate(() => device);
        Assert.NotNull(backend);
        device.DeviceStopped = true;
        backend.SubmitSamples([0.5f]);
        Assert.False(backend.IsAvailable);
        Assert.Empty(device.Writes);
        Assert.Equal(1, device.DisposeCount);
    }

    private sealed class FakeDevice : ILinuxAudioDevice
    {
        internal volatile int BufferedBytes;
        internal bool OpenSucceeds = true;
        internal bool ThrowOnOpen;
        internal bool QueueSucceeds = true;
        internal bool ThrowOnQueue;
        internal bool DeviceStopped;
        internal bool Paused = true;
        internal int DisposeCount;
        internal (int, int, int) OpenFormat;
        internal List<byte[]> Writes { get; } = [];
        internal ManualResetEventSlim QueueRead { get; } = new();
        public string DriverName { get; init; } = "pipewire";
        public bool Open(int sampleRate, int channels, int fragmentSamples)
        {
            OpenFormat = (sampleRate, channels, fragmentSamples);
            if (ThrowOnOpen) throw new InvalidOperationException("synthetic no-device failure");
            return OpenSucceeds;
        }
        public int QueuedBytes
        {
            get
            {
                QueueRead.Set();
                if (DeviceStopped) throw new InvalidOperationException("synthetic stopped device");
                return BufferedBytes;
            }
        }
        public bool Queue(ReadOnlySpan<byte> pcm)
        {
            if (ThrowOnQueue) throw new InvalidOperationException("synthetic write failure");
            if (!QueueSucceeds) return false;
            Writes.Add(pcm.ToArray());
            BufferedBytes += pcm.Length;
            return true;
        }
        public void SetPaused(bool paused) => Paused = paused;
        public void Clear() => BufferedBytes = 0;
        public void Dispose() => DisposeCount++;
    }
}
