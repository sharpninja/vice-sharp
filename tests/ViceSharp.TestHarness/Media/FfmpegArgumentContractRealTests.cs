namespace ViceSharp.TestHarness.Media;

using System.Collections.Generic;
using ViceSharp.Core.Media;
using Xunit;

/// <summary>Binds the same six independently specified recipes and assertion to the real pure argument-builder seam.</summary>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001. Prepared binding only: parent executes after the green mock gate and production repair. No process, filesystem or microphone is used.</remarks>
public sealed class FfmpegArgumentContractRealTests
{
    /// <summary>Gets the exact same six recipe identities used by the independent mock class.</summary>
    public static TheoryData<string> CorrectCases => FfmpegArgumentContractData.CorrectCases;

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001.
    /// Use case: Bind the same independent recipes to the actual pure argument builder after the mock gate.
    /// Acceptance: The same assertion accepts the real argv with exactly one output-scoped queue and every nonqueue token preserved.
    /// </summary>
    /// <param name="recipeId">The shared stable recipe identity.</param>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Theory]
    [MemberData(nameof(CorrectCases))]
    public void RealArguments_MatchIndependentContract(string recipeId)
    {
        var fixture = FfmpegArgumentContractData.Get(recipeId);
        FfmpegArgumentContractAssert.Matches(fixture, BuildArguments(fixture));
    }

    /// <summary>Adapts the six established input recipes to the existing product seam.</summary>
    /// <param name="fixture">The independent recipe and relative output name.</param>
    /// <returns>The actual builder output, without substituting expected tokens.</returns>
    private static IReadOnlyList<string> BuildArguments(FfmpegArgumentContractFixture fixture)
    {
        var format = fixture.Id switch
        {
            "mkv-video" => FfmpegVideoFormats.Mkv,
            "gif-video" or "gif-audio-tap" => FfmpegVideoFormats.Gif,
            _ => FfmpegVideoFormats.Mp4,
        };
        var includeAudio = fixture.Id is "mp4-av" or "gif-audio-tap" or "mp4-emulator-microphone";
        var microphone = fixture.Id switch
        {
            "mp4-emulator-microphone" => new FfmpegMicrophoneInput("wasapi", "default"),
            "mp4-microphone-only" => new FfmpegMicrophoneInput("pulse", "default"),
            _ => null,
        };
        return FfmpegArgumentBuilder.Build(
            format, width: 64, height: 64, frameRate: 50, videoPort: 12000,
            includeAudio: includeAudio, audioPort: includeAudio ? 12001 : 0,
            sampleRate: 44100, channels: 1, outputPath: fixture.CorrectArguments[^1],
            microphoneInput: microphone);
    }
}
