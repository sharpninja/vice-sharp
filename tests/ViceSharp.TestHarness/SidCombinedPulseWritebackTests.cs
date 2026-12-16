using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, FR-SID-003/ac-combined-saw-pulse-writeback, FR-SID-002/ac-03,
/// and TEST-SID-001/ac-combined-saw-pulse-writeback. Verify the committed
/// phase and next pulse level from pinned reSID wave.h:459-518.
/// </summary>
public sealed class SidCombinedPulseWritebackTests
{
    /// <summary>Clock-boundary observations shared by the scripted controls and the chip binding.</summary>
    private sealed record Observation(uint Accumulator, ushort PulseLevel);

    /// <summary>Reject old-phase pulse computation and incorrect accumulator writeback before binding.</summary>
    /// <remarks>
    /// 2026-12-16, FR-SID-003/ac-combined-saw-pulse-writeback.
    /// Use case: Compare scripted combined saw pulses using the pinned reSID accumulator boundary.
    /// Acceptance: Reject stale phase and model-inappropriate accumulator writeback.
    /// </remarks>
    [Fact]
    public void Pulse_assertions_reject_the_old_phase_and_wrong_model_writeback()
    {
        var native6581 = new Observation(0, 0);
        var native8580 = new Observation(0x800000, 0xFFF);
        Check(native6581, new Observation(0, 0));
        Check(native8580, new Observation(0x800000, 0xFFF));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(native6581, new Observation(0, 0xFFF)));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(native6581, native8580));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Check(native8580, native6581));
    }

    /// <summary>
    /// One actual clock crosses phase $800000 with pulse width $800 and old pulse zero.
    /// Pulse+saw on 6581 writes phase bit 23 low before comparing the next pulse.
    /// The 8580 and pure saw controls retain bit 23 and set the next pulse high.
    /// </summary>
    /// <remarks>
    /// 2026-12-16, FR-SID-003/ac-combined-saw-pulse-writeback; FR-SID-002/ac-03.
    /// Use case: Clock both SID dies at the pulse threshold with combined and pure saw waveforms.
    /// Acceptance: Use the accumulator after the model-specific writeback to determine the next pulse.
    /// </remarks>
    [Theory]
    [InlineData(false, (byte)0x60, 0u, (ushort)0)]
    [InlineData(false, (byte)0x70, 0u, (ushort)0)]
    [InlineData(true, (byte)0x60, 0x800000u, (ushort)0xFFF)]
    [InlineData(false, (byte)0x20, 0x800000u, (ushort)0xFFF)]
    public void Next_pulse_compares_the_committed_phase(bool mos8580, byte control, uint accumulator, ushort pulseLevel)
    {
        var bus = new BasicBus();
        Sid6581 sid = mos8580 ? new Sid8580(bus) : new Sid6581(bus);
        var image = sid.CaptureExecutionState();
        ref var voice = ref image.Voices[2];
        voice.Accumulator = 0x7FF000;
        voice.Frequency = 0x1000;
        voice.PulseWidth = 0x800;
        voice.PulseLevel = 0;
        voice.Control = control;
        sid.InjectExecutionState(image);

        sid.Tick();

        var actual = sid.CaptureExecutionState().Voices[2];
        Check(new Observation(accumulator, pulseLevel), new Observation(actual.Accumulator, actual.PulseLevel));
    }

    /// <summary>Assert the committed accumulator and the next, delayed pulse level independently.</summary>
    private static void Check(Observation expected, Observation actual)
    {
        Assert.Equal(expected.Accumulator, actual.Accumulator);
        Assert.Equal(expected.PulseLevel, actual.PulseLevel);
    }
}
