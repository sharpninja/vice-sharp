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
public sealed class FfmpegEncodingTests
{
    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Resolve supported muxed format identifiers.
    /// Acceptance: Known identifiers retain their established container and codecs; blank, null and unknown identifiers remain unsupported.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Formats_TryGet_ResolvesKnownAndRejectsUnknown()
    {
        Assert.True(FfmpegVideoFormats.TryGet("mp4", out var mp4));
        Assert.Equal("mp4", mp4.Container);
        Assert.Equal("libx264", mp4.VideoCodec);
        Assert.Equal("aac", mp4.AudioCodec);

        Assert.True(FfmpegVideoFormats.TryGet("MKV", out var mkv)); // case-insensitive
        Assert.Equal("matroska", mkv.Container);

        Assert.True(FfmpegVideoFormats.TryGet("avi", out var avi));
        Assert.Equal("mpeg4", avi.VideoCodec);
        Assert.Equal("libmp3lame", avi.AudioCodec);

        Assert.True(FfmpegVideoFormats.TryGet("gif", out var gif));
        Assert.Equal("gif", gif.Container);
        Assert.Equal("gif", gif.VideoCodec);
        Assert.False(FfmpegVideoFormats.TryGet("", out _));
        Assert.False(FfmpegVideoFormats.TryGet(null, out _));
    }

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Construct MP4 recording arguments without launching a process.
    /// Acceptance: Preserve ordered raw BGRA and s16le inputs, wallclock timestamps, codecs, maps and final relative output filename.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_Mp4_WithAudio_EmitsRawBgraVideoAndS16leAudioTcpInputsAndCodecs()
    {
        var args = FfmpegArgumentBuilder.Build(
            FfmpegVideoFormats.Mp4,
            width: 384, height: 272, frameRate: 50.125,
            videoPort: 5001, includeAudio: true, audioPort: 5002,
            sampleRate: 44100, channels: 1,
            outputPath: "captures/out.mp4");

        var joined = string.Join(' ', args);

        // Video input: raw BGRA at the exact size + invariant-decimal framerate.
        Assert.Contains("-f", args, global::System.StringComparer.Ordinal);
        Assert.Contains("rawvideo", args, global::System.StringComparer.Ordinal);
        Assert.Contains("bgra", args, global::System.StringComparer.Ordinal);
        Assert.Contains("384x272", args, global::System.StringComparer.Ordinal);
        Assert.Contains("50.125", args, global::System.StringComparer.Ordinal);
        Assert.Contains("tcp://127.0.0.1:5001", args, global::System.StringComparer.Ordinal);

        // Wall-clock input timestamps so a dropped frame leaves a real time gap (the CFR output
        // duplicate-fills it) instead of compressing the timeline and playing fast. Must be an
        // input option (before -i).
        Assert.Contains("-use_wallclock_as_timestamps", args, global::System.StringComparer.Ordinal);
        Assert.True(joined.IndexOf("-use_wallclock_as_timestamps", StringComparison.Ordinal)
                  < joined.IndexOf("tcp://127.0.0.1:5001", StringComparison.Ordinal),
            "wall-clock stamping must precede the video input");

        // Audio input: s16le mono 44100 over the second socket.
        Assert.Contains("s16le", args, global::System.StringComparer.Ordinal);
        Assert.Contains("44100", args, global::System.StringComparer.Ordinal);
        Assert.Contains("tcp://127.0.0.1:5002", args, global::System.StringComparer.Ordinal);

        // Output: mp4 container, h264 + aac, yuv420p, overwrite + shortest, then path last.
        Assert.Contains("mp4", args, global::System.StringComparer.Ordinal);
        Assert.Contains("libx264", args, global::System.StringComparer.Ordinal);
        Assert.Contains("aac", args, global::System.StringComparer.Ordinal);
        AssertOptionValue(args, "-preset", "ultrafast");
        AssertOptionValue(args, "-tune", "zerolatency");
        Assert.Contains("yuv420p", args, global::System.StringComparer.Ordinal);
        Assert.Contains("-y", args, global::System.StringComparer.Ordinal);
        Assert.Contains("-shortest", args, global::System.StringComparer.Ordinal);
        Assert.Equal("captures/out.mp4", args[^1]);

        // The video input must be declared before the output path.
        Assert.True(joined.IndexOf("tcp://127.0.0.1:5001", StringComparison.Ordinal)
                  < joined.LastIndexOf("out.mp4", StringComparison.Ordinal));
    }

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Construct the existing AVI encoding recipe.
    /// Acceptance: Retain MPEG4 and MP3 with no forced yuv420p, software H264 preset or tune.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_Avi_UsesMpeg4AndMp3()
    {
        var args = FfmpegArgumentBuilder.Build(
            FfmpegVideoFormats.Avi,
            width: 320, height: 200, frameRate: 50,
            videoPort: 6001, includeAudio: true, audioPort: 6002,
            sampleRate: 44100, channels: 1,
            outputPath: "out.avi");

        Assert.Contains("avi", args, global::System.StringComparer.Ordinal);
        Assert.Contains("mpeg4", args, global::System.StringComparer.Ordinal);
        Assert.Contains("libmp3lame", args, global::System.StringComparer.Ordinal);
        // AVI/mpeg4 path declares no forced output pixel format.
        Assert.DoesNotContain("yuv420p", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("-preset", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("-tune", args, global::System.StringComparer.Ordinal);
    }

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Select the existing hardware H264 codec.
    /// Acceptance: Retain h264_nvenc without software X264 preset or tune arguments.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_HardwareH264Codec_DoesNotUseSoftwareX264PresetOptions()
    {
        var hardwareH264 = new FfmpegVideoFormat("mp4-nvenc", "mp4", "h264_nvenc", "aac", "yuv420p");

        var args = FfmpegArgumentBuilder.Build(
            hardwareH264,
            width: 384, height: 272, frameRate: 50,
            videoPort: 6501, includeAudio: false, audioPort: 0,
            sampleRate: 44100, channels: 1,
            outputPath: "out.mp4");

        Assert.Contains("h264_nvenc", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("-preset", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("-tune", args, global::System.StringComparer.Ordinal);
    }

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Construct a video-only MP4 recipe.
    /// Acceptance: Retain rawvideo and H264 with no PCM input or audio bitrate and the relative output path last.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_NoAudio_OmitsAudioInputAndAudioCodec()
    {
        var args = FfmpegArgumentBuilder.Build(
            FfmpegVideoFormats.Mp4,
            width: 384, height: 272, frameRate: 50,
            videoPort: 7001, includeAudio: false, audioPort: 0,
            sampleRate: 44100, channels: 1,
            outputPath: "out.mp4");

        Assert.DoesNotContain("s16le", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("pcm_s16le", args, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain("-b:a", args, global::System.StringComparer.Ordinal);
        // Still a valid video-only command.
        Assert.Contains("rawvideo", args, global::System.StringComparer.Ordinal);
        Assert.Contains("libx264", args, global::System.StringComparer.Ordinal);
        Assert.Equal("out.mp4", args[^1]);
    }

    private static void AssertOptionValue(IReadOnlyList<string> args, string option, string expectedValue)
    {
        var optionIndex = -1;
        for (var i = 0; i < args.Count; i++)
        {
            if (global::System.String.Equals(args[i], option, global::System.StringComparison.Ordinal))
            {
                optionIndex = i;
                break;
            }
        }

        Assert.True(optionIndex >= 0, $"Missing ffmpeg option '{option}'.");
        Assert.True(optionIndex + 1 < args.Count, $"Missing value for ffmpeg option '{option}'.");
        Assert.Equal(expectedValue, args[optionIndex + 1]);
    }

}
