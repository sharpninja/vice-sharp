namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03. A snapshot rejected by the native bridge.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01/ac-03. Give the typed bridge exception its own source file.</remarks>
/// <param name="code">The specific cause for the rejection.</param>
/// <param name="message">The offending envelope or module detail.</param>
public sealed class ViceSnapshotCompatibilityException(ViceSnapshotErrorCode code, string message) : Exception(message)
{
    /// <summary>The specific reason the snapshot was rejected.</summary>
    public ViceSnapshotErrorCode Code { get; } = code;
}
