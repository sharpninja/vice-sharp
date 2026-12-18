using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. The core VIC-20 board state at one native CPU clock.
/// </summary>
internal sealed record Vic20NativeSnapshotState(MachineState Cpu, NativeCpuPipelineState Pipeline,
    Vic20NativeVideoContinuation Video, NativeViaContinuation Via1, NativeViaContinuation Via2,
    ImmutableArray<byte> PhysicalRam, Vic20NativeJoyport Joyport, C64NativeTapeContinuation? Tape,
    C64NativeTapePort TapePort, NativeBoardRomImages? Rom = null,
    ImmutableArray<C64Native1541CpuContinuation> DriveCpus = default, byte IecPulls = 0,
    ulong IrqPendingDeadline = ulong.MaxValue);
