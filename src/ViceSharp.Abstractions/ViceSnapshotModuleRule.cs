using System.Collections.Immutable;

namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. The pinned version and presence rules for a physical VSF module.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01. Give the physical module rule its own source file.</remarks>
public sealed record ViceSnapshotModuleRule(
    string Name,
    bool Mandatory,
    ImmutableArray<ViceSnapshotModuleVersionRange> Versions);
