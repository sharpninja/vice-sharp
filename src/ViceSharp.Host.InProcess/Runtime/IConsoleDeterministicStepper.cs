using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// Single-threaded, bit-exact frame stepper (TR-INPROC-003). Sessions created here are
/// stepped under the session lock via <see cref="EmulatorHostService.StepFrameAsync"/>
/// and NEVER touch the emulation pump/gate worker, so replay is deterministic.
/// </summary>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public interface IConsoleDeterministicStepper
{
    /// <summary>
    /// Creates a session for deterministic stepping WITHOUT starting the emulation
    /// worker. The session is resident but inert until stepped.
    /// </summary>
    ConsoleSessionResult CreateDeterministicSession(ConsoleSessionOptions? options = null);

    /// <summary>
    /// Advances the session exactly <paramref name="frameCount"/> frames single-threaded
    /// (under the session lock, never via the pump) and returns the master clock's
    /// TotalCycles afterwards.
    /// </summary>
    long StepFramesDeterministic(string sessionId, int frameCount);
}
