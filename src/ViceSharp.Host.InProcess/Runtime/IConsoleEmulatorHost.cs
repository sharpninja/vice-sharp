using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// The console/Xbox head's emulator surface: session lifecycle, input, and a
/// lock-free frame pull. All methods are Kestrel-free and run in-process.
/// </summary>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public interface IConsoleEmulatorHost : IAsyncDisposable
{
    /// <summary>
    /// Per-frame input hook (TR-INPROC-005): invoked once per completed emulated frame
    /// with the session id and frame number, at the frame boundary on the emulation
    /// worker thread. Handlers must be short. Null by default.
    /// </summary>
    Action<string, long>? PerFrameInputHook { get; set; }

    /// <summary>Creates a session, starts it running, and lazily starts the shared emulation worker.</summary>
    ConsoleSessionResult StartC64Session(ConsoleSessionOptions? options = null);

    /// <summary>Pauses the emulation worker for a session (leaves it resident).</summary>
    void Pause(string sessionId);

    /// <summary>Resumes a paused session.</summary>
    void Resume(string sessionId);

    /// <summary>Warm-resets a session (reboots into a running machine).</summary>
    void ResetWarm(string sessionId);

    /// <summary>Cold-resets a session (reboots into a running machine).</summary>
    void ResetCold(string sessionId);

    /// <summary>Closes and removes a session.</summary>
    void CloseSession(string sessionId);

    /// <summary>
    /// Copies the latest committed frame into <paramref name="destination"/> with no
    /// allocation and no emulation lock. Returns false when the session is unknown, no
    /// frame has been committed, or the destination is too small.
    /// </summary>
    bool TryCopyLatestFrame(string sessionId, Span<byte> destination, out int width, out int height, out long cycle);

    /// <summary>
    /// Reports the session's video-frame geometry (width, height, buffer length).
    /// Returns false when the session is unknown or has no video chip.
    /// </summary>
    bool TryGetFrameGeometry(string sessionId, out FrameGeometry geometry);

    /// <summary>
    /// Sets a joystick control-port state. The port is mapped explicitly and is
    /// swap-immune (independent of the session's SwapJoystickPorts setting).
    /// </summary>
    void SetJoystick(string sessionId, ConsoleJoyPort port, byte directionMask, bool fireButton);

    /// <summary>Sets a keyboard key state on a session.</summary>
    void SetKey(string sessionId, string key, bool pressed);

    /// <summary>
    /// Sets the C64 RESTORE line state on a session. RESTORE is a hardware NMI wired
    /// directly to the CPU, not a key-matrix key: the virtual keyboard's RESTORE tile
    /// drives this dedicated seam, never <see cref="SetKey"/>. Routes to the session's
    /// <see cref="IMachineKeyboardInput.SetRestoreState(bool)"/> via the same device
    /// lookup as <see cref="SetKey"/>.
    /// </summary>
    void SetRestoreState(string sessionId, bool pressed);
}
