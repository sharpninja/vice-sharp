using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Supported minor versions for one module major version.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01. Give the range its own source file and declare its existing sequential layout.</remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct ViceSnapshotModuleVersionRange(byte Major, byte FirstMinor, byte LastMinor);
