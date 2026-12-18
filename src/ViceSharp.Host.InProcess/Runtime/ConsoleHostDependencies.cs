using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>Dependencies for composing a <see cref="ConsoleHost"/>.</summary>
/// <param name="Descriptors">The architectures the host can instantiate.</param>
/// <param name="DefaultArchitectureId">The architecture used when a request omits one.</param>
/// <param name="RomProvider">Optional ROM provider (required for ROM-backed machines such as the C64).</param>
/// <param name="AudioBackend">Optional audio backend; null keeps the machine silent and timing-clean.</param>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed record ConsoleHostDependencies(
    IReadOnlyList<IArchitectureDescriptor> Descriptors,
    string DefaultArchitectureId,
    IRomProvider? RomProvider = null,
    IAudioBackend? AudioBackend = null);
