using System.Reflection;
using ViceSharp.Chips.Audio;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>TR-SID-RESAMPLE-001. Verify the signed-word reSID FIR sum at lane, tail and overflow boundaries.</summary>
public sealed class SidFirConvolutionTests
{
    /// <summary>
    /// TR-SID-RESAMPLE-001.
    /// Use case: Validate the convolver assertions against independent signed multiplication and sums.
    /// Acceptance: Reject a wrong sign, omitted tail, saturating sum, or wrong zero.
    /// </summary>
    /// <remarks>2026-12-15: Prove the modular overflow and tail assertions before the matched-work trial.</remarks>
    [Fact]
    public void Fir_accumulator_assertions_discriminate_pinned_scalar_results()
    {
        foreach (var (samples, coefficients, expected, wrong) in GetCases())
        {
            Check((_, _) => expected, samples, coefficients, expected);
            Assert.ThrowsAny<XunitException>(() => Check((_, _) => wrong, samples, coefficients, expected));
        }
    }

    /// <summary>
    /// TR-SID-RESAMPLE-001.
    /// Use case: Bind the independent signed multiplication cases to the actual FIR.
    /// Acceptance: Exact wrapped accumulation, including both tail boundaries.
    /// </summary>
    /// <remarks>2026-12-15: Use a typed delegate so this test fixture compiles before the convolver change.</remarks>
    [Fact]
    public void Fir_accumulator_matches_pinned_scalar_results()
    {
        var method = typeof(Sid6581).GetMethod("AccumulateResampleFir", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var convolve = method.CreateDelegate<FirEvaluator>();
        foreach (var (samples, coefficients, expected, _) in GetCases())
            Check(convolve, samples, coefficients, expected);
    }

    /// <summary>2026-12-15, TR-SID-RESAMPLE-001. Invoke the resampler's signed contiguous windows.</summary>
    private delegate int FirEvaluator(ReadOnlySpan<short> samples, ReadOnlySpan<short> coefficients);

    /// <summary>2026-12-15, TR-SID-RESAMPLE-001. Supply independent endpoint, lane and mixed signed terms.</summary>
    private static (short[] Samples, short[] Coefficients, int Expected, int Wrong)[] GetCases()
    {
        short[] samples = Enumerable.Range(1, 16).Select(static value => (short)value).ToArray();
        short[] coefficients = Enumerable.Range(0, 16).Select(static index => (short)(2 * index - 7)).ToArray();
        short[] minima = Enumerable.Repeat(short.MinValue, 16).ToArray();
        return
        [
            ([], [], 0, 1),
            ([short.MinValue], [-1], 32768, -32768),
            (samples, coefficients, 1768, -1768),
            ([.. samples, 7], [.. coefficients, -11], 1691, 1768),
            (minima, minima, 0, int.MaxValue),
            ([.. minima, -3], [.. minima, 11], -33, 0),
            ([.. minima, .. minima, -7, 5], [.. minima, .. minima, 13, 3], -76, 0),
        ];
    }

    /// <summary>2026-12-15, TR-SID-RESAMPLE-001. Share the exact signed-result check between providers.</summary>
    private static void Check(FirEvaluator convolve, short[] samples, short[] coefficients, int expected) =>
        Assert.Equal(expected, convolve(samples, coefficients));
}
