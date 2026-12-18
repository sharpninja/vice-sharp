namespace ViceSharp.Core.Media;

using System;
using System.Collections.Generic;
using System.Globalization;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// FR-MED-004 (x64sc ffmpeg video parity): describes one muxed container the
/// external ffmpeg recorder can produce. Mirrors the format/codec choices of
/// VICE's ffmpegexedrv (avi/mp4/matroska with h264/mpeg4 video + aac/mp3 audio).
/// </summary>
/// <param name="Id">Stable id surfaced over the capture API and used in file extensions ("mp4", "mkv", "avi").</param>
/// <param name="Container">ffmpeg <c>-f</c> output muxer name ("mp4", "matroska", "avi").</param>
/// <param name="VideoCodec">ffmpeg output video encoder ("libx264", "mpeg4").</param>
/// <param name="AudioCodec">ffmpeg output audio encoder ("aac", "libmp3lame").</param>
/// <param name="OutputPixelFormat">Output pixel format for codec compatibility ("yuv420p"), or null to leave default.</param>
/// <remarks>Analyzer repair context (2026-12-12): FR-MED-005 ac-05. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record FfmpegVideoFormat(
    string Id,
    string Container,
    string VideoCodec,
    string AudioCodec,
    string? OutputPixelFormat);
