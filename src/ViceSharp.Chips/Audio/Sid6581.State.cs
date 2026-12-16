using System.Buffers.Binary;
using ViceSharp.Abstractions;

namespace ViceSharp.Chips.Audio;

/// <summary>
/// FR-TICKHIST-CHIP-SID: SID full-state capture for the time-travel debugger. Serializes the
/// 32-byte register file plus the per-voice internal state not visible in registers (the
/// 24-bit phase accumulator, the current envelope level, and the ADSR phase).
/// </summary>
public partial class Sid6581 : IStatefulDevice
{
    private bool _savedEnvelopeProjection;

    /// <summary>
    /// 2026-12-16, FR-SNP-003 and TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
    /// Lazily retain the single-cycle debugger projection before a write or batched clock changes the envelope.
    /// </summary>
    private void PreserveEnvelopeProjection()
    {
        if (_savedEnvelopeProjection)
            return;

        for (int i = 0; i < SidVoiceCount; i++)
        {
            ref var voice = ref _voices[i];
            (voice.Envelope, voice.State) = ReadEnvelopeProjection(in voice);
        }
        _savedEnvelopeProjection = true;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state. Project the debugger's envelope phase.
    /// 2026-12-16, FR-SNP-003. Preserve injected or retained projections until the next single-cycle envelope pass.
    /// </summary>
    private (byte Level, EnvelopeState Phase) ReadEnvelopeProjection(in Voice voice)
    {
        if (_savedEnvelopeProjection)
            return (voice.Envelope, voice.State);

        var phase = voice.Env.State switch
        {
            ReSidEnvelope.EnvStateE.Attack => EnvelopeState.Attack,
            ReSidEnvelope.EnvStateE.DecaySustain => EnvelopeState.Decay,
            ReSidEnvelope.EnvStateE.Release => EnvelopeState.Release,
            _ => EnvelopeState.Idle,
        };
        return (voice.Env.EnvelopeCounter, phase);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64c-ready-sid-bus-restore.
    /// Restore the saved bus value and remaining decay without issuing a SID read or write.
    /// </summary>
    internal void InjectDataBus(byte value, int remainingCycles)
    {
        _busValue = value;
        _busValueTtl = remainingCycles;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
    /// Apply the reSID write_state order after board reset. Register writes initialize
    /// the gate and waveform latches, then the snapshot replaces the saved execution fields.
    /// 2026-12-16, FR-SNP-003. The imported envelope supplies the new debugger projection.
    /// </summary>
    internal void InjectNativeSnapshot(SidNativeSnapshotState state)
    {
        state.Registers.AsSpan().CopyTo(_registers);
        for (int register = 0; register < state.Registers.Length; register++)
            CommitWrite(register, state.Registers[register]);

        _writePipeline = state.WritePipeline;
        _writeAddress = state.WriteAddress;
        _voiceMask = state.VoiceMask;
        SetSumMix_6581();
        for (int i = 0; i < SidVoiceCount; i++)
        {
            ref var voice = ref _voices[i];
            var saved = state.Voices[i];
            voice.WaveformAccumulator = saved.Accumulator;
            voice.ShiftRegister = saved.Noise;
            voice.ShiftRegisterReset = saved.NoiseReset;
            voice.FloatingOutputTtl = saved.FloatingTtl;
            voice.ShiftPipeline = saved.NoisePipeline;
            voice.PulseLevel = saved.PulseOutput;
            voice.Env.RateCounter = saved.Rate;
            voice.Env.ExponentialCounter = saved.Exponential;
            // resid_state_write uses these defaults when legacy snapshots store zero periods.
            voice.Env.RatePeriod = saved.RatePeriod == 0 ? 9 : saved.RatePeriod;
            voice.Env.ExponentialCounterPeriod = saved.ExponentialPeriod == 0 ? (byte)1 : saved.ExponentialPeriod;
            voice.Env.EnvelopeCounter = saved.Envelope;
            voice.Env.State = saved.Phase;
            voice.Env.HoldZero = saved.HoldZero;
            voice.Env.EnvelopePipeline = saved.EnvelopePipeline;
        }
        _savedEnvelopeProjection = false;
    }

    private const int SidRegisterBytes = 0x20;
    private const int SidPerVoiceBytes = 6;   // accumulator(4) + envelope(1) + adsr-state(1)
    private const int SidVoiceCount = 3;

    public string StateName => "SID";

    public int StateSize => SidRegisterBytes + SidVoiceCount * SidPerVoiceBytes;

    /// <summary>2026-12-16, FR-SNP-003. Capture registers, accumulators, and the last visible envelope level and phase.</summary>
    /// <param name="destination">Buffer with space for <see cref="StateSize"/> bytes.</param>
    public void CaptureState(Span<byte> destination)
    {
        _registers.AsSpan(0, SidRegisterBytes).CopyTo(destination);

        var offset = SidRegisterBytes;
        for (var v = 0; v < SidVoiceCount; v++)
        {
            ref var voice = ref _voices[v];
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset, 4), voice.WaveformAccumulator); offset += 4;
            var (level, phase) = ReadEnvelopeProjection(in voice);
            destination[offset++] = level;
            destination[offset++] = (byte)phase;
        }
    }

    public IReadOnlyList<ChipStateField> DecodeState(ReadOnlySpan<byte> state)
    {
        var fields = new List<ChipStateField>(16)
        {
            new("VOL/FILT $D418", state[0x18]),
            new("FILT-LO $D415", state[0x15]),
            new("FILT-HI $D416", state[0x16]),
            new("RES/ROUTE $D417", state[0x17]),
        };

        var offset = SidRegisterBytes;
        for (var v = 0; v < SidVoiceCount; v++)
        {
            var accumulator = (int)(BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(offset, 4)) & 0xFFFFFF); offset += 4;
            var envelope = state[offset++];
            var adsr = state[offset++];
            fields.Add(new($"V{v + 1} ACC", accumulator, 2));
            fields.Add(new($"V{v + 1} ENV", envelope));
            fields.Add(new($"V{v + 1} ADSR", adsr));
        }

        return fields;
    }

