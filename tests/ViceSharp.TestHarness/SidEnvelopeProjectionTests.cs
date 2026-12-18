using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state and
/// FR-SNP-003. Verify reSID envelope clocking and the managed checkpoint projection.
/// </summary>
public sealed class SidEnvelopeProjectionTests
{
    private const ushort VoiceThreeControl = 0x12;
    private const int VoiceThreeEnvelopeOffset = 0x20 + 2 * 6 + 4;
    private const byte Release = (byte)Sid6581.EnvelopeState.Release;
    private const byte Attack = (byte)Sid6581.EnvelopeState.Attack;
    private const byte Decay = (byte)Sid6581.EnvelopeState.Decay;
    private const byte CoreRelease = (byte)Sid6581.ReSidEnvelope.EnvStateE.Release;
    private const byte CoreDecay = (byte)Sid6581.ReSidEnvelope.EnvStateE.DecaySustain;

    /// <summary>2026-12-16, FR-SNP-003. Reject stale, premature, or lost envelope observations at every boundary.</summary>
    /// <remarks>
    /// 2026-12-16, FR-SNP-003; TR-LOCKSTEP-VSF-001/ac-c64-native-resid-voice-state.
    /// Use case: Compare scripted envelope values across restore, clock and control boundaries.
    /// Acceptance: Reject stale, premature or lost envelope projections.
    /// </remarks>
    [Fact]
    public void Envelope_projection_mock_rejects_wrong_boundary_observations()
    {
        EnvelopeObservation[] scripted =
        [
            new(0xaa, Release, 0xaa, Release, 0xaa, CoreRelease),
            new(0x92, Attack, 0x92, Attack, 0x41, CoreRelease),
            new(0x41, Release, 0x41, Release, 0x41, CoreRelease),
            new(0x41, Release, 0x41, Release, 0x40, CoreRelease),
            new(0x40, Release, 0x40, Release, 0x40, CoreRelease),
            new(0x40, Release, 0x40, Release, 0x40, CoreDecay),
            new(0x40, Decay, 0x40, Decay, 0x40, CoreDecay),
            new(0x40, Release, 0x40, Release, 0x40, CoreRelease),
        ];
        AssertTrace(scripted);
        for (int stage = 0; stage < scripted.Length; stage++)
        {
            var observation = scripted[stage];
            foreach (var wrong in new[]
            {
                observation with { DebugLevel = (byte)(observation.DebugLevel ^ 1) },
                observation with { DebugPhase = 0xff },
                observation with { SavedLevel = (byte)(observation.SavedLevel ^ 1) },
                observation with { SavedPhase = 0xff },
                observation with { CoreLevel = (byte)(observation.CoreLevel ^ 1) },
                observation with { CorePhase = 0xff },
            })
            {
                EnvelopeObservation[] changed = [.. scripted];
                changed[stage] = wrong;
                Assert.NotNull(Record.Exception(() => AssertTrace(changed)));
            }
        }
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state and FR-SNP-003. Bind restore, clock and control observations to both SID models.</summary>
    /// <remarks>
    /// 2026-12-16, FR-SNP-003; TR-LOCKSTEP-VSF-001/ac-c64-native-resid-voice-state.
    /// Use case: Restore and clock the envelope on both SID dies.
    /// Acceptance: Match the checkpoint, debugger and live core observations at each boundary.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Envelope_projection_preserves_checkpoint_and_debugger_boundaries(bool mos8580)
    {
        var bus = new BasicBus();
        Sid6581 sid = mos8580 ? new Sid8580(bus) : new Sid6581(bus);
        var observations = new List<EnvelopeObservation> { Observe(sid) };
        var saved = sid.CaptureExecutionState();
        ref var voice = ref saved.Voices[2];
        voice.Envelope = 0x92;
        voice.State = Attack;
        voice.Env.EnvelopeCounter = 0x41;
        voice.Env.RateCounter = 7;
        voice.Env.RatePeriod = 9;
        voice.Env.ExponentialCounter = 0;
        voice.Env.ExponentialCounterPeriod = 1;
        voice.Env.HoldZero = false;
        sid.InjectExecutionState(saved);
        observations.Add(Observe(sid));

        sid.Tick();
        observations.Add(Observe(sid));
        sid.ClockBatched(1);
        observations.Add(Observe(sid));
        sid.Tick();
        observations.Add(Observe(sid));
        sid.Write(VoiceThreeControl, 1);
        observations.Add(Observe(sid));
        sid.Tick();
        observations.Add(Observe(sid));
        sid.Reset();
        observations.Add(Observe(sid));

        AssertTrace(observations);
    }

    /// <summary>2026-12-16, FR-SNP-003. Read the compact debugger image, managed snapshot, and execution envelope independently.</summary>
    private static EnvelopeObservation Observe(Sid6581 sid)
    {
        Span<byte> bytes = stackalloc byte[sid.StateSize];
        sid.CaptureState(bytes);
        var voice = sid.CaptureExecutionState().Voices[2];
        return new(bytes[VoiceThreeEnvelopeOffset], bytes[VoiceThreeEnvelopeOffset + 1], voice.Envelope, voice.State,
            voice.Env.EnvelopeCounter, (byte)voice.Env.State);
    }

    /// <summary>2026-12-16, FR-SNP-003. Check the captured sequence against the restore contract and reSID envelope clock and gate transitions.</summary>
    private static void AssertTrace(IEnumerable<EnvelopeObservation> actual) => Assert.Equal(
        new[] { Project(0xaa, Release, 0xaa, CoreRelease), Project(0x92, Attack, 0x41, CoreRelease),
            Project(0x41, Release, 0x41, CoreRelease), Project(0x41, Release, 0x40, CoreRelease),
            Project(0x40, Release, 0x40, CoreRelease), Project(0x40, Release, 0x40, CoreDecay),
            Project(0x40, Decay, 0x40, CoreDecay), Project(0x40, Release, 0x40, CoreRelease) }, actual);

    /// <summary>2026-12-16, FR-SNP-003. Both managed capture formats expose the same envelope projection.</summary>
    private static EnvelopeObservation Project(byte level, byte phase, byte coreLevel, byte corePhase) =>
        new(level, phase, level, phase, coreLevel, corePhase);

    /// <summary>2026-12-16, FR-SNP-003. The separate projections and the underlying envelope state at a single boundary.</summary>
    private sealed record EnvelopeObservation(byte DebugLevel, byte DebugPhase, byte SavedLevel, byte SavedPhase,
        byte CoreLevel, byte CorePhase);
}
