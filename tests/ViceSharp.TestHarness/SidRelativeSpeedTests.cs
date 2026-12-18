namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// FR: FR-Audio-SID, TR: TR-SID-RESAMPLE-001. VICE ties sound to the limiter's
/// relative speed: sound_set_relative_speed (vice sound.c:1799-1817) tracks
/// vsync's speed percent and re-inits the SID, whose sample step becomes
/// clkstep = speed_percent/100 * cycles_per_sec / sample_rate (sound.c:1067,
/// engine rate = sample_rate*100/speed_percent, sound.c:1063-1064). The fixed
/// 44100 Hz device then drains those samples at wall rate, so audio
/// back-pressure paces emulation to the REQUESTED rate (pitch shifts with
/// speed, exactly like VICE fast-forward). The managed SID must scale its
/// tick:sample cadence the same way.
/// </summary>
public sealed class SidRelativeSpeedTests
{
    private sealed class CountingBackend : IAudioBackend
    {
        public long SubmittedSamples;

        public int QueuedSampleCount => 0;

        public int AvailableSampleCount => int.MaxValue;

        public void SubmitSamples(ReadOnlySpan<float> samples) => SubmittedSamples += samples.Length;

        public void Pause()
        {
        }

        public void Resume()
        {
        }

        public void Stop()
        {
        }
    }

    private static long SamplesPerEmulatedSecond(double relativeSpeedPercent)
    {
        var backend = new CountingBackend();
        var sid = new Sid6581(new BasicBus(), backend);
        sid.ConfigureAudioClock(985_248.0);
        sid.SetRelativeSpeed(relativeSpeedPercent);

        for (var i = 0; i < 985_248; i++)
            sid.Tick();

        return backend.SubmittedSamples;
    }

    /// <summary>
    /// FR: FR-Audio-SID, TR: TR-SID-RESAMPLE-001, TEST: TEST-AUDIO-SPEED-01.
    /// Use case: one emulated second at 100 percent produces the device rate
    /// in samples; at 200 percent half of it (device drains the same 44100
    /// per wall second, so emulation runs twice as fast); at 50 percent
    /// double. Acceptance: sample counts for one emulated PAL second land
    /// within one flush batch (256) of 44100, 22050, and 88200.
    /// </summary>
    [Fact]
    public void Sample_Cadence_Scales_With_Relative_Speed()
    {
        var at100 = SamplesPerEmulatedSecond(100);
        Assert.InRange(at100, 44100 - 256, 44100 + 1);

        var at200 = SamplesPerEmulatedSecond(200);
        Assert.InRange(at200, 22050 - 256, 22050 + 1);

        var at50 = SamplesPerEmulatedSecond(50);
        Assert.InRange(at50, 88200 - 256, 88200 + 1);
    }

    /// <summary>
    /// FR: FR-Audio-SID, TR: TR-AUDIO-SPEED-001, TEST: TEST-AUDIO-SPEED-02.
    /// Use case: sound_set_relative_speed treats non-positive/invalid values
    /// as no-ops host-side; the chip clamps to a sane band and reconfiguring
    /// the audio clock preserves the selected speed (VICE re-inits the SID
    /// with the current speed_percent, sound.c:1063).
    /// Acceptance: 0 and negative leave the previous factor; the factor
    /// survives ConfigureAudioClock.
    /// </summary>
    [Fact]
    public void Relative_Speed_Ignores_Garbage_And_Survives_Reconfigure()
    {
        var backend = new CountingBackend();
        var sid = new Sid6581(new BasicBus(), backend);
        sid.ConfigureAudioClock(985_248.0);

        sid.SetRelativeSpeed(200);
        sid.SetRelativeSpeed(0);
        sid.SetRelativeSpeed(-50);
        sid.ConfigureAudioClock(985_248.0);

        for (var i = 0; i < 985_248; i++)
            sid.Tick();

        Assert.InRange(backend.SubmittedSamples, 22050 - 256, 22050 + 1);
    }

