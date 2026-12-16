namespace ViceSharp.TestHarness.Media;

using System;
using System.Diagnostics;
using System.IO;
using ViceSharp.Core.Media;
using Xunit;

/// <summary>
/// FR-MED-004 / TR-MED-FFMPEG-001: isolated unit coverage of recording writer
/// policy, microphone device construction and pure FFmpeg argument construction.
/// These four cases use controlled in-memory inputs without locating or starting
/// FFmpeg, opening sockets, writing files or depending on the host environment.
/// </summary>
/// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap. Physical test ownership separation preserves original case identities, bodies, helpers, inputs, attributes, captured context and cleanup, except the two explicitly corrected obsolete microphone input-queue expectations. No product acceptance is asserted.</remarks>
public sealed class FfmpegVideoRecorderTests
{
    /// <summary>
    /// FR-MED-004 / TR-MED-FFMPEG-001 / TEST-MEDIA-VIDEO-001.
    /// Use case: a muxed recording must not corrupt emulator audio when ffmpeg has
    /// brief socket back-pressure, while video frames may still drop to keep the
    /// emulator responsive.
    /// Acceptance: the ffmpeg recorder configures video as drop-on-full and audio
    /// as lossless.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void RecordingWriters_DropVideoButPreserveAudio()
    {
        Assert.True(FfmpegVideoRecorder.VideoWriterDropsWhenFull);
        Assert.False(FfmpegVideoRecorder.AudioWriterDropsWhenFull);
    }

    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Select a DirectShow microphone device.
    /// Acceptance: The input format is dshow and the device retains the audio=USB Mic prefix.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void MicrophoneInput_DshowDevice_AddsAudioPrefix()
    {
        var input = FfmpegMicrophoneInput.Create("dshow", "USB Mic");

        Assert.Equal("dshow", input.InputFormat);
        Assert.Equal("audio=USB Mic", input.Device);
    }

    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding. Replace only the obsolete input-scoped queue expectation with the shared output-scope assertion; retain the exact microphone format/device, builder inputs and other mix/map/codec assertions.</remarks>
    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Mux emulator audio together with the selected microphone.
    /// Acceptance: Retain wasapi/default, the two-input amix expression and both stream maps; the queue belongs to the output group.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_WithEmulatorAudioAndMicrophone_MixesBothAudioInputs()
    {
        var args = FfmpegArgumentBuilder.Build(
            FfmpegVideoFormats.Mp4,
            width: 64,
            height: 64,
            frameRate: 50.0,
            videoPort: 12000,
            includeAudio: true,
            audioPort: 12001,
            sampleRate: 44100,
            channels: 1,
            outputPath: "out.mp4",
            microphoneInput: new FfmpegMicrophoneInput("wasapi", "default"));

        var joined = string.Join("|", args);
        Assert.Contains("|-f|wasapi|-i|default|", joined);
        FfmpegArgumentContractAssert.OutputQueue(args);
        Assert.Contains("|-filter_complex|[1:a][2:a]amix=inputs=2:duration=longest:dropout_transition=0[aout]|", joined);
        Assert.Contains("|-map|0:v:0|-map|[aout]|", joined);
    }

    /// <remarks>2026-12-12: FR-MED-004 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding. Replace only the obsolete input-scoped queue expectation with the shared output-scope assertion; retain the exact microphone format/device, builder inputs and other mix/map/codec assertions.</remarks>
    /// <summary>
    /// FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01.
    /// Use case: Record video with microphone audio only.
    /// Acceptance: Retain pulse/default, the microphone map and AAC codec without amix; the queue belongs to the output group.
    /// </summary>
    /// <remarks>2026-12-13: FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-01. Physical ownership and regression-test preparation preserve original bodies, inputs, ordering, case identity and lifecycle, except the two documented obsolete microphone queue expectations. No test execution or acceptance is claimed.</remarks>
    [Fact]
    public void Build_WithMicrophoneOnly_MapsMicrophoneAudio()
    {
        var args = FfmpegArgumentBuilder.Build(
            FfmpegVideoFormats.Mp4,
            width: 64,
            height: 64,
            frameRate: 50.0,
            videoPort: 12000,
            includeAudio: false,
            audioPort: 0,
            sampleRate: 44100,
            channels: 1,
            outputPath: "out.mp4",
            microphoneInput: new FfmpegMicrophoneInput("pulse", "default"));

        var joined = string.Join("|", args);
        Assert.DoesNotContain("-filter_complex", args, StringComparer.Ordinal);
        Assert.Contains("|-f|pulse|-i|default|", joined);
        FfmpegArgumentContractAssert.OutputQueue(args);
        Assert.Contains("|-map|0:v:0|-map|1:a:0|", joined);
        Assert.Contains("|-acodec|aac|", joined);
    }

}
