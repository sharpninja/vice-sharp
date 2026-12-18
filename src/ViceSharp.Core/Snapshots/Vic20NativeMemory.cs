using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-28, ac-02. VIC20MEM mapping and open-bus fields.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Vic20NativeMemory(Vic20RamBlocks Banks, byte CpuLastData, byte VicLastData, byte VicLastHigh);
