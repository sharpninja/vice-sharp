namespace ViceSharp.Core.Media;

using System;
using System.Collections.Generic;
using System.Globalization;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Optional live microphone input to mux into an ffmpeg video capture.
/// </summary>
/// <param name="InputFormat">ffmpeg input format such as wasapi, dshow, pulse, alsa, or avfoundation.</param>
/// <param name="Device">ffmpeg device name. Empty caller input resolves to the platform default.</param>
/// <remarks>Analyzer repair context (2026-12-12): FR-MED-005 ac-05. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record FfmpegMicrophoneInput(string InputFormat, string Device)
{
    public static FfmpegMicrophoneInput Create(string? inputFormat, string? device)
    {
        var format = string.IsNullOrWhiteSpace(inputFormat)
            ? DefaultInputFormat()
            : inputFormat.Trim();
        var selectedDevice = string.IsNullOrWhiteSpace(device)
            ? DefaultDevice(format)
            : device.Trim();

        if (format.Equals("dshow", StringComparison.OrdinalIgnoreCase)
            && !selectedDevice.StartsWith("audio=", StringComparison.OrdinalIgnoreCase))
            selectedDevice = "audio=" + selectedDevice;

        return new FfmpegMicrophoneInput(format, selectedDevice);
    }

    private static string DefaultInputFormat()
    {
        if (OperatingSystem.IsWindows())
            return "wasapi";
        if (OperatingSystem.IsMacOS())
            return "avfoundation";
        return "pulse";
    }

    private static string DefaultDevice(string inputFormat)
    {
        if (inputFormat.Equals("avfoundation", StringComparison.OrdinalIgnoreCase))
            return ":default";
        if (inputFormat.Equals("dshow", StringComparison.OrdinalIgnoreCase))
            return "audio=default";
        return "default";
    }
}