    // Pinned VICE sound.c:1063-1064 truncates the engine rate first. reSID
    // sid.cc:619-620 then rounds the resulting PAL clock ratio in 16.16 format.
    private static readonly (double Limiter, int Step)[] LimitedCadence =
    [
        (200, 2928309), // 22,050 Hz
        (201, 2942991), // 21,940 Hz
        (250, 3660386), // 17,640 Hz
        (251, 3675179), // 17,569 Hz
        (100, 1464154), // 44,100 Hz after leaving fast-forward
    ];

    private static readonly (int Speed, int Period, int Taps, int Tables)[] LiveFirGeometry =
    [
        (100, 1464154, 1387, 16),
        (150, 2196232, 2079, 16),
        (251, 3675179, 3477, 8),
    ];

    /// <summary>
    /// TR-SID-RESAMPLE-001/ac-live-fir-uses-effective-sample-rate.
    /// Use case: Verify the independent comparisons for the fixed device rate and effective filter settings.
    /// Acceptance: Reject a wrong sample period, filter length, phase-table count, or output-device rate.
    /// </summary>
    /// <remarks>2026-12-15: Prove all fields discriminate before changing the live FIR configuration.</remarks>
    [Fact]
    public void Live_FIR_geometry_contract_rejects_each_wrong_field()
    {
        foreach (var (_, period, taps, tables) in LiveFirGeometry)
        {
            AssertLiveFir((period, taps, tables, 44100), (period, taps, tables));
            Assert.NotNull(Record.Exception(() => AssertLiveFir((period + 1, taps, tables, 44100), (period, taps, tables))));
            Assert.NotNull(Record.Exception(() => AssertLiveFir((period, taps - 2, tables, 44100), (period, taps, tables))));
            Assert.NotNull(Record.Exception(() => AssertLiveFir((period, taps, tables * 2, 44100), (period, taps, tables))));
            Assert.NotNull(Record.Exception(() => AssertLiveFir((period, taps, tables, 17569), (period, taps, tables))));
        }
    }

    /// <summary>
    /// TR-SID-RESAMPLE-001/ac-live-fir-uses-effective-sample-rate.
    /// Use case: Configure PAL live FIR from the speed-derived engine rate on both SID models.
    /// Acceptance: Each measured speed uses the pinned VICE sample period and FIR dimensions.
    /// Reconfiguring the audio clock preserves the selected speed, and the output device rate stays at 44.1 kHz.
    /// </summary>
    /// <remarks>2026-12-15: Bind the VICE observations to the production clock and speed entry points.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Live_FIR_geometry_uses_the_selected_engine_rate(bool mos8580)
    {
        var bus = new BasicBus();
        var backend = new CountingBackend();
        Sid6581 sid = mos8580 ? new Sid8580(bus, backend) : new Sid6581(bus, backend);
        sid.ConfigureAudioClock(985_248.0);
        foreach (var (speed, period, taps, tables) in LiveFirGeometry)
        {
            sid.SetRelativeSpeed(speed);
            AssertLiveFir(Observe(), (period, taps, tables));
            sid.ConfigureAudioClock(985_248.0);
            AssertLiveFir(Observe(), (period, taps, tables));
        }

        (int Period, int Taps, int Tables, int OutputRate) Observe() =>
            (sid.CyclesPerSampleSeam, sid.FirLengthSeam, sid.FirResolutionSeam, sid.SamplingRate);
    }

