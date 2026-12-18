namespace ViceSharp.Core.Media;

using System;
using System.Collections.Generic;
using System.Globalization;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Builds the ffmpeg argument vector that reads raw BGRA video and (optionally)
/// s16le PCM audio from two local TCP sockets and muxes them into the requested
/// container. The recorder is the TCP server (ffmpeg connects as client to
/// <c>tcp://127.0.0.1:port</c>), inverting VICE's default so there is no
/// connect-retry race: we bind the ports first, then launch ffmpeg pointing at
/// them. Pure and allocation-light so it can be unit-tested without spawning a
/// process.
/// </summary>
public static class FfmpegArgumentBuilder
{
    /// <summary>Default video bitrate (bits/s) when the caller does not override.</summary>
    public const int DefaultVideoBitrate = 2_000_000;

    /// <summary>Default audio bitrate (bits/s) when the caller does not override.</summary>
    public const int DefaultAudioBitrate = 192_000;

    /// <summary>
    /// Build the ffmpeg argv. The recorder feeds raw BGRA frames into the video
    /// socket and (when <paramref name="includeAudio"/>) s16le samples into the
    /// audio socket. <paramref name="frameRate"/> is the emulated refresh rate
    /// (e.g. 50.12 PAL); it is emitted with an invariant '.' decimal so ffmpeg
    /// parses it regardless of host locale.
    /// </summary>
    /// <remarks>2026-12-12: FR-MED-004, FR-MED-005: factor argument groups without changing their order.</remarks>
    /// <remarks>2026-12-13, FR-MED-004/ac-ffmpeg-input-output-option-binding, FR-MED-005/ac-gif-video-recording-with-audio-tap, TR-MED-FFMPEG-001, TEST-MED-004 and TEST-MED-001: bind the muxer packet queue once in the output group after all inputs. Input-scoped queue options are rejected by the installed FFmpeg. Preserve value 512, every input order and all stream, codec and timestamp options. Independent scripted argument assertions passed before this correction.</remarks>
    public static IReadOnlyList<string> Build(
        FfmpegVideoFormat format,
        int width,
        int height,
        double frameRate,
        int videoPort,
        bool includeAudio,
        int audioPort,
        int sampleRate,
        int channels,
        string outputPath,
        int videoBitrate = DefaultVideoBitrate,
        int audioBitrate = DefaultAudioBitrate,
        FfmpegMicrophoneInput? microphoneInput = null)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (frameRate <= 0) throw new ArgumentOutOfRangeException(nameof(frameRate));

        var fps = frameRate.ToString("0.######", CultureInfo.InvariantCulture);
        var args = CreateVideoInputArguments(width, height, fps, videoPort);

        var gif = string.Equals(format.Container, "gif", StringComparison.OrdinalIgnoreCase);
        if (gif)
            includeAudio = false;

        AppendAudioInputs(args, includeAudio, audioPort, sampleRate, channels, microphoneInput);

        var microphoneIndex = includeAudio ? 2 : 1;
        var hasAudioOutput = !gif && (includeAudio || microphoneInput is not null);
        if (includeAudio && microphoneInput is not null)
        {
            args.AddRange(new[]
            {
                "-filter_complex",
                $"[1:a][{microphoneIndex}:a]amix=inputs=2:duration=longest:dropout_transition=0[aout]",
            });
        }

        AppendOutputMapping(args, format, includeAudio, microphoneInput, microphoneIndex, hasAudioOutput);
        AppendVideoEncoding(args, format, fps, videoBitrate);

        if (hasAudioOutput)
        {
            args.AddRange(new[]
            {
                "-acodec", format.AudioCodec,
                "-b:a", audioBitrate.ToString(CultureInfo.InvariantCulture),
            });
        }

