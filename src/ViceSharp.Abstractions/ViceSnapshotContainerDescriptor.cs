namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. VICE container identity and the first module's offset.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01. Give the container descriptor its own source file.</remarks>
public sealed record ViceSnapshotContainerDescriptor(ViceMachineKind Machine, byte Major, byte Minor, int HeaderLength);
