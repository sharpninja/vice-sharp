using System.Buffers.Binary;

namespace ViceSharp.ViceCompatibility;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// One complete response from the pinned VICE binary monitor API 2. A decoded
/// response is not evidence of success until <see cref="BinaryMonitorProtocol.RequireSuccess"/>
/// validates its correlation and native result. Event IDs and error codes are retained.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-VSFLOCKSTEP-RESUME-001 tr-vsflockstep-resume-001-ac-1. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record BinaryMonitorResponse(byte Type, byte Error, uint RequestId, byte[] Body);
