using Xunit;
using ViceSharp.TestHarness;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>TR-SID-ORACLE-001/envelope-pipeline: preserve TEST-SID-CLOCK-09 source assertions for grouped SID stage order.</summary>
/// <remarks>2026-12-13: Retain original source assertions, inputs, case attributes and changelog context under separate integration ownership. No new AC or acceptance claim.</remarks>
[Trait("Category", "Integration")]
public sealed class SidSourceConventionIntegrationTests
{

    /// <summary>
    /// FR: FR-SID-CLOCK AC-09 (DIVERGENT, finding 13), TR: TR-SID-ORACLE-001,
    /// TEST: TEST-SID-CLOCK-09.
    /// Use case: reSID dispatches grouped passes: all three envelopes, then
    /// all three oscillators, then all three synchronizations (sid.h:205-218);
    /// the managed Tick interleaved the envelope clock into the per-voice
    /// oscillator loop. FR-SID-CLOCK AC-11 (FAITHFUL) proves the orders are
    /// behaviourally equivalent within a cycle, so this criterion's substance
    /// is the dispatch structure itself; it is asserted at source level, the
    /// same way the harness already asserts source conventions.
    /// Acceptance: Sid6581.Tick() invokes the grouped stage methods
    /// ClockEnvelopes, ClockOscillators, SynchronizeOscillators in exactly
    /// that order; ClockEnvelopes clocks each voice directly without touching
    /// any accumulator, and the ClockOscillators body advances accumulators
    /// without clocking any envelope (no interleaving).
    /// </summary>
    [Fact]
    [ParityAc("TEST-SID-CLOCK-09", ParityTag.Divergent, pending: false)]
    public void TickDispatch_RunsGroupedEnvelopeOscillatorSyncPasses()
    {
        var source = File.ReadAllText(ResolveSid6581SourcePath());

        var tickBody = ExtractMethodBody(source, "public void Tick()");
        var envelopeCall = tickBody.IndexOf("ClockEnvelopes();", StringComparison.Ordinal);
        var oscillatorCall = tickBody.IndexOf("ClockOscillators();", StringComparison.Ordinal);
        var synchronizeCall = tickBody.IndexOf("SynchronizeOscillators();", StringComparison.Ordinal);

        Assert.True(envelopeCall >= 0, "Tick() has no grouped envelope pass (ClockEnvelopes)");
        Assert.True(oscillatorCall >= 0, "Tick() has no grouped oscillator pass (ClockOscillators)");
        Assert.True(synchronizeCall >= 0, "Tick() has no grouped synchronize pass (SynchronizeOscillators)");
        Assert.True(envelopeCall < oscillatorCall, "envelope pass must precede the oscillator pass (sid.h:205-212)");
        Assert.True(oscillatorCall < synchronizeCall, "oscillator pass must precede the synchronize pass (sid.h:210-218)");

        var envelopePass = ExtractMethodBody(source, "private void ClockEnvelopes()");
        Assert.Contains("i < 3", envelopePass, StringComparison.Ordinal);
        Assert.Contains("_voices[i].Env.Clock();", envelopePass, StringComparison.Ordinal);
        Assert.DoesNotContain("WaveformAccumulator", envelopePass, StringComparison.Ordinal);

        var oscillatorPass = ExtractMethodBody(source, "private void ClockOscillators()");
        Assert.Contains("WaveformAccumulator =", oscillatorPass, StringComparison.Ordinal); // masked assignment: = (acc + freq) & 0xFFFFFF
        Assert.DoesNotContain("ProcessEnvelope(", oscillatorPass, StringComparison.Ordinal);
        Assert.DoesNotContain("Env.Clock(", oscillatorPass, StringComparison.Ordinal);
    }


    /// <summary>Resolves src/ViceSharp.Chips/Audio/Sid6581.cs from the recorded test-source directory.</summary>
    /// <remarks>2026-12-12: TR-SID-ORACLE-001 (existing criteria: single-cycle-accumulator, envelope-pipeline, deterministic-state, test-internal-access, canonical-sid-wiring). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static string ResolveSid6581SourcePath()
    {
        var sourceDirectory = TestHarnessSource.FindDirectory();
        var path = Path.GetFullPath(Path.Combine(
            sourceDirectory, "..", "..", "src", "ViceSharp.Chips", "Audio", "Sid6581.cs"));
        Assert.True(File.Exists(path), $"managed SID source not found: {path}");
        return path;
    }


    /// <summary>
    /// Extracts the brace-balanced body of the method whose signature line
    /// contains <paramref name="signature"/>. Fails the test with a clear
    /// message when the method does not exist (the red-phase shape).
    /// </summary>
    private static string ExtractMethodBody(string source, string signature)
    {
        var at = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(at >= 0, $"method '{signature}' not found in Sid6581.cs");

        var open = source.IndexOf('{', at);
        Assert.True(open >= 0, $"method '{signature}' has no body");

        var depth = 0;
        for (var i = open; i < source.Length; i++)
        {
            if (source[i] == '{')
            {
                depth++;
            }
            else if (source[i] == '}' && --depth == 0)
            {
                return source.Substring(open, i - open + 1);
            }
        }

        Assert.Fail($"method '{signature}' body is not brace-balanced");
        return string.Empty;
    }

}