    /// <summary>2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-uses-effective-sample-rate: compare both sample rates' effects.</summary>
    private static void AssertLiveFir((int Period, int Taps, int Tables, int OutputRate) actual,
        (int Period, int Taps, int Tables) expected) =>
        Assert.Equal((expected.Period, expected.Taps, expected.Tables, 44100), actual);

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Observe the independent FIR geometry, sample history, phase and completed PCM.
    /// </summary>
    private sealed record SoundLineObservation(
        int Period, int Taps, int Tables, int RingIndex, int Offset, int Remaining, long Samples);

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Apply the pinned periods to a PAL line, resetting reSID when the old line closes.
    /// The five observations follow request, old line, retune, first new tick and unchanged line.
    /// </summary>
    private static SoundLineObservation[] ExpectedSoundLine(bool fast) => fast
        ?
        [
            new(2196232, 2079, 16, 21, 33544, 12, 0),
            new(2196232, 2079, 16, 62, 1552, 5, 0),
            new(3675179, 3477, 8, 0, 0, 0, 1),
            new(3675179, 3477, 8, 1, 5163, 55, 1),
            new(3675179, 3477, 8, 63, 10326, 49, 2),
        ]
        :
        [
            new(1464154, 1387, 16, 21, 22362, 1, 0),
            new(1464154, 1387, 16, 62, 1550, 5, 0),
            new(2196232, 2079, 16, 0, 0, 0, 2),
            new(2196232, 2079, 16, 1, 33544, 32, 2),
            new(2196232, 2079, 16, 63, 1552, 4, 3),
        ];

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-live-fir-retunes-at-line-close.
    /// Prove the assertion rejects early retune, a stale old clock, each retained
    /// phase or geometry field, discarded PCM, and a second reset.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Use case: Exercise retune timing and retained audio history with controlled observations.
    /// Acceptance: Reject early or repeated retunes, stale input clocks, lost PCM and altered FIR history.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Live_FIR_retune_contract_rejects_wrong_boundary_and_history(bool fast)
    {
        var script = ExpectedSoundLine(fast);
        AssertSoundLine(fast, script);
        var reset = script[2];
        var old = script[1];
        AssertRejects(0, reset);
        AssertRejects(2, reset with { Period = old.Period });
        AssertRejects(2, reset with { Taps = old.Taps });
        AssertRejects(2, reset with { Tables = reset.Tables * 2 });
        AssertRejects(2, reset with { RingIndex = old.RingIndex });
        AssertRejects(2, reset with { Offset = old.Offset });
        AssertRejects(2, reset with { Remaining = old.Remaining });
        AssertRejects(2, reset with { Samples = 0 });
        AssertRejects(3, reset);
        AssertRejects(4, reset);
        Assert.NotNull(Record.Exception(() => AssertSoundLine(fast, script[..^1])));

        void AssertRejects(int index, SoundLineObservation wrong)
        {
            var mutated = script.ToArray();
            mutated[index] = wrong;
            Assert.NotNull(Record.Exception(() => AssertSoundLine(fast, mutated)));
        }
    }

    /// <summary>
    /// 2026-12-15, TEST-AUDIO-SPEED-001/ac-live-fir-retunes-at-line-close.
    /// Bind the same observations to the production C64 board wiring with
    /// both PAL VIC-II/SID combinations and both clock phase orders.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Use case: Retune the production resampler at the C64 sound-line boundary on both PAL boards.
    /// Acceptance: Retune once after the completed line while preserving phase, geometry and queued PCM.
    /// </remarks>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void C64_live_FIR_retunes_after_the_completed_sound_line(bool c64c, bool sourceOrdered, bool fast)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var backend = new CountingBackend();
        Mos6569 vic = c64c ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        Sid6581 sid = c64c ? new Sid8580(bus, backend) : new Sid6581(bus, backend);
        var clock = new SystemClock();
        if (sourceOrdered)
            clock.ConfigureSourceOrderedBus(vic, () => vic.NativeBaLow);
        sid.SetRelativeSpeed(fast ? 150 : 100);
        sid.ConfigureAudioClock(clock.FrequencyHz);
        ArchitectureBuilder.ConnectC64SidSoundBoundary(vic, sid, clock);
        clock.Register(vic);
        clock.Register(sid);
        vic.RasterX = 0;

