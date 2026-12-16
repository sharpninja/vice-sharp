namespace ViceSharp.TestHarness.Media;

using System;
using System.IO;
using System.Linq;
using ViceSharp.Core.Media;
using Xunit;

/// <summary>
/// FR-MED-004 / TR-MED-FFMPEG-001: muxed-video format table + ffmpeg
/// argument construction. Pure unit coverage that does not spawn a process, so
/// the recipe (raw BGRA video + s16le audio over two TCP inputs -> chosen
/// container) is pinned independently of whether ffmpeg is installed.
/// </summary>
/// <remarks>2026-12-12, FR-MED-004 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
/// <remarks>2026-12-13: FR-MED-004, TR-MED-FFMPEG-001. Pure argument construction uses a relative output fixture; preserve the exact final-argument and option-order assertions. Correct the summary's stale technical requirement identifier to its current canonical ID.</remarks>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap. Physical test ownership separation preserves original case identities, bodies, helpers, inputs, attributes, captured context and cleanup. No product acceptance is asserted.</remarks>
[Trait("Category", "Integration")]
public sealed class FfmpegEncodingTests
{

    /// <summary>
    /// FR-MED-005/ac-05/ac-06.
    /// Use case: Resolve an existing explicit FFmpeg override.
    /// Acceptance: Return the owned stub path, report availability and restore the prior environment before deleting the owned stub.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-005/ac-05/ac-06. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Locate_HonoursOverrideEnvironmentVariable()
    {
        var fake = Path.Combine(Path.GetTempPath(), $"vice-fake-ffmpeg-{Guid.NewGuid():N}.exe");
        File.WriteAllText(fake, "stub");
        var previous = Environment.GetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable, fake);
            Assert.Equal(fake, FfmpegLocator.Locate());
            Assert.True(FfmpegLocator.IsAvailable);
        }
        finally
        {
            Environment.SetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable, previous);
            File.Delete(fake);
        }
    }

    /// <summary>
    /// FR-MED-005/ac-05/ac-06.
    /// Use case: Resolve FFmpeg when the configured override file is absent.
    /// Acceptance: Do not return the missing path, retain the existing PATH fallback and restore the environment.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-005/ac-05/ac-06. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Locate_NonexistentOverride_FallsThroughToPathSearch()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"vice-missing-{Guid.NewGuid():N}.exe");
        var previous = Environment.GetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable, missing);
            // Must not return the missing override path; result depends on PATH only.
            Assert.NotEqual(missing, FfmpegLocator.Locate(), global::System.StringComparer.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable(FfmpegLocator.OverrideEnvironmentVariable, previous);
        }
    }

}