    /// <summary>
    /// FR-SNP-003. Copies oscillator, noise, envelope, and filter execution
    /// state. Register peeks do not include those fields. VICE
    /// <c>SID::State</c> carries the same voice fields (resid/sid.cc).
    /// </summary>
    /// <returns>The execution state <see cref="InjectExecutionState"/> restores.</returns>
    internal SidExecutionState CaptureExecutionState()
    {
        var state = new SidExecutionState();
        for (var i = 0; i < 3; i++)
        {
            ref var voice = ref _voices[i];
            var (level, phase) = ReadEnvelopeProjection(in voice);
            state.Voices[i] = new SidVoiceImage
            {
                Accumulator = voice.WaveformAccumulator,
                Osc3 = voice.Osc3,
                WaveformOutput = voice.WaveformOutput,
                Frequency = voice.Frequency,
                PulseWidth = voice.PulseWidth,
                Control = voice.Control,
                PulseLevel = voice.PulseLevel,
                TriSawPipeline = voice.TriSawPipeline,
                FloatingOutputTtl = voice.FloatingOutputTtl,
                ShiftRegister = voice.ShiftRegister,
                ShiftRegisterReset = voice.ShiftRegisterReset,
                ShiftPipeline = voice.ShiftPipeline,
                Envelope = level,
                State = (byte)phase,
                Env = voice.Env
            };
        }

        state.Vhp = _vhp;
        state.Vbp = _vbp;
        state.Vlp = _vlp;
        state.VbpX = _vbpX;
        state.VbpVc = _vbpVc;
        state.VlpX = _vlpX;
        state.VlpVc = _vlpVc;
        state.ExtFiltVlp = _extFiltVlp;
        state.ExtFiltVhp = _extFiltVhp;
        state.ExtFilterOutput = _cycleExtFilterOutput;
        state.FilterOutput = _cycleFilterOutput;
        state.VoiceOutput0 = _cycleVoiceOutput0;
        state.VoiceOutput1 = _cycleVoiceOutput1;
        state.VoiceOutput2 = _cycleVoiceOutput2;
        state.BusValue = _busValue;
        state.BusValueTtl = _busValueTtl;
        state.VoiceMask = _voiceMask;
        state.WritePipeline = _writePipeline;
        state.WriteAddress = _writeAddress;
        state.MsbRising0 = _msbRising0;
        state.MsbRising1 = _msbRising1;
        state.MsbRising2 = _msbRising2;
        state.FilterLo = _registers[0x15];
        state.FilterHi = _registers[0x16];
        state.Resonance = _registers[0x17];
        state.ModeVol = _registers[0x18];
        CaptureSidSamplingExecutionState(state);
        return state;
    }

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Store the filter speed with the checkpoint's ring and phase.
    /// </summary>
    private void CaptureSidSamplingExecutionState(SidExecutionState state)
    {
        if (_ring is not null)
        {
            state.Ring = _ring.ToArray();
            state.SampleIndex = _sampleIndex;
            state.LiveSampleOffset = _liveSampleOffset;
            state.LiveDeltaTRemaining = _liveDeltaTRemaining;
            if (_liveAudioArmed)
                state.AppliedLiveSpeedPercent = _appliedLiveRelativeSpeedPercent;
        }
    }

