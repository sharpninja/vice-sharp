using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// The concrete in-process console/Xbox host facade (see <see cref="ConsoleHostComposition"/>).
/// </summary>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed class ConsoleHost : IConsoleEmulatorHost, IConsoleDeterministicStepper
{
    private readonly EmulatorRuntimeRegistry _registry;
    private readonly EmulatorHostService _hostService;
    private readonly InputServiceHost _input;
    private readonly LocalVideoFrameSource _video;
    private readonly SettingsServiceHost _settings;
    private readonly MediaServiceHost _media;
    private readonly SnapshotServiceHost _snapshots;
    private readonly EmulationPumpService _pump;
    /// <remarks>2026-12-12: FR-HOST-001/ac-04. Use a private typed lock while retaining all existing critical-section boundaries and operation order.</remarks>
    private readonly System.Threading.Lock _pumpGate = new();
    private bool _pumpStarted;

    internal ConsoleHost(IEmulatorRuntimeFactory runtimeFactory)
    {
        ArgumentNullException.ThrowIfNull(runtimeFactory);

        _registry = new EmulatorRuntimeRegistry();
        _hostService = new EmulatorHostService(_registry, runtimeFactory);
        _input = new InputServiceHost(_registry);
        _video = new LocalVideoFrameSource(_registry);
        // AppContainer-safe managed gate (S2): no OS timer, no aux thread, no P/Invoke.
        _pump = new EmulationPumpService(_registry, new XboxManagedFrameGate());
        // PLAN-XBOXUWP S34: the POCO settings/media/snapshot services over the same
        // registry, so the UWP head's seam adapter can drive IXboxSettingsGateway and the
        // AppCommandDispatcher without re-composing the graph. All Kestrel-free.
        _settings = new SettingsServiceHost(_registry, runtimeFactory, _pump);
        _media = new MediaServiceHost(_registry);
        _snapshots = new SnapshotServiceHost(_registry);
        // Bridge the pump's per-frame boundary to the facade hook, wired once at
        // composition so it fires on both the live worker and synchronous PumpSession.
        _pump.FramePumped = (session, frame) => PerFrameInputHook?.Invoke(session.SessionId, frame);
    }

    /// <inheritdoc />
    public Action<string, long>? PerFrameInputHook { get; set; }

    /// <summary>
    /// The shared emulation worker/pacing pump. Exposed so the head can control its
    /// lifecycle and so diagnostics can read the applied worker-affinity mask.
    /// </summary>
    public EmulationPumpService Pump => _pump;

    /// <summary>The session registry backing this host (composition detail; exposed for the host head and tests).</summary>
    internal EmulatorRuntimeRegistry Registry => _registry;

    /// <summary>
    /// The emulator lifecycle/limiter/autostart service (PLAN-XBOXUWP S34). The UWP head's
    /// <c>AppCommandDispatcher</c> routes resets, autostart, and warp through this.
    /// </summary>
    public IEmulatorHost HostService => _hostService;

    /// <summary>
    /// The input service (key/joystick state, keyboard-map list/select) (PLAN-XBOXUWP S34).
    /// The head's settings gateway routes keyboard-map queries through this.
    /// </summary>
    public IInputService InputService => _input;

    /// <summary>The session settings service (get/update/validate/profiles) (PLAN-XBOXUWP S34).</summary>
    public ISettingsService Settings => _settings;

    /// <summary>The media service (attach/detach/list) (PLAN-XBOXUWP S34).</summary>
    public IMediaService Media => _media;

    /// <summary>The snapshot service (quick save/load) (PLAN-XBOXUWP S34).</summary>
    public ISnapshotService Snapshots => _snapshots;

    /// <summary>
    /// The machine-owned keyboard-input surface for a session, or <c>null</c> when the
    /// session is unknown or has no keyboard device (PLAN-XBOXUWP S34). Mirrors the device
    /// lookup <see cref="InputServiceHost"/> uses; drives the virtual-keyboard ViewModel.
    /// </summary>
    public IMachineKeyboardInput? GetKeyboardInput(string sessionId)
        => _registry.TryGet(sessionId, out var session)
            ? session.Machine.Devices.All.OfType<IMachineKeyboardInput>().FirstOrDefault()
            : null;

    /// <summary>
    /// The machine-owned joystick/control-port surface for a session, or <c>null</c> when the
    /// session is unknown or has no joystick device (PLAN-XBOXUWP S34).
    /// </summary>
    public IMachineJoystickInput? GetJoystickInput(string sessionId)
        => _registry.TryGet(sessionId, out var session)
            ? session.Machine.Devices.All.OfType<IMachineJoystickInput>().FirstOrDefault()
            : null;

    /// <summary>
    /// The live architecture's video standard (PAL/NTSC) for a session, or <c>null</c> when the
    /// session is unknown (FIX-XASPECT-001). Drives the head's TRUE composite pixel-aspect
    /// display: the aspect must track the ACTIVE session, including a model-change rebuild
    /// under the same session id.
    /// </summary>
    /// <param name="sessionId">The session whose video standard is requested.</param>
    /// <returns>The architecture's <see cref="VideoStandard"/>, or <c>null</c>.</returns>
    public VideoStandard? GetVideoStandard(string sessionId)
        => _registry.TryGet(sessionId, out var session)
            ? session.Architecture.VideoStandard
            : null;

    /// <summary>
    /// The live architecture's frame refresh rate in Hz (NTSC ~59.826, PAL ~50.125), or
    /// <c>null</c> when the session is unknown or the architecture carries no machine
    /// profile (FIX-XNTSCFPS-001: the head's render cadence tracks the ACTIVE machine).
    /// </summary>
    /// <param name="sessionId">The session whose refresh rate is requested.</param>
    /// <returns>The machine profile's refresh rate, or <c>null</c>.</returns>
    public double? GetRefreshRateHz(string sessionId)
        => _registry.TryGet(sessionId, out var session)
            ? (session.Architecture as IProfiledArchitectureDescriptor)?.MachineProfile.RefreshRateHz
            : null;

    /// <summary>
    /// Whether the session's VIC currently runs the LOWERCASE ROM charset
    /// (FEAT-XKEYCAPCASE-001): the <c>$D018</c> character base's bit 11 selects
    /// <c>$1800</c> lowercase vs <c>$1000</c> uppercase/graphics. Read live per call so
    /// SHIFT+C= (or a POKE 53272) is reflected on the next poll; unknown sessions or
    /// machines without the C64 VIC report uppercase.
    /// </summary>
    /// <param name="sessionId">The session whose charset case is requested.</param>
    /// <returns><c>true</c> while the lowercase charset is active.</returns>
    public bool GetCharsetLowercase(string sessionId)
    {
        if (!_registry.TryGet(sessionId, out var session))
            return false;

        lock (session.SyncRoot)
        {
            return session.Machine.Devices.GetByRole(DeviceRole.VideoChip)
                    is ViceSharp.Chips.VicIi.Mos6569 vic
                && (vic.CharacterBase & 0x0800) != 0;
        }
    }

    /// <summary>
    /// The live machine profile's nominal clock in Hz for a session, or <c>null</c> when the
    /// session is unknown or its architecture carries no profile (FEAT-XPERFHUD-001). Drives
    /// the head's performance-HUD speed-percent line (measured cycle rate vs nominal).
    /// </summary>
    /// <param name="sessionId">The session whose nominal clock is requested.</param>
    /// <returns>The profile's nominal clock in Hz, or <c>null</c>.</returns>
    public double? GetMachineClockHz(string sessionId)
        => _registry.TryGet(sessionId, out var session)
            && session.Architecture is IProfiledArchitectureDescriptor profiled
                ? profiled.MachineProfile.NominalClockHz
                : null;

    /// <summary>
    /// The number of frame rows the session's video standard actually writes into the fixed
    /// VIC frame buffer (FIX-XNTSCFILL-001: NTSC 246 of 272; PAL the full 272), or <c>null</c>
    /// when the session is unknown or has no video chip. VIC-I reports its full frame height
    /// (xvic normal-border geometry). Displays crop to this height so NTSC content fills
    /// the screen instead of carrying its in-frame black band.
    /// </summary>
    /// <param name="sessionId">The session whose frame content height is requested.</param>
    /// <returns>The written content rows, or <c>null</c>.</returns>
    public int? GetFrameContentHeight(string sessionId)
    {
        if (!_registry.TryGet(sessionId, out var session))
            return null;
        var chip = session.Machine.Devices.GetByRole(DeviceRole.VideoChip);
        return chip switch
        {
            Chips.VicIi.Mos6569 vicIi => Chips.VicIi.VideoRenderer.GetContentLines(vicIi.VisibleLines),
            Chips.Vic.Mos6561 vicI => vicI.FrameHeight,
            _ => null,
        };
    }

    /// <summary>
    /// VIC-I composite pixel aspect (VICE <c>vic_get_pixel_aspect</c>), or false when the
    /// session is not a VIC-20 / has no Mos6561.
    /// </summary>
    public bool TryGetVicIPixelAspect(string sessionId, out float aspect)
    {
        aspect = 1f;
        if (!_registry.TryGet(sessionId, out var session))
            return false;
        if (session.Machine.Devices.GetByRole(DeviceRole.VideoChip) is not Chips.Vic.Mos6561 vic)
            return false;
        aspect = vic.PixelAspectRatio;
        return true;
    }

    /// <inheritdoc />
    public ConsoleSessionResult StartC64Session(ConsoleSessionOptions? options = null)
    {
        var create = CreateSessionCore(options);
        if (!create.Success)
            return create;

        // Start the session running, then lazily start the shared worker.
        _hostService.StartAsync(new SessionRequest(create.SessionId)).GetAwaiter().GetResult();
        EnsurePumpStarted();
        return create;
    }

    /// <inheritdoc />
    public ConsoleSessionResult CreateDeterministicSession(ConsoleSessionOptions? options = null)
        // Deliberately does NOT start (or leave running) the pump: deterministic
        // stepping is single-threaded via StepFrameAsync under the session lock.
        => CreateSessionCore(options);

    /// <inheritdoc />
    public long StepFramesDeterministic(string sessionId, int frameCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(frameCount, 0);

        var response = _hostService
            .StepFrameAsync(new StepFrameRequest(sessionId, frameCount))
            .GetAwaiter()
            .GetResult();

        if (response.Status.Code != RpcStatusCode.Ok)
            throw new InvalidOperationException($"StepFrame failed for session '{sessionId}': {response.Status.Message}");

        if (!_registry.TryGet(sessionId, out var session))
            throw new InvalidOperationException($"Session '{sessionId}' was not found.");

        lock (session.SyncRoot)
            return session.Machine.Clock.TotalCycles;
    }

    /// <summary>
    /// Returns a deterministic, stable fingerprint of the session's machine state
    /// (CPU registers + master cycle) as a hex string, for bit-exact replay assertions.
    /// </summary>
    public string GetDeterministicStateHash(string sessionId)
    {
        if (!_registry.TryGet(sessionId, out var session))
            return string.Empty;

        MachineState state;
        lock (session.SyncRoot)
            state = session.Machine.GetState();

        // FNV-1a over the stable state fields; deterministic and allocation-light.
        var hash = 1469598103934665603UL;
        hash = Fnv1a(hash, state.A);
        hash = Fnv1a(hash, state.X);
        hash = Fnv1a(hash, state.Y);
        hash = Fnv1a(hash, state.S);
        hash = Fnv1a(hash, state.P);
        hash = Fnv1a(hash, (byte)(state.PC & 0xFF));
        hash = Fnv1a(hash, (byte)(state.PC >> 8));
        var cycle = (ulong)state.Cycle;
        for (var i = 0; i < 8; i++)
            hash = Fnv1a(hash, (byte)(cycle >> (i * 8)));

        return hash.ToString("x16", CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public void Pause(string sessionId)
        => _hostService.PauseAsync(new SessionRequest(sessionId)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public void Resume(string sessionId)
        => _hostService.ResumeAsync(new SessionRequest(sessionId)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public void ResetWarm(string sessionId)
        => _hostService.WarmResetAsync(new SessionRequest(sessionId)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public void ResetCold(string sessionId)
        => _hostService.ColdResetAsync(new SessionRequest(sessionId)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public void CloseSession(string sessionId)
        => _hostService.CloseSessionAsync(new SessionRequest(sessionId)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public bool TryCopyLatestFrame(string sessionId, Span<byte> destination, out int width, out int height, out long cycle)
        => _video.TryCopyFrameInto(sessionId, destination, out width, out height, out cycle);

    /// <inheritdoc />
    public bool TryGetFrameGeometry(string sessionId, out FrameGeometry geometry)
    {
        geometry = default;
        if (!_registry.TryGet(sessionId, out var session))
            return false;

        if (session.Machine.Devices.GetByRole(DeviceRole.VideoChip) is not IVideoChip video)
            return false;

        lock (session.SyncRoot)
            geometry = new FrameGeometry(video.FrameWidth, video.FrameHeight, video.FrameBuffer.Length);

        return true;
    }

    /// <inheritdoc />
    public void SetJoystick(string sessionId, ConsoleJoyPort port, byte directionMask, bool fireButton)
    {
        // Explicit, swap-immune mapping: ConsoleJoyPort -> InputPort.Joystick{1,2}
        // (never PrimaryJoystick, which is the only port that honours SwapJoystickPorts).
        var inputPort = port == ConsoleJoyPort.Joystick1 ? InputPort.Joystick1 : InputPort.Joystick2;
        _input.SetJoystickStateAsync(new SetJoystickStateRequest(sessionId, inputPort, directionMask, fireButton))
            .GetAwaiter()
            .GetResult();
    }

    /// <inheritdoc />
    public void SetKey(string sessionId, string key, bool pressed)
        => _input.SetKeyStateAsync(new SetKeyStateRequest(sessionId, key, pressed)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public void SetRestoreState(string sessionId, bool pressed)
        => _input.SetRestoreStateAsync(sessionId, pressed).GetAwaiter().GetResult();

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_pumpStarted)
            await _pump.StopAsync(CancellationToken.None).ConfigureAwait(false);
        _pump.Dispose();
    }

    private ConsoleSessionResult CreateSessionCore(ConsoleSessionOptions? options)
    {
        var architectureId = (options ?? new ConsoleSessionOptions()).ArchitectureId;
        var response = _hostService
            .CreateSessionAsync(new CreateEmulatorSessionRequest(architectureId))
            .GetAwaiter()
            .GetResult();

        return response.Status.Code == RpcStatusCode.Ok
            ? new ConsoleSessionResult(true, response.SessionId, null)
            : new ConsoleSessionResult(false, string.Empty, response.Status.Message);
    }

    private void EnsurePumpStarted()
    {
        if (_pumpStarted)
            return;

        lock (_pumpGate)
        {
            if (_pumpStarted)
                return;

            _pump.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            _pumpStarted = true;
        }
    }

    private static ulong Fnv1a(ulong hash, byte value)
    {
        hash ^= value;
        return hash * 1099511628211UL;
    }
}
