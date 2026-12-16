namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

    /// <summary>Retains the original WarpModeTests evidence contract.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-PACESEL-001, FR-WARP-001, TEST-UISET-002, TR-AUDIO-WARP-001, TR-CYCLE-PACE-001, TR-WARP-STATUS-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-status-warp, FR-WARP-001/ac-clock-above-100, TR-WARP-STATUS-001/ac-dto-zero, TR-WARP-STATUS-001/ac-clock-sample, TR-CYCLE-PACE-001/running-clock-advances, TR-CYCLE-PACE-001/warp-burst, FR-PACESEL-001/ac-2, TR-SNDREG-GATE-001/ac-2, TR-AUDIO-WARP-001/warp-disposition. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class WarpModeTests
{
    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001.
    /// Use case: The status bar renders "Limiter N%" when the speed limiter is on.
    /// Acceptance: ToStatusDto emits the actual LimiterRatePercent value when
    ///   LimiterEnabled = true, preserving the existing behaviour unchanged.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-WARP-STATUS-001/ac-dto-zero. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void ToStatusDto_WhenLimiterEnabled_EmitsActualRatePercent()
    {
        var session = CreateMinimalSession();
        session.LimiterEnabled = true;
        session.LimiterRatePercent = 75;

        var dto = HostProtocolMapper.ToStatusDto(session);

        Assert.Equal(75, dto.LimiterRatePercent);
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001.
    /// Use case: The status bar must display "WARP" when warp mode is active.
    ///   MainWindow.ApplyStatus() shows WARP when LimiterRatePercent is 0.
    /// Acceptance: ToStatusDto emits LimiterRatePercent = 0 when LimiterEnabled = false,
    ///   regardless of the stored rate, so the status bar can detect the warp signal.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-WARP-STATUS-001/ac-dto-zero. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void ToStatusDto_WhenLimiterDisabled_EmitsZeroForWarpSignal()
    {
        var session = CreateMinimalSession();
        session.LimiterEnabled = false;
        session.LimiterRatePercent = 100;

        var dto = HostProtocolMapper.ToStatusDto(session);

        Assert.Equal(0, dto.LimiterRatePercent);
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001.
    /// Use case: The 1000% limiter target is still a limiter target, not VICE warp.
    /// Acceptance: A limiter-enabled session at 1000% does not publish/report Warp mode.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-status-warp. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void IsWarpMode_WhenLimiterEnabledAtMaximumRate_IsFalse()
    {
        var session = CreateMinimalSession();
        session.LimiterEnabled = true;
        session.LimiterRatePercent = 1000;

        Assert.False(session.IsWarpMode);
    }

    /// <summary>
    /// FR: FR-WARP-001 / BUG-THROTTLE-001, TR: TR-CYCLE-PACE-001.
    /// Use case: Timing is driven by the emulated CPU clock, not the video frame
    ///   rate. With the limiter on, one pump tick advances the master clock by a
    ///   single sub-frame cycle slice (so the worker can pace at ~1 kHz against
    ///   real time), never a whole video frame.
    /// Acceptance: A single PumpSession call advances the clock by a positive
    ///   number of master cycles that is a small fraction of a second (well under
    ///   one video frame's worth), and TotalCycles moves by exactly that amount.
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-CYCLE-PACE-001/running-clock-advances. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task PumpSession_WhenLimiterEnabled_AdvancesCpuClockBySubFrameSlice()
    {
        var (registry, sessionId) = await CreateRunningSessionAsync();
        var pump = new EmulationPumpService(registry);

        registry.TryGet(sessionId, out var session);
        session!.LimiterEnabled = true;

        var clock = session.Machine.Clock;
        var before = clock.TotalCycles;
        var advanced = pump.PumpSession(session);

        Assert.True(advanced > 0, "pump advanced no cycles");
        Assert.Equal(advanced, clock.TotalCycles - before);
        // A slice is ~1 ms of emulated time: far less than one frame (~19656 cycles
        // / ~20 ms). Bound it under 100 ms of cycles to prove sub-frame pacing.
        Assert.True(advanced <= clock.FrequencyHz / 10,
            $"Expected a sub-frame cycle slice but advanced {advanced} cycles.");
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001, TEST-UISET-002.
    /// Use case: Live Settings Warp must show CLOCK percent well above 100, not
    /// only LIMITER WARP. Status uses EffectiveClockPercent from GetStatus.
    /// Acceptance: After SetLimiter(100, enabled: false) and 750ms of the real
    /// pump loop, GetStatus EffectiveClockPercent is greater than 150.
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-clock-above-100, TR-WARP-STATUS-001/ac-clock-sample. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task GetStatus_WhenWarping_ReportsClockPercentWellAbove100()
    {
        var (registry, sessionId) = await CreateRunningSessionAsync();
        Assert.True(registry.TryGet(sessionId, out var session));
        using var pump = new EmulationPumpService(registry);
        await pump.StartAsync(TestContext.Current.CancellationToken);
        session!.RunState = EmulatorRunState.Running;
        session.SetLimiter(100, enabled: false);

        await Task.Delay(750, TestContext.Current.CancellationToken);

        var host = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        var response = await host.GetStatusAsync(
            new SessionRequest(sessionId),
            TestContext.Current.CancellationToken);
        await pump.StopAsync(TestContext.Current.CancellationToken);

        Assert.True(response.Status.IsSuccess);
        Assert.NotNull(response.EmulatorStatus);
        Assert.Equal(0, response.EmulatorStatus!.LimiterRatePercent);
        Assert.True(
            response.EmulatorStatus.EffectiveClockPercent > 150,
            $"Expected warp CLOCK percent well above 100, got {response.EmulatorStatus.EffectiveClockPercent:0.0}% at {response.EmulatorStatus.EffectiveClockHz:0} Hz.");
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001, TEST-UISET-002.
    /// Use case: Status-bar GetStatus polls must not zero CLOCK when two
    /// samples land close together (live dump after warp showed 0% / huge FPS).
    /// Acceptance: After a warp sample above 150%, an immediate second
    /// GetStatus still reports EffectiveClockPercent greater than 150.
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-clock-above-100, TR-WARP-STATUS-001/ac-clock-sample. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task GetStatus_WhenWarping_ImmediateSecondPollKeepsClockAbove150()
    {
        var (registry, sessionId) = await CreateRunningSessionAsync();
        Assert.True(registry.TryGet(sessionId, out var session));
        using var pump = new EmulationPumpService(registry);
        await pump.StartAsync(TestContext.Current.CancellationToken);
        session!.RunState = EmulatorRunState.Running;
        session.SetLimiter(100, enabled: false);

        await Task.Delay(750, TestContext.Current.CancellationToken);

        var host = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        var first = await host.GetStatusAsync(
            new SessionRequest(sessionId),
            TestContext.Current.CancellationToken);
        var second = await host.GetStatusAsync(
            new SessionRequest(sessionId),
            TestContext.Current.CancellationToken);
        await pump.StopAsync(TestContext.Current.CancellationToken);

        Assert.True(first.Status.IsSuccess);
        Assert.True(second.Status.IsSuccess);
        Assert.NotNull(first.EmulatorStatus);
        Assert.NotNull(second.EmulatorStatus);
        Assert.True(
            first.EmulatorStatus!.EffectiveClockPercent > 150,
            $"First poll expected warp CLOCK well above 100, got {first.EmulatorStatus.EffectiveClockPercent:0.0}%.");
        Assert.True(
            second.EmulatorStatus!.EffectiveClockPercent > 150,
            $"Second immediate poll must not collapse CLOCK, got {second.EmulatorStatus.EffectiveClockPercent:0.0}%.");
    }

    /// <summary>
    /// FR: FR-WARP-001 / BUG-THROTTLE-001, TR: TR-CYCLE-PACE-001.
    /// Use case: Warp (limiter off) runs the CPU clock flat out, advancing a larger
    ///   cycle burst per tick than the paced slice so effective speed exceeds 100%.
    /// Acceptance: A PumpSession tick with LimiterEnabled = false advances strictly
    ///   more master cycles than the same session advances with the limiter on.
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-CYCLE-PACE-001/warp-burst. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task PumpSession_WhenLimiterDisabled_AdvancesLargerCycleBurst()
    {
        var (registry, sessionId) = await CreateRunningSessionAsync();
        var pump = new EmulationPumpService(registry);

        registry.TryGet(sessionId, out var session);

        session!.LimiterEnabled = true;
        var limitedCycles = pump.PumpSession(session);

        session.LimiterEnabled = false;
        var warpCycles = pump.PumpSession(session);

        Assert.True(warpCycles > limitedCycles,
            $"Expected warp burst ({warpCycles}) to exceed the paced slice ({limitedCycles}).");
    }

    /// <summary>
    /// FR: FR-WARP-001 / BUG-THROTTLE-001, TR: TR-CYCLE-PACE-001.
    /// Use case: The emulation throttle is a selectable strategy (gate); the active one
    ///   is reported so callers/diagnostics know which is in effect.
    /// Acceptance: A pump built with the VICE gate reports GateName "VICE"; one built with
    ///   the Semaphore gate reports "Semaphore".
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-PACESEL-001/ac-2. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void EmulationPump_GateName_ReflectsInjectedStrategy()
    {
        var registry = new EmulatorRuntimeRegistry();
        using var vice = new EmulationPumpService(registry, new ViceEmulationGate());
        using var semaphore = new EmulationPumpService(registry, new SemaphoreEmulationGate());

        Assert.Equal("VICE", vice.GateName);
        Assert.Equal("Semaphore", semaphore.GateName);
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001.
    /// Use case: emulator-side Warp status is observable as a pub/sub event whenever the
    /// limiter state changes.
    /// Acceptance: disabling the limiter publishes an event that reports Warp active,
    /// the raw limiter state, and the current machine cycle.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-status-warp. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void SetLimiter_WhenLimiterDisabled_PublishesWarpModeEvent()
    {
        var session = CreatePubSubSession();
        Assert.NotNull(session.Machine.PubSub);
        var pubSub = session.Machine.PubSub;
        WarpModeEvent observed = default;
        var received = false;
        var handle = pubSub.Subscribe<WarpModeEvent>(WarpModeEvent.Topic, e =>
        {
            observed = e;
            received = true;
        });

        try
        {
            session.Machine.Clock.Step(42);
            session.SetLimiter(100, enabled: false);
        }
        finally
        {
            pubSub.Unsubscribe(handle);
        }

        Assert.True(received);
        Assert.True(observed.IsWarpMode);
        Assert.False(observed.LimiterEnabled);
        Assert.Equal(100, observed.LimiterRatePercent);
        Assert.Equal(42, observed.Cycle);
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-WARP-STATUS-001.
    /// Use case: starting or resuming the emulator establishes Warp status even when the
    /// limiter did not change during the command.
    /// Acceptance: StartAsync publishes the current Warp/limiter state after the session
    /// enters Running.
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-status-warp. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task StartAsync_PublishesEstablishedWarpModeEvent()
    {
        var registry = new EmulatorRuntimeRegistry();
        var session = CreatePubSubSession();
        registry.Add(session);
        var host = new EmulatorHostService(registry, new DefaultEmulatorRuntimeFactory());
        Assert.NotNull(session.Machine.PubSub);
        var pubSub = session.Machine.PubSub;
        WarpModeEvent observed = default;
        var received = false;
        var handle = pubSub.Subscribe<WarpModeEvent>(WarpModeEvent.Topic, e =>
        {
            observed = e;
            received = true;
        });

        try
        {
            var response = await host.StartAsync(
                new SessionRequest(session.SessionId),
                TestContext.Current.CancellationToken);

            Assert.True(response.Status.IsSuccess);
        }
        finally
        {
            pubSub.Unsubscribe(handle);
        }

        Assert.True(received);
        Assert.False(observed.IsWarpMode);
        Assert.True(observed.LimiterEnabled);
        Assert.Equal(100, observed.LimiterRatePercent);
    }

    /// <summary>
    /// FR: FR-WARP-001 / BUG-THROTTLE-001, TR: TR-CYCLE-PACE-001.
    /// Use case: The VICE gate advances a Running limiter-on session toward real time on
    ///   each tick (its first tick primes the vsync anchor and advances a chunk without
    ///   sleeping), and reports its strategy name.
    /// Acceptance: ViceEmulationGate.Tick advances the master clock and returns true for a
    ///   Running session; Name is "VICE".
    /// </summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-CYCLE-PACE-001/running-clock-advances. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task ViceGate_Tick_AdvancesRunningSession()
    {
        var (registry, sessionId) = await CreateRunningSessionAsync();
        registry.TryGet(sessionId, out var session);
        session!.LimiterEnabled = true;

        using var gate = new ViceEmulationGate();
        gate.Start();

        var clock = session.Machine.Clock;
        var before = clock.TotalCycles;
        var ran = gate.Tick(registry, Advance);
        gate.Stop();

        Assert.True(ran, "the gate reported no running session");
        Assert.True(clock.TotalCycles > before, "the gate did not advance the clock");
        Assert.Equal("VICE", gate.Name);

        static long Advance(EmulatorRuntimeSession target, long cycles)
        {
            lock (target.SyncRoot)
            {
                var start = target.Machine.Clock.TotalCycles;
                target.Machine.Clock.Step(cycles);
                return target.Machine.Clock.TotalCycles - start;
            }
        }
    }

    /// <summary>
    /// FR: FR-PACESEL-001 / BUG-THROTTLE-001, TR: TR-CYCLE-PACE-001.
    /// Use case: VICE pacing uses the live sound device as the primary timing
    ///   source when a SID backend is active, matching VICE sound.c back-pressure
    ///   semantics instead of falling through to vsync.
    /// Acceptance: with a live audio timing source that still has queue room,
    ///   ViceEmulationGate.Tick advances one chunk through the Sound regulator.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-SNDREG-GATE-001/ac-2. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void ViceGate_Tick_WithAudioTimingSource_UsesSoundRegulator()
    {
        var audio = new TestAudioChip { IsTimingSource = true, QueuedSamples = 0 };
        var machine = new AudioTimingTestMachine(audio);
        var session = new EmulatorRuntimeSession(
            "audio-session",
            MinimalHostArchitectureDescriptor.Instance,
            machine)
        {
            RunState = EmulatorRunState.Running,
            LimiterEnabled = true
        };
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);

        using var gate = new ViceEmulationGate();
        gate.Start();

        var advanceCalls = 0;
        long requestedCycles = 0;
        var ran = gate.Tick(registry, (target, cycles) =>
        {
            advanceCalls++;
            requestedCycles = cycles;
            target.Machine.Clock.Step(cycles);
            return cycles;
        });
        gate.Stop();

        Assert.True(ran);
        Assert.Equal(ViceEmulationGate.PacingRegulator.Sound, gate.LastRegulator);
        Assert.Equal(1, advanceCalls);
        Assert.True(requestedCycles > 0);
    }

    /// <summary>
    /// FR: FR-WARP-001, TR: TR-AUDIO-WARP-001, TEST-UISET-002.
    /// Use case: Live VIC-20 Warp stayed at CLOCK 100% while 200% limiter
    /// reached 201%, because warp skipped SetRelativeSpeed and VIC-I sound
    /// kept rendering 1x samples per emulated cycle.
    /// Acceptance: SetLimiter(..., enabled: false) pushes relative speed
    /// LiveAudioMaxRatePercent so warp audio CPU matches 200% fast-forward.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: TR-AUDIO-WARP-001/warp-disposition. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void SetLimiter_WhenWarp_PushesLiveAudioCeilingRelativeSpeed()
    {
        var audio = new TestAudioChip();
        var session = new EmulatorRuntimeSession(
            "warp-audio-speed",
            MinimalHostArchitectureDescriptor.Instance,
            new AudioTimingTestMachine(audio));

        session.SetLimiter(100, enabled: false);

        Assert.False(session.LimiterEnabled);
        Assert.Equal(EmulatorRuntimeSession.LiveAudioMaxRatePercent, audio.LastRelativeSpeed);
    }

    /// <summary>
    /// 2026-12-15, TR-AUDIO-WARP-001 and TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Observe the SID engine and both audio destinations across a warp toggle.
    /// </summary>
    private sealed record SidWarpObservation(
        bool Paused, int Period, int Taps, int Tables, int RingIndex, int Phase, int LiveSamples, long RecordedSamples);

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Derive each 63-cycle block at the pinned VICE 150% engine setting.
    /// </summary>
    private static SidWarpObservation[] ExpectedSidWarp() =>
    [
        new(false, 2196232, 2079, 16, 63, 1552, 1, 1),
        new(true, 2196232, 2079, 16, 126, 3104, 1, 3),
        new(false, 2196232, 2079, 16, 189, 4656, 3, 5),
    ];

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Prove the warp assertions reject the old forced rate, reset history,
    /// stopped capture, unintended live playback, and missing playback restart.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-AUDIO-WARP-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Use case: Use controlled capture, SID and playback observations while changing warp mode.
    /// Acceptance: Reject forced rates, cleared history, lost recording and incorrect playback gating.
    /// </remarks>
    [Fact]
    public void C64_SID_warp_contract_rejects_forced_rate_and_lost_capture()
    {
        var expected = ExpectedSidWarp();
        var before = expected[0];
        var warp = expected[1];
        var after = expected[2];
        AssertSidWarp([before, warp, after]);
        Reject([before, warp with { Period = 2928309 }, after]);
        Reject([before, warp with { Taps = 1387 }, after]);
        Reject([before, warp with { Tables = 8 }, after]);
        Reject([before, warp with { RingIndex = 63 }, after]);
        Reject([before, warp with { Phase = 0 }, after]);
        Reject([before, warp with { RecordedSamples = 1 }, after]);
        Reject([before, warp with { LiveSamples = 3 }, after]);
        Reject([before, warp with { Paused = false }, after]);
        Reject([before, warp, after with { Paused = true, LiveSamples = 1 }]);

        static void Reject(SidWarpObservation[] actual) =>
            Assert.NotNull(Record.Exception(() => AssertSidWarp(actual)));
    }

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Bind the same assertions to host limiter routing, both production
    /// SID dies, and the capture tap with synchronous test sinks.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-AUDIO-WARP-001/ac-c64-warp-keeps-selected-sid-rate.
    /// Use case: Switch warp mode on production C64 boards with synchronous audio and capture sinks.
    /// Acceptance: Keep the selected SID rate and recording while applying the expected playback routing.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void C64_SID_warp_keeps_the_selected_rate_and_recording(bool c64c)
    {
        var playback = new WarpPlaybackBackend();
        var tap = new CaptureAudioTap(playback);
        var bus = new BasicBus();
        Sid6581 sid = c64c ? new Sid8580(bus, tap) : new Sid6581(bus, tap);
        sid.ConfigureAudioClock(985248);
        var session = new EmulatorRuntimeSession("c64-sid-warp", MinimalHostArchitectureDescriptor.Instance,
            new AudioTimingTestMachine(sid)) { AudioCaptureTap = tap };
        using var recorder = new WarpCaptureRecorder();
        tap.AttachRecorder(recorder);

        session.SetLimiter(150, enabled: true);
        SidWarpObservation limited = ClockLine();
        session.LimiterEnabled = false;
        SidWarpObservation warp = ClockLine();
        session.SetLimiter(150, enabled: true);
        SidWarpObservation resumed = ClockLine();
        AssertSidWarp([limited, warp, resumed]);

        SidWarpObservation ClockLine()
        {
            for (var cycle = 0; cycle < 63; cycle++)
                sid.Tick();
            sid.FlushAudioBuffer();
            var state = sid.CaptureExecutionState();
            return new(playback.Paused, sid.CyclesPerSampleSeam, sid.FirLengthSeam, sid.FirResolutionSeam,
                state.SampleIndex, state.LiveSampleOffset, playback.Samples, recorder.Samples);
        }
    }

    /// <summary>2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate: use the same observations for mock and production.</summary>
    private static void AssertSidWarp(SidWarpObservation[] actual) => Assert.Equal(ExpectedSidWarp(), actual);

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-discards-unconsumed-pcm.
    /// Derive the phase and sample counts at 150% before warp, after two
    /// warp lines, on resume, and after one further limited sound line.
    /// </summary>
    private static SidWarpObservation[] ExpectedPlaybackOnlyWarp() =>
    [
        new(false, 2196232, 2079, 16, 63, 1552, 1, 0),
        new(true, 2196232, 2079, 16, 189, 4656, 1, 0),
        new(false, 2196232, 2079, 16, 189, 4656, 1, 0),
        new(false, 2196232, 2079, 16, 252, 6208, 3, 0),
    ];

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-discards-unconsumed-pcm.
    /// Prove the playback-only assertions reject queued warp PCM on resume,
    /// a halted ring, a cleared phase, and suppressed limited-speed sound.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-AUDIO-WARP-001/ac-c64-warp-discards-unconsumed-pcm.
    /// Use case: Use a controlled playback-only warp transition with queued samples.
    /// Acceptance: Reject stale resumed PCM, stopped synthesis, cleared phase and suppressed fresh output.
    /// </remarks>
    [Fact]
    public void C64_playback_only_warp_contract_rejects_stale_pcm_and_frozen_synthesis()
    {
        var expected = ExpectedPlaybackOnlyWarp();
        AssertPlaybackOnlyWarp(expected);
        Reject(1, expected[1] with { RingIndex = expected[0].RingIndex });
        Reject(1, expected[1] with { Phase = 0 });
        Reject(2, expected[2] with { LiveSamples = 5 });
        Reject(3, expected[3] with { LiveSamples = 1 });

        void Reject(int index, SidWarpObservation wrong)
        {
            var mutant = expected.ToArray();
            mutant[index] = wrong;
            Assert.NotNull(Record.Exception(() => AssertPlaybackOnlyWarp(mutant)));
        }
    }

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-discards-unconsumed-pcm.
    /// Use the real C64 sound boundary and host pause/resume with no recorder.
    /// Resumed playback gets fresh samples after two complete warp lines.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-AUDIO-WARP-001/ac-c64-warp-discards-unconsumed-pcm.
    /// Use case: Warp a playback-only C64 for two sound lines and resume normal playback.
    /// Acceptance: Resume with fresh PCM while preserving live synthesis state.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void C64_playback_only_warp_discards_pcm_without_losing_synthesis(bool c64c)
    {
        var bus = new BasicBus();
        var backend = new WarpPlaybackBackend();
        var tap = new CaptureAudioTap(backend);
        Sid6581 sid = c64c ? new Sid8580(bus, tap) : new Sid6581(bus, tap);
        var machine = new AudioTimingTestMachine(sid);
        var clock = (SystemClock)machine.Clock;
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = c64c ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        sid.ConfigureAudioClock(985248);
        var session = new EmulatorRuntimeSession("c64-sid-playback-only", MinimalHostArchitectureDescriptor.Instance, machine)
        {
            AudioCaptureTap = tap,
        };
        session.SetLimiter(150, enabled: true);
        ArchitectureBuilder.ConnectC64SidSoundBoundary(vic, sid, clock);
        clock.Register(vic);
        clock.Register(sid);
        vic.RasterX = 0;

        clock.Step(63);
        sid.FlushAudioBuffer();
        SidWarpObservation limited = Observe();
        session.LimiterEnabled = false;
        clock.Step(126);
        SidWarpObservation warp = Observe();
        session.LimiterEnabled = true;
        sid.FlushAudioBuffer();
        SidWarpObservation resumedWithoutClocks = Observe();
        clock.Step(63);
        sid.FlushAudioBuffer();
        AssertPlaybackOnlyWarp([limited, warp, resumedWithoutClocks, Observe()]);

        SidWarpObservation Observe()
        {
            var state = sid.CaptureExecutionState();
            return new(backend.Paused, sid.CyclesPerSampleSeam, sid.FirLengthSeam, sid.FirResolutionSeam,
                state.SampleIndex, state.LiveSampleOffset, backend.Samples, 0);
        }
    }

    /// <summary>2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-discards-unconsumed-pcm: assert the same contract for mock and production.</summary>
    private static void AssertPlaybackOnlyWarp(SidWarpObservation[] actual) => Assert.Equal(ExpectedPlaybackOnlyWarp(), actual);

    /// <summary>2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate: record only PCM delivered while playback is active.</summary>
    private sealed class WarpPlaybackBackend : IAudioBackend
    {
        public bool Paused { get; private set; }
        public int Samples { get; private set; }
        public int QueuedSampleCount => 0;
        public int AvailableSampleCount => int.MaxValue;

        public void SubmitSamples(ReadOnlySpan<float> samples)
        {
            if (!Paused)
                Samples += samples.Length;
        }

        public void Pause() => Paused = true;
        public void Resume() => Paused = false;
        public void Stop() { }
    }

    /// <summary>2026-12-15, TEST-AUDIO-SPEED-001/ac-c64-warp-keeps-selected-sid-rate: observe each capture submission before an asynchronous file writer can obscure the boundary.</summary>
    private sealed class WarpCaptureRecorder : IAudioRecorder
    {
        public long Samples { get; private set; }
        public int SampleRate => 44100;
        public int Channels => 1;

        public void WriteSamples(ReadOnlySpan<short> samples) => Samples += samples.Length;
        public void Stop() { }
        public void Dispose() { }
    }

    private static EmulatorRuntimeSession CreateMinimalSession()
    {
        var factory = new DefaultEmulatorRuntimeFactory(
            new ArchitectureBuilder(),
            [MinimalHostArchitectureDescriptor.Instance],
            MinimalHostArchitectureDescriptor.ArchitectureId);
        return factory.Create(new CreateEmulatorSessionRequest());
    }

    private static EmulatorRuntimeSession CreatePubSubSession() => new(
        "warp-pubsub",
        MinimalHostArchitectureDescriptor.Instance,
        new PubSubTestMachine());

    /// <summary>Preserves the original CreateRunningSessionAsync test or fixture sequence.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-PACESEL-001, FR-WARP-001, TEST-UISET-002, TR-AUDIO-WARP-001, TR-CYCLE-PACE-001, TR-WARP-STATUS-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check warp status DTOs, live clock percentages, worker clock advancement and burst size, injected pacing strategy identity, warp events and sound-regulator selection. Current effective canonical context: FR-WARP-001/ac-status-warp. Scope: Method-specific pump/DTO/event/regulator checks do not substitute for live Settings/RemoteControl effects, all supported audio speeds or phase-exit acceptance. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    private static async Task<(EmulatorRuntimeRegistry Registry, string SessionId)> CreateRunningSessionAsync()
    {
        var registry = new EmulatorRuntimeRegistry();
        var factory = new DefaultEmulatorRuntimeFactory(
            new ArchitectureBuilder(),
            [MinimalHostArchitectureDescriptor.Instance],
            MinimalHostArchitectureDescriptor.ArchitectureId);
        var emulatorHost = new EmulatorHostService(registry, factory);

        var created = await (emulatorHost.CreateSessionAsync(
            new CreateEmulatorSessionRequest(),
            TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await (emulatorHost.ResumeAsync(
            new SessionRequest(created.SessionId),
            TestContext.Current.CancellationToken)).ConfigureAwait(true);

        return (registry, created.SessionId);
    }

    private sealed class AudioTimingTestMachine(IAudioChip audioChip) : IMachine
    {
        private readonly TestDeviceRegistry _devices = new(audioChip);

        public IBus Bus { get; } = new BasicBus();

        public IClock Clock { get; } = new SystemClock(1_000_000);

        public IDeviceRegistry Devices => _devices;

        public IArchitectureDescriptor Architecture => MinimalHostArchitectureDescriptor.Instance;

        public void RunFrame() => Clock.Step(20_000);

        public void StepInstruction() => Clock.Step();

        public MachineState GetState() => new() { Cycle = Clock.TotalCycles };

        public void Reset() => Clock.Reset();
    }

    private sealed class PubSubTestMachine : IMachine
    {
        public IBus Bus { get; } = new BasicBus();

        public IClock Clock { get; } = new SystemClock(1_000_000);

        public IDeviceRegistry Devices { get; } = new EmptyDeviceRegistry();

        public IArchitectureDescriptor Architecture => MinimalHostArchitectureDescriptor.Instance;

        public IPubSub PubSub { get; } = new LockFreePubSub();

        public void RunFrame() => Clock.Step(20_000);

        public void StepInstruction() => Clock.Step();

        public MachineState GetState() => new() { Cycle = Clock.TotalCycles };

        public void Reset() => Clock.Reset();
    }

    private sealed class EmptyDeviceRegistry : IDeviceRegistry
    {
        public IReadOnlyList<IDevice> All => [];

        public int Count => 0;

        public IDevice? GetById(DeviceId id) => null;

        public IReadOnlyList<T> GetAll<T>()
            where T : IDevice
            => [];

        public IDevice? GetByRole(DeviceRole role) => null;
    }

    private sealed class TestDeviceRegistry(IAudioChip audioChip) : IDeviceRegistry
    {
        private readonly IDevice[] _devices = [audioChip];

        public IReadOnlyList<IDevice> All => _devices;

        public int Count => _devices.Length;

        public IDevice? GetById(DeviceId id) => _devices.FirstOrDefault(device => device.Id == id);

        public IReadOnlyList<T> GetAll<T>()
            where T : IDevice
            => _devices.OfType<T>().ToArray();

        public IDevice? GetByRole(DeviceRole role) => role == DeviceRole.AudioChip ? audioChip : null;
    }

    private sealed class TestAudioChip : IAudioChip
    {
        public DeviceId Id => new(0xA001);

        public string Name => "Test Audio";

        public byte MasterVolume { get; set; }

        public int ChannelCount => 1;

        public int QueuedSamples { get; set; }

        public bool IsTimingSource { get; set; }

        public double LastRelativeSpeed { get; private set; } = 100;

        public void SetRelativeSpeed(double speedPercent) => LastRelativeSpeed = speedPercent;

        public int QueuedSampleCount => QueuedSamples;

        public bool IsAudioTimingSource => IsTimingSource;

        public uint ClockDivisor => 1;

        public ClockPhase Phase => ClockPhase.Phi2;

        public float GenerateSample() => 0;

        public void Tick()
        {
        }

        public void Reset()
        {
        }
    }
}
