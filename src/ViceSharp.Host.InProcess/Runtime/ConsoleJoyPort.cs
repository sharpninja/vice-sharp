using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

// PLAN-XBOXUWP slice S3 (IMPL-XBOXUWP-003): the Kestrel-free in-process host facade
// for the UWP/Xbox head. It composes the existing POCO service graph
// (EmulatorHostService, InputServiceHost, LocalVideoFrameSource, EmulationPumpService)
// with `new` only - NO WebApplication, NO Kestrel, NO Grpc.AspNetCore - so the
// AppContainer partition never drags in the server stack (FR-INPROC-001, TR-INPROC-002).
// The live worker uses the AppContainer-safe XboxManagedFrameGate (S2). It also exposes a
// single-threaded, bit-exact deterministic stepper that NEVER starts the pump
// (TR-INPROC-003), and a per-frame input hook fired at the frame boundary (TR-INPROC-005).

/// <summary>
/// A physical control port on the head, mapped explicitly (swap-immune) to a C64
/// joystick control port. Unlike <see cref="InputPort.PrimaryJoystick"/>, these never
/// honour the session's SwapJoystickPorts setting.
/// </summary>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public enum ConsoleJoyPort
{
    /// <summary>C64 control port 1 (CIA1 port B, $DC01).</summary>
    Joystick1,

    /// <summary>C64 control port 2 (CIA1 port A, $DC00).</summary>
    Joystick2,
}
