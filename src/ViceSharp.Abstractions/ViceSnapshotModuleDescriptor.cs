namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. One on-disk header and its inclusive byte range.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01. Give the module descriptor its own source file.</remarks>
public sealed record ViceSnapshotModuleDescriptor(string Name, byte Major, byte Minor, int Offset, int Length);