        args.Add(outputPath);
        return args;
    }

    /// <summary>2026-12-12: FR-MED-004: retain the ordered raw video input arguments.</summary>
    private static List<string> CreateVideoInputArguments(int width, int height, string fps, int videoPort)
    {
        var args = new List<string>(32)
        {
            "-nostdin",
            "-hide_banner",
            "-loglevel", "error",

            // Input 0: raw BGRA video over TCP (we listen, ffmpeg connects).
            // -analyzeduration 0 / -probesize 32: the rawvideo format is fully
            // specified, so skip stream analysis - otherwise ffmpeg blocks reading
            // a frame from this input before it opens the audio input, deadlocking
            // the connect handshake.
            "-f", "rawvideo",
            "-pixel_format", "bgra",
            "-framerate", fps,
            "-s", $"{width}x{height}",
            "-analyzeduration", "0",
            "-probesize", "32",
            // Stamp each raw frame with its arrival wall-clock time. When the background video
            // writer drops a frame under back-pressure, that leaves a real TIME gap which the
            // constant-frame-rate output (-r below) duplicate-fills - so a drop becomes a brief
            // stutter at the correct speed instead of compressing the clip timeline and making
            // playback run fast (BUG: synthetic 1/fps PTS + dropWhenFull sped recordings up).
            "-use_wallclock_as_timestamps", "1",
            "-i", $"tcp://127.0.0.1:{videoPort}",
        };
        return args;
    }

    /// <summary>2026-12-12: FR-MED-004: append PCM then microphone inputs in their original order.</summary>
    private static void AppendAudioInputs(
        List<string> args, bool includeAudio, int audioPort, int sampleRate, int channels,
        FfmpegMicrophoneInput? microphoneInput)
    {
        if (includeAudio)
        {
            // Input 1: raw signed-16 little-endian PCM over TCP.
            args.AddRange(new[]
            {
                "-f", "s16le",
                "-acodec", "pcm_s16le",
                "-ac", channels.ToString(CultureInfo.InvariantCulture),
                "-ar", sampleRate.ToString(CultureInfo.InvariantCulture),
                "-analyzeduration", "0",
                "-probesize", "32",
                "-i", $"tcp://127.0.0.1:{audioPort}",
            });
        }

        if (microphoneInput is not null)
        {
            args.AddRange(new[]
            {
                "-f", microphoneInput.InputFormat,
                "-i", microphoneInput.Device,
            });
        }
    }

    /// <summary>2026-12-12: FR-MED-004, FR-MED-005: preserve container and stream mapping arguments.</summary>
    private static void AppendOutputMapping(
        List<string> args, FfmpegVideoFormat format, bool includeAudio,
        FfmpegMicrophoneInput? microphoneInput, int microphoneIndex, bool hasAudioOutput)
    {
        // Output: overwrite, chosen container, finish with the shortest stream so
        // a clean Stop (both sockets closed) terminates muxing deterministically.
        args.AddRange(new[]
        {
            "-y",
            "-thread_queue_size", "512",
            "-f", format.Container,
            "-shortest",
            "-map", "0:v:0",
        });

        if (includeAudio && microphoneInput is not null)
        {
            args.AddRange(new[] { "-map", "[aout]" });
        }
        else if (hasAudioOutput)
        {
            var audioInputIndex = microphoneInput is null ? 1 : microphoneIndex;
            args.AddRange(new[] { "-map", $"{audioInputIndex}:a:0" });
        }
    }

    /// <summary>2026-12-12: FR-MED-005: preserve video codec, realtime preset and pixel format arguments.</summary>
    private static void AppendVideoEncoding(List<string> args, FfmpegVideoFormat format, string fps, int videoBitrate)
    {
        args.AddRange(new[]
        {
            "-r", fps,
            "-vcodec", format.VideoCodec,
            "-b:v", videoBitrate.ToString(CultureInfo.InvariantCulture),
        });

        // libx264/libx265 default to the "medium" preset, whose encode cost cannot keep up with a
        // live 50 fps emulator feed: ffmpeg back-pressures, the video writer sheds frames, and
        // (with CFR duplicate-fill) the emulator worker is starved of CPU. "ultrafast" +
        // "zerolatency" make the encoder realtime-cheap so it never back-pressures the capture.
        if (UsesRealtimeSoftwarePreset(format.VideoCodec))
        {
            args.Add("-preset");
            args.Add("ultrafast");
            args.Add("-tune");
            args.Add("zerolatency");
        }

        if (format.OutputPixelFormat is not null)
        {
            args.Add("-pix_fmt");
            args.Add(format.OutputPixelFormat);
        }
    }

    private static bool UsesRealtimeSoftwarePreset(string videoCodec)
        => string.Equals(videoCodec, "libx264", StringComparison.OrdinalIgnoreCase)
           || string.Equals(videoCodec, "libx264rgb", StringComparison.OrdinalIgnoreCase)
           || string.Equals(videoCodec, "libx265", StringComparison.OrdinalIgnoreCase);
}
