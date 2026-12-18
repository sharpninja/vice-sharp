using ViceSharp.Abstractions;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// One cycle-stamped entry in an <see cref="IecBusTraceRecorder"/> trace: the
/// master-clock cycle, why it was captured (<see cref="IecBusTraceRecorder.EdgeKind"/>
/// or <see cref="IecBusTraceRecorder.StepKind"/>), the line that changed (for
/// edges), and the full bus state at that instant.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public readonly record struct BusTraceSample(long Cycle, string Kind, string? Signal, BusSnapshot Bus);
