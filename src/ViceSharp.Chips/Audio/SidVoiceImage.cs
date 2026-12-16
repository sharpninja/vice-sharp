using System.Collections.Immutable;
namespace ViceSharp.Chips.Audio;

/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001: retain the SID replay value image in its own named source file.</remarks>
/// <summary>One SID voice, including the reSID envelope struct.</summary>
internal struct SidVoiceImage
{
    public uint Accumulator;
    public ushort Osc3;
    public ushort WaveformOutput;
    public ushort Frequency;
    public ushort PulseWidth;
    public byte Control;
    public ushort PulseLevel;
    public ushort TriSawPipeline;
    public int FloatingOutputTtl;
    public uint ShiftRegister;
    public uint ShiftRegisterReset;
    public uint ShiftPipeline;
    public byte Envelope;
    public byte State;
    public Sid6581.ReSidEnvelope Env;
}
