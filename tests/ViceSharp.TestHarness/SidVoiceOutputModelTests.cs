using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, FR-SID-014/ac-01 and ac-02, TEST-SID-001/ac-1. Verify the
/// signed voice values sent to the filter using independent pinned reSID
/// DAC projections from dac.cc, voice.cc, and voice.h.
/// </summary>
public sealed class SidVoiceOutputModelTests
{
    private static readonly (int, int, int) Mos6581 = (-107260, 38250, 207935);
    private static readonly (int, int, int) Mos8580 = (-321792, -379476, 100224);

    /// <summary>Reject the wrong die, a voice swap, and truncation before binding.</summary>
    /// <remarks>
    /// 2026-12-16, FR-SID-014/ac-01 and ac-02.
    /// Use case: Compare scripted signed voice output with independent pinned DAC endpoints.
    /// Acceptance: Reject use of the wrong die table, swapped voices and truncated output.
    /// </remarks>
    [Fact]
    public void Voice_assertions_reject_wrong_die_order_and_scaling()
    {
        Check(Mos6581, (-107260, 38250, 207935));
        Check(Mos8580, (-321792, -379476, 100224));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(Mos6581, Mos8580));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(Mos8580, (-321792, 100224, -379476)));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(Mos6581, (-107260 >> 8, 38250 >> 8, 207935 >> 8)));
    }

    /// <summary>Bind three different waveform and envelope values through each die's real clock.</summary>
    /// <remarks>
    /// 2026-12-16, FR-SID-014/ac-01 and ac-02.
    /// Use case: Clock three different voice values for both SID dies.
    /// Acceptance: Match each signed voice output to its pinned model-specific DAC value.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void All_three_voice_outputs_use_the_selected_die(bool mos8580)
    {
        var bus = new BasicBus();
        Sid6581 sid = mos8580 ? new Sid8580(bus) : new Sid6581(bus);
        var image = sid.CaptureExecutionState();
        SetSaw(ref image.Voices[0], 0x000000, 0x80);
        SetSaw(ref image.Voices[1], 0x400000, 0xFF);
        SetSaw(ref image.Voices[2], 0xFFF000, 0x40);
        sid.InjectExecutionState(image);

        sid.Tick();

        Check(mos8580 ? Mos8580 : Mos6581, sid.CycleVoiceOutputs);
    }

    /// <summary>Set a stationary saw and envelope without performing any guest bus write.</summary>
    private static void SetSaw(ref SidVoiceImage voice, uint accumulator, byte envelope)
    {
        voice.Accumulator = accumulator;
        voice.Control = 0x20;
        voice.Env.EnvelopeCounter = envelope;
        voice.Env.HoldZero = true;
        voice.Env.EnvelopePipeline = 0;
    }

    /// <summary>Compare all ordered filter input values without narrowing the signed DAC results.</summary>
    private static void Check((int, int, int) expected, (int, int, int) actual)
    {
        Assert.Equal(expected, actual);
    }
}
