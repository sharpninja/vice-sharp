using System.Collections.Immutable;

namespace ViceSharp.Chips.Audio;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
/// Registers and digital execution fields accepted by the primary reSID snapshot writer.
/// 2026-11-28, ac-c64-native-resid-model-boundary. Keep the model from the simple module.
/// </summary>
internal sealed record SidNativeSnapshotState(ImmutableArray<byte> Registers,
    ImmutableArray<SidNativeSnapshotVoice> Voices, byte WritePipeline, byte WriteAddress, byte VoiceMask,
    SidSnapshotModel? Model = null);
