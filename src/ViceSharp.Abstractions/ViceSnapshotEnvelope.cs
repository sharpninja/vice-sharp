using System.Collections.Immutable;

namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. The validated container and its modules in file order.</summary>
public sealed record ViceSnapshotEnvelope(
    ViceSnapshotContainerDescriptor Container,
    ImmutableArray<ViceSnapshotModuleDescriptor> Modules);
