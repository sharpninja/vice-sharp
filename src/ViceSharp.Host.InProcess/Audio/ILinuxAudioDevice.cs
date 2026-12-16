using System.Diagnostics;
using ViceSharp.Abstractions;

namespace ViceSharp.Host.Audio;

/// <summary>Device seam keeps Linux backend tests silent and independent of a real audio server.</summary>
/// <remarks>2026-12-12, FR-SID-013 ac-2. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
internal interface ILinuxAudioDevice : IDisposable
{
    bool Open(int sampleRate, int channels, int fragmentSamples);
    string? DriverName { get; }
    int QueuedBytes { get; }
    bool Queue(ReadOnlySpan<byte> pcm);
    void SetPaused(bool paused);
    void Clear();
}
