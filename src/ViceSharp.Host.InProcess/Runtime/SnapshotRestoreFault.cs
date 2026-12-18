using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Terminal native restore failure and failed rollback.</summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-03. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
internal sealed record SnapshotRestoreFault(ViceSnapshotErrorCode Apply, ViceSnapshotErrorCode Rollback);