    /// <summary>
    /// FR-SNP-003. Writes execution state back without the control-register
    /// side effects that would restart the envelope from power-up.
    /// </summary>
    /// <param name="state">State previously returned by <see cref="CaptureExecutionState"/>.</param>
    internal void InjectExecutionState(SidExecutionState state)
    {
        InjectSidVoiceExecutionState(state);
        InjectSidFilterExecutionState(state);
        InjectSidSamplingExecutionState(state);
    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001. Restore voice and filter execution state in order.
    /// 2026-12-16, FR-SNP-003. Retain legacy saved envelope projections until the next single-cycle clock.
    /// </summary>
    private void InjectSidVoiceExecutionState(SidExecutionState state)
    {
        for (var i = 0; i < 3; i++)
        {
            ref var voice = ref _voices[i];
            var image = state.Voices[i];
            voice.WaveformAccumulator = image.Accumulator & 0x00FFFFFFu;
            voice.Osc3 = image.Osc3;
            voice.WaveformOutput = image.WaveformOutput;
            voice.Frequency = image.Frequency;
            voice.PulseWidth = image.PulseWidth;
            voice.Control = image.Control;
            voice.Gate = (image.Control & 0x01) != 0;
            voice.PulseLevel = image.PulseLevel;
            voice.TriSawPipeline = image.TriSawPipeline;
            voice.FloatingOutputTtl = image.FloatingOutputTtl;
            voice.ShiftRegister = image.ShiftRegister;
            voice.ShiftRegisterReset = image.ShiftRegisterReset;
            voice.ShiftPipeline = image.ShiftPipeline;
            voice.Envelope = image.Envelope;
            voice.State = (EnvelopeState)image.State;
            voice.Env = image.Env;
        }
        _savedEnvelopeProjection = true;

        _vhp = state.Vhp;
        _vbp = state.Vbp;
        _vlp = state.Vlp;
        _vbpX = state.VbpX;
        _vbpVc = state.VbpVc;
        _vlpX = state.VlpX;
        _vlpVc = state.VlpVc;
        _extFiltVlp = state.ExtFiltVlp;
        _extFiltVhp = state.ExtFiltVhp;
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: preserve the next ordered InjectExecutionState operations without changing their observations.</summary>
    private void InjectSidFilterExecutionState(SidExecutionState state)
    {
        _cycleExtFilterOutput = state.ExtFilterOutput;
        _cycleFilterOutput = state.FilterOutput;
        _cycleVoiceOutput0 = state.VoiceOutput0;
        _cycleVoiceOutput1 = state.VoiceOutput1;
        _cycleVoiceOutput2 = state.VoiceOutput2;
        InjectDataBus(state.BusValue, state.BusValueTtl);
        _voiceMask = state.VoiceMask;
        // After the IO-window writes. Those writes re-arm the 8580 Fast
        // pipeline with the last $D000 byte. VICE restores write_pipeline
        // and write_address after the register file (resid/sid.cc).
        _writePipeline = state.WritePipeline;
        _writeAddress = state.WriteAddress;
        _msbRising0 = state.MsbRising0;
        _msbRising1 = state.MsbRising1;
        _msbRising2 = state.MsbRising2;
        // VICE SID::State includes the filter and volume registers. The
        // banked-out $D000 window does not write them back.
        _registers[0x15] = state.FilterLo;
        _registers[0x16] = state.FilterHi;
        _registers[0x17] = state.Resonance;
        _registers[0x18] = state.ModeVol;
        _filterCutoff = (_filterCutoff & 0x07F8) | (state.FilterLo & 0x07);
        _filterCutoff = (_filterCutoff & 0x0007) | ((state.FilterHi & 0xFF) << 3);
        _filterResonance = (byte)((state.Resonance >> 4) & 0x0F);
        _filterControl = (byte)((state.Resonance & 0x0F) | (state.ModeVol & 0xF0));
        _volume = (byte)(state.ModeVol & 0x0F);
        LiveResonanceGain = IsMos8580FilterSeam
            ? Resid8580ResonanceGain(_filterResonance)
            : Resid6581ResonanceGain(_filterResonance);
        SetW0();
        SetSumMix_6581();
    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001: preserve the ordered sampling state restore.
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close:
    /// restore the captured engine before injecting the ring and its sample phase.
    /// </summary>
    private void InjectSidSamplingExecutionState(SidExecutionState state)
    {
        if (state.Ring is not null && _ring is not null && state.Ring.Length == _ring.Length)
        {
            if (_liveAudioArmed && state.AppliedLiveSpeedPercent is double appliedSpeed &&
                appliedSpeed != _appliedLiveRelativeSpeedPercent)
            {
                ConfigureLiveResampler(appliedSpeed);
                if (appliedSpeed != RequestedLiveSpeedPercent)
                    Volatile.Write(ref _liveSpeedChanged, 1);
            }

            state.Ring.AsSpan().CopyTo(_ring);
            _sampleIndex = state.SampleIndex;
            _liveSampleOffset = state.LiveSampleOffset;
            _liveDeltaTRemaining = state.LiveDeltaTRemaining;
        }
    }
}
