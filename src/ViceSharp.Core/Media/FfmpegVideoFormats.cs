namespace ViceSharp.Core.Media;

using System;
using System.Collections.Generic;
using System.Globalization;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// The muxed video formats this host can drive through an external ffmpeg
/// process. Kept small and broadly compatible; extend as needed for parity.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-MED-005 ac-05. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class FfmpegVideoFormats
{
    /// <summary>MPEG-4 / H.264 + AAC in an MP4 container (default, universally playable).</summary>
    public static readonly FfmpegVideoFormat Mp4 = new("mp4", "mp4", "libx264", "aac", "yuv420p");

    /// <summary>H.264 + AAC in a Matroska container.</summary>
    public static readonly FfmpegVideoFormat Mkv = new("mkv", "matroska", "libx264", "aac", "yuv420p");

    /// <summary>MPEG-4 Part 2 + MP3 in an AVI container (matches VICE's classic default).</summary>
    public static readonly FfmpegVideoFormat Avi = new("avi", "avi", "mpeg4", "libmp3lame", null);

    /// <summary>Animated GIF. VICE writes GIF screenshots; FR-MED-005 also records short GIF clips.</summary>
    public static readonly FfmpegVideoFormat Gif = new("gif", "gif", "gif", "pcm_s16le", null);

    /// <summary>All supported muxed formats, in preference order.</summary>
    public static readonly IReadOnlyList<FfmpegVideoFormat> All = [Mp4, Mkv, Avi, Gif];

    /// <summary>Resolve a format by its id (case-insensitive). Returns false for unknown ids.</summary>
    public static bool TryGet(string? id, out FfmpegVideoFormat format)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var candidate in All)
            {
                if (string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    format = candidate;
                    return true;
                }
            }
        }

        format = Mp4;
        return false;
    }
}