        Step(21);
        sid.SetRelativeSpeed(fast ? 251 : 150);
        SoundLineObservation request = Observe(flush: true);
        Step(41);
        var checkpoint = sid.CaptureExecutionState();
        SoundLineObservation beforeClose = Observe();
        Step(1);
        SoundLineObservation close = Observe(flush: true);
        Step(1);
        SoundLineObservation firstNewTick = Observe();
        sid.SetRelativeSpeed(fast ? 251 : 150);
        Step(62);
        SoundLineObservation unchanged = Observe(flush: true);

        AssertSoundLine(fast, [request, beforeClose, close, firstNewTick, unchanged]);

        sid.InjectExecutionState(checkpoint);
        vic.RasterX = Mos6569.PalCyclesPerLine - 1;
        Assert.Equal(beforeClose with { Samples = unchanged.Samples }, Observe());
        Step(1);
        Assert.Equal(close with { Samples = unchanged.Samples }, Observe(flush: true));

        void Step(int cycles)
        {
            for (var cycle = 0; cycle < cycles; cycle++)
                clock.Step();
        }

        SoundLineObservation Observe(bool flush = false)
        {
            if (flush)
                sid.FlushAudioBuffer();
            var state = sid.CaptureExecutionState();
            return new(sid.CyclesPerSampleSeam, sid.FirLengthSeam, sid.FirResolutionSeam,
                state.SampleIndex, state.LiveSampleOffset, state.LiveDeltaTRemaining, backend.SubmittedSamples);
        }
    }

    /// <summary>2026-12-15, TEST-AUDIO-SPEED-001/ac-live-fir-retunes-at-line-close: compare all observed states in order.</summary>
    private static void AssertSoundLine(bool fast, SoundLineObservation[] observations) =>
        Assert.Equal(ExpectedSoundLine(fast), observations);

    /// <summary>
    /// 2026-12-15, TR-AUDIO-SPEED-001 and TR-AUDIO-WARP-001 fast-forward-boundary.
    /// Use case: A scripted SID follows the selected limiter above the output ceiling.
    /// Acceptance: The correct cadence passes. The old clamp and each one-unit mismatch fail.
    /// </summary>
    [Fact]
    public void Fast_forward_cadence_assertions_reject_the_old_ceiling_and_wrong_rounding()
    {
        var scripted = LimitedCadence.ToDictionary(x => x.Limiter, x => x.Step);
        AssertLimitedCadence(rate => scripted[rate]);
        Assert.NotNull(Record.Exception(() => AssertLimitedCadence(rate => scripted[Math.Min(200, rate)])));

        foreach (var (wrongRate, _) in LimitedCadence)
            Assert.NotNull(Record.Exception(() => AssertLimitedCadence(rate => scripted[rate] + (rate == wrongRate ? 1 : 0))));
    }

    /// <summary>
    /// 2026-12-15, TR-AUDIO-SPEED-001 and TR-AUDIO-WARP-001 fast-forward-boundary.
    /// Use case: The live SID receives a speed change while the output may be suspended.
    /// Acceptance: Both SID models produce the pinned cadence at each limiter transition.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Limited_live_cadence_follows_VICE_above_the_output_ceiling(bool useMos8580)
    {
        var bus = new BasicBus();
        var backend = new CountingBackend();
        var sid = useMos8580 ? new Sid8580(bus, backend) : new Sid6581(bus, backend);
        sid.ConfigureAudioClock(985_248.0);
        AssertLimitedCadence(rate =>
        {
            sid.SetRelativeSpeed(rate);
            return sid.CyclesPerSampleSeam;
        });
    }

    /// <summary>Assert each independent reference step in limiter transition order.</summary>
    private static void AssertLimitedCadence(Func<double, int> readStep)
    {
        foreach (var (rate, step) in LimitedCadence)
            Assert.Equal(step, readStep(rate));
    }
}
