namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Capture;
using ViceSharp.Core.Media;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

/// <summary>
/// FR-MED-005 acceptance tests for capture format selection. Iteration 2.
/// Muxed video formats exist. The named IMediaCapture format catalog does not.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-MED-005. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify capture format catalogs, actual encoded signatures, quality/bitrate effects, supported-format reporting, absent-ffmpeg behavior and configurable defaults. Current effective canonical context: FR-MED-005/ac-01, FR-MED-005/ac-02, FR-MED-005/ac-03, FR-MED-005/ac-04, FR-MED-005/ac-05, FR-MED-005/ac-06, FR-MED-005/ac-07, TEST-MED-001. Scope: Retain environment-dependent encoding fixtures and their existing identities. No encoder, file capture, ffmpeg or product test was run during this documentation follow-up. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap. Physical test ownership separation preserves original case identities, bodies, helpers, inputs, attributes, captured context and cleanup. No product acceptance is asserted.</remarks>
public sealed partial class FrMed005AcceptanceTests
{

    /// <summary>
    /// FR: FR-MED-005.
    /// Use case: Image formats include PNG, BMP, and JPEG.
    /// Acceptance: The supported catalog lists png, bmp, and jpeg.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify capture format catalogs, actual encoded signatures, quality/bitrate effects, supported-format reporting, absent-ffmpeg behavior and configurable defaults. Current effective canonical context: TEST-MED-001, FR-MED-005/ac-03. Scope: Retain environment-dependent encoding fixtures and their existing identities. No encoder, file capture, ffmpeg or product test was run during this documentation follow-up. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void ImageFormats_IncludePngBmpAndJpeg()
    {
        var ids = FormatIds("image");

        Assert.Contains("png", ids, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("bmp", ids, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("jpeg", ids, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// FR: FR-MED-005.
    /// Use case: Each format exposes its quality or compression parameters.
    /// Acceptance: The MP4 format reports at least one parameter.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify capture format catalogs, actual encoded signatures, quality/bitrate effects, supported-format reporting, absent-ffmpeg behavior and configurable defaults. Current effective canonical context: TEST-MED-001, FR-MED-005/ac-04. Scope: Retain environment-dependent encoding fixtures and their existing identities. No encoder, file capture, ffmpeg or product test was run during this documentation follow-up. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void EachFormat_ExposesQualityParameters()
    {
        var parameters = Parameters("mp4");

        Assert.NotEmpty(parameters);
    }

    /// <summary>
    /// FR: FR-MED-005.
    /// Use case: The default format for a capture type is configurable.
    /// Acceptance: SetDefaultFormat("video", "avi") makes avi the default.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify capture format catalogs, actual encoded signatures, quality/bitrate effects, supported-format reporting, absent-ffmpeg behavior and configurable defaults. Current effective canonical context: TEST-MED-001, FR-MED-005/ac-07. Scope: Retain environment-dependent encoding fixtures and their existing identities. No encoder, file capture, ffmpeg or product test was run during this documentation follow-up. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void DefaultFormat_IsConfigurable()
    {
        SetDefault("video", "avi");
        try
        {
            Assert.Equal("avi", DefaultOf("video"));
        }
        finally
        {
            ClearDefault("video");
        }
    }

}
