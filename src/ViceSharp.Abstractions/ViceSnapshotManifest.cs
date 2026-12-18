using System.Collections.Immutable;

namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Pinned envelope rules for one native machine.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01. Give the machine's envelope manifest its own source file.</remarks>
public sealed record ViceSnapshotManifest(ViceMachineKind Machine, ImmutableArray<ViceSnapshotModuleRule> Modules);
