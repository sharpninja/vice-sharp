namespace ViceSharp.TestHarness.Audio;

using System.Reflection;
using System.Runtime.CompilerServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Media;
using ViceSharp.Host.Audio;
using Xunit;

/// <summary>
/// FR-SID-013 / TR-PLAT-001 / TEST-SID-001: unavailable playback must use vsync pacing.
/// Tests only WinMM lifecycle state; no Windows API or physical playback is invoked.
/// </summary>
public sealed class WinMmAvailabilityTests
{
    /// <summary>Initialization failure and disposal remove timing availability; ordinary pause does not.</summary>
    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(true, true, true, false)]
    public void Availability_ReflectsDisabledAndDisposedState(bool disabled, bool disposed, bool paused, bool expected)
    {
        var backend = CreateNativeFreeBackend(disabled, disposed, paused);
        Assert.Equal(expected, backend.IsAvailable);
        Assert.Equal(expected, new CaptureAudioTap(backend).IsAvailable);
    }

    /// <summary>Actual Dispose invalidates an available backend and remains safe on repeated calls.</summary>
    [Fact]
    public void Dispose_RevokesTimingAvailability()
    {
        var backend = CreateNativeFreeBackend(false, false, false);
        Assert.True(backend.IsAvailable);
        ((IDisposable)backend).Dispose();
        Assert.False(backend.IsAvailable);
        ((IDisposable)backend).Dispose();
        Assert.False(backend.IsAvailable);
    }

    /// <summary>
    /// Seeds only controlled managed lifecycle state without opening waveOut.
    /// Zero native handles keep the real Dispose path free of Windows calls.
    /// </summary>
    /// <param name="disabled">The existing initialization-failure fixture state.</param>
    /// <param name="disposed">The existing disposal fixture state.</param>
    /// <param name="paused">The existing pause fixture state.</param>
    /// <returns>The native-free backend carrying the requested controlled state.</returns>
    /// <remarks>2026-12-13, FR-SID-013/ac-3, TR-PLAT-001 and TEST-SID-001: construct the exact Lock type through its public constructor with Activator for the object-typed reflection setter. This avoids the compiler warning for a statically typed Lock-to-object conversion while the backend continues locking its actual typed field; no monitor locking or native handle is introduced.</remarks>
    /// <remarks>2026-12-13, FR-SID-013/ac-2, TR-PLAT-001 and TEST-SID-001: retain the existing lifecycle context and all availability/disposal assertions. Match the controlled lock value to the backend's typed Lock field so the cases reach their original assertions; no product behavior, native handle or environment dependency is added.</remarks>
    private static IAudioBackend CreateNativeFreeBackend(bool disabled, bool disposed, bool paused)
    {
#pragma warning disable CA1416 // Native constructor and APIs are deliberately bypassed.
        var type = typeof(WinMmAudioBackend);
#pragma warning restore CA1416
        var backend = RuntimeHelpers.GetUninitializedObject(type);
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        type.GetField("_lock", fields)!.SetValue(backend, Activator.CreateInstance(typeof(System.Threading.Lock)));
        type.GetField("_disabled", fields)!.SetValue(backend, disabled);
        type.GetField("_disposed", fields)!.SetValue(backend, disposed);
        type.GetField("_paused", fields)!.SetValue(backend, paused);
        return (IAudioBackend)backend;
    }
}
