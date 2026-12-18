using System.Collections.Immutable;

namespace ViceSharp.Chips.Audio;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
/// The native waveform and envelope fields saved for one of three SID voices.
/// </summary>
internal readonly record struct SidNativeSnapshotVoice(
    uint Accumulator, uint Noise, uint NoiseReset, int FloatingTtl, ushort Rate, byte Exponential,
    ushort RatePeriod, byte ExponentialPeriod, ushort PulseOutput, byte Envelope,
    Sid6581.ReSidEnvelope.EnvStateE Phase, bool HoldZero, byte EnvelopePipeline, byte NoisePipeline);
