namespace ViceSharp.TestHarness.Media;

using Xunit;
using Xunit.Sdk;

/// <summary>Exercises six independent correct vectors and 44 deliberate wrong vectors through the shared argv assertion before production changes.</summary>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001. This class never calls the real argument builder, locator, process or filesystem.</remarks>
public sealed class FfmpegArgumentContractMockTests
{
    /// <summary>Gets the six correct mock recipe identities.</summary>
    public static TheoryData<string> CorrectCases => FfmpegArgumentContractData.CorrectCases;

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001.
    /// Use case: Validate the common argv contract before production changes.
    /// Acceptance: The correct vector passes and every corresponding wrong queue vector is rejected; both GIF recipes also reject added audio inputs and audio maps.
    /// </summary>
    /// <param name="recipeId">The stable independent fixture identity.</param>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TEST-MED-004 and TEST-MED-001. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Theory]
    [MemberData(nameof(CorrectCases))]
    public void CorrectArguments_AcceptIndependentVector(string recipeId)
    {
        var fixture = FfmpegArgumentContractData.Get(recipeId);
        FfmpegArgumentContractAssert.Matches(fixture, fixture.CorrectArguments);
        foreach (var wrong in fixture.WrongArguments.Values)
            Assert.ThrowsAny<XunitException>(() => FfmpegArgumentContractAssert.Matches(fixture, wrong));
    }
}
