using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. VIC-II fetch state and display buffers
/// installed by the native snapshot reader.
/// 2026-11-27, ac-c64-native-vic-raster-irq. Carry the separate raster IRQ state.
/// 2026-11-27, ac-c64-native-vic-collision-latches. Carry the live collision state independently of register readback.
/// 2026-11-27, ac-c64-native-vic-light-pen. Carry the latched beam state and the pending deadline.
/// </summary>
internal sealed record C64NativeVicContinuation(
    ushort RasterLine, byte RasterCycle, bool AllowBadLines, bool BadLine, bool Idle,
    byte PrefetchCycles, byte MatrixIndex, byte SpriteDma, byte LastPhi1, byte LastPhi2,
    ushort VideoCounter, ushort VideoCounterBase, byte RowCounter, byte RefreshCounter,
    byte Reg11Delay, byte SpriteDisplay, ImmutableArray<byte> VideoBuffer, ImmutableArray<byte> ColorBuffer,
    C64NativeRasterIrq? RasterIrq = null, C64NativeVicCollision? Collision = null, C64NativeVicLightPen? LightPen = null);
