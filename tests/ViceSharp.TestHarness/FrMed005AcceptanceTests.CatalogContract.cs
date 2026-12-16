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

    private static IReadOnlyList<string> FormatIds(string kind)
    {
        var method = CaptureMethod("GetSupportedFormats");
        if (method is null)
            return [];

        var target = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        var value = method.Invoke(target, [kind]);
        return value as IReadOnlyList<string> ?? [];
    }

    private static IReadOnlyList<string> Parameters(string formatId)
    {
        var method = CaptureMethod("GetFormatParameters");
        if (method is null)
            return [];

        var target = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        return method.Invoke(target, [formatId]) as IReadOnlyList<string> ?? [];
    }

    private static IReadOnlyList<string> Unsupported(string formatId)
    {
        var method = CaptureMethod("GetUnsupportedFormats");
        if (method is null)
            return [];

        var target = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        return method.Invoke(target, [formatId]) as IReadOnlyList<string> ?? [];
    }

    private static void SetDefault(string kind, string formatId)
    {
        var method = CaptureMethod("SetDefaultFormat");
        Assert.NotNull(method);
        var target = method!.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        method.Invoke(target, [kind, formatId]);
    }

    private static void ClearDefault(string kind)
    {
        var method = CaptureMethod("ClearDefaultFormat");
        Assert.NotNull(method);
        var target = method!.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        method.Invoke(target, [kind]);
    }

    private static string DefaultOf(string kind)
    {
        var method = CaptureMethod("GetDefaultFormat");
        if (method is null)
            return string.Empty;

        var target = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
        return method.Invoke(target, [kind]) as string ?? string.Empty;
    }

    private static System.Reflection.MethodInfo? CaptureMethod(string name)
    {
        var type = Type.GetType("ViceSharp.Core.Media.MediaCapture, ViceSharp.Core", throwOnError: false);
        return type?.GetMethod(name);
    }

}
