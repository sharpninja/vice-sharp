namespace ViceSharp.TestHarness.Media;

using System;
using System.Collections.Generic;
using Xunit;

/// <summary>Asserts FFmpeg input/output option scope against independent literal argument fixtures.</summary>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TR-MED-FFMPEG-001, TEST-MED-004 and TEST-MED-001. The mock and real provider use this same assertion. Output queue position may vary within the output group; all other ordered tokens must remain identical.</remarks>
internal static class FfmpegArgumentContractAssert
{
    /// <summary>Checks queue scope and every remaining input, timestamp, mapping, codec and output token.</summary>
    /// <param name="fixture">The independent, literal expected vector.</param>
    /// <param name="arguments">The mock or real provider's argument vector.</param>
    internal static void Matches(FfmpegArgumentContractFixture fixture, IReadOnlyList<string> arguments)
    {
        OutputQueue(arguments);
        Assert.Equal(fixture.CorrectArguments[^1], arguments[^1]);
        Assert.Equal(WithoutQueue(fixture.CorrectArguments), WithoutQueue(arguments), StringComparer.Ordinal);
    }

    /// <summary>Requires exactly one valued queue option after every input URL and before the final output filename.</summary>
    /// <param name="arguments">The ordered argument vector, without shell parsing.</param>
    internal static void OutputQueue(IReadOnlyList<string> arguments)
    {
        var queue = Assert.Single(FindOptions(arguments, "-thread_queue_size"));
        Assert.True(queue + 1 < arguments.Count - 1, "The queue option and value must precede the final output filename.");
        Assert.Equal("512", arguments[queue + 1]);
        var inputs = FindOptions(arguments, "-i");
        Assert.NotEmpty(inputs);
        foreach (var input in inputs)
        {
            Assert.True(input + 1 < arguments.Count - 1, "Each input must have a URL before the output filename.");
            Assert.True(queue > input + 1, "The output-only queue option must follow every input URL.");
        }
    }

    /// <summary>Finds complete option tokens with ordinal equality.</summary>
    /// <param name="arguments">The argument vector to inspect.</param>
    /// <param name="option">The complete option name.</param>
    /// <returns>The ordered positions of that option.</returns>
    private static List<int> FindOptions(IReadOnlyList<string> arguments, string option)
    {
        var positions = new List<int>();
        for (var index = 0; index < arguments.Count; index++)
        {
            if (string.Equals(arguments[index], option, StringComparison.Ordinal))
                positions.Add(index);
        }
        return positions;
    }

    /// <summary>Normalizes only the independently checked queue pair's position within the output group.</summary>
    /// <param name="arguments">A vector whose queue cardinality and value are independently checked.</param>
    /// <returns>Every other token in its original order.</returns>
    private static List<string> WithoutQueue(IReadOnlyList<string> arguments)
    {
        var result = new List<string>();
        for (var index = 0; index < arguments.Count; index++)
        {
            if (string.Equals(arguments[index], "-thread_queue_size", StringComparison.Ordinal))
                index++;
            else
                result.Add(arguments[index]);
        }
        return result;
    }
}
