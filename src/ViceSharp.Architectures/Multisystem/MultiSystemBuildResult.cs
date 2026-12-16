using ViceSharp.Abstractions;
using ViceSharp.Architectures.Adhoc;
using ViceSharp.Core;

namespace ViceSharp.Architectures.Multisystem;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Result of building a multi-system topology: the coordinator plus lookups
/// for machines, buses, and endpoint handles.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class MultiSystemBuildResult
{
    internal MultiSystemBuildResult(
        ISystemCoordinator coordinator,
        IReadOnlyDictionary<string, IMachine> systemsById,
        IReadOnlyDictionary<string, IInterSystemBus> busesById,
        IReadOnlyDictionary<(string SystemId, string BusId), IBusEndpoint> endpoints)
    {
        Coordinator = coordinator;
        SystemsById = systemsById;
        BusesById = busesById;
        Endpoints = endpoints;
    }

    public ISystemCoordinator Coordinator { get; }
    public IReadOnlyDictionary<string, IMachine> SystemsById { get; }
    public IReadOnlyDictionary<string, IInterSystemBus> BusesById { get; }
    public IReadOnlyDictionary<(string SystemId, string BusId), IBusEndpoint> Endpoints { get; }
}
