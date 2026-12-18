using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>Options for creating an emulation session through the console host facade.</summary>
/// <param name="ArchitectureId">The architecture to instantiate (default <c>"c64"</c>).</param>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed record ConsoleSessionOptions(string ArchitectureId = "c64");
