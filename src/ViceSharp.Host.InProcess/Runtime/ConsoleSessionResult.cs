using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>Result of a session-creation request.</summary>
/// <param name="Success">True when the session was created.</param>
/// <param name="SessionId">The new session id, or empty on failure.</param>
/// <param name="Error">A human-readable failure reason, or null on success.</param>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed record ConsoleSessionResult(bool Success, string SessionId, string? Error);
