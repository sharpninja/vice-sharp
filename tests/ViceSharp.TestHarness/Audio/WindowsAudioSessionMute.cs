namespace ViceSharp.TestHarness.Audio;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// xUnit class fixture that mutes the test host process's Windows audio session
/// for the lifetime of an audio-producing test class and restores the prior
/// mute state on dispose. Attach with
/// <c>IClassFixture&lt;WindowsAudioSessionMute&gt;</c>; it coexists with any
/// <c>[Collection]</c> a class already belongs to. On a non-Windows or headless
/// host it engages nothing and never throws.
///
/// FR: TR-QA-TESTSILENCE-001. Use case: keep a developer box silent while the
/// SID/audio tests exercise the real <c>WinMmAudioBackend</c>. Acceptance:
/// engaged on Windows with a render endpoint, a no-op otherwise, and it never
/// leaves the process muted after the run.
/// </summary>
/// <remarks>2026-12-12, TR-QA-TESTSILENCE-001. Filename-only extraction preserves the existing Windows audio session helper and every native call. This effective requirement has no criterion IDs; none are invented and no acceptance is claimed.</remarks>
public sealed class WindowsAudioSessionMute : IDisposable
{
    private nint _volume;
    private readonly bool _previousMute;
    private bool _disposed;

    /// <summary>True when the process audio session was acquired and muted.</summary>
    public bool IsEngaged { get; }

    /// <summary>Acquires the process audio session and mutes it (best effort).</summary>
    public WindowsAudioSessionMute()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var volume = WindowsAudioSession.TryAcquireProcessVolume();
        if (volume == 0)
            return;

        if (!WindowsAudioSession.TryGetMute(volume, out _previousMute)
            || WindowsAudioSession.SetMute(volume, true) < 0)
        {
            WindowsAudioSession.ReleaseVolume(volume);
            return;
        }

        _volume = volume;
        IsEngaged = true;
    }

    /// <summary>Restores the pre-engage mute state and releases the session. Idempotent.</summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        if (_volume == 0)
            return;

        _ = WindowsAudioSession.SetMute(_volume, _previousMute);
        WindowsAudioSession.ReleaseVolume(_volume);
        _volume = 0;
    }
}
