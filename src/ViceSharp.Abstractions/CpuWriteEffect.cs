namespace ViceSharp.Abstractions;

/// <summary>
/// Result of applying the machine's modifiers after a physical CPU write.
/// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
/// Report when a device takes over after the dummy write of an RMW instruction.
/// 2026-11-28, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
/// Declare the existing public result type in its own file.
/// </summary>
public enum CpuWriteEffect
{
    /// <summary>No effect on the current instruction's next transfer.</summary>
    None,

    /// <summary>If this was an RMW dummy write, omit the result transfer and consume its clock.</summary>
    SuppressRmwResult
}
