using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
/// Immutable C64 state read at the native load boundary. The two CIA arrays
/// use CIA1 A/B followed by CIA2 A/B.
/// 2026-11-27, ac-c64-native-cia1-input-restore. Carry the matrix and digital input masks.
/// </summary>
internal sealed record C64NativeSnapshotDevices(
    C64NativeVicContinuation Video, ImmutableArray<ulong> CiaTimerClocks,
    ImmutableArray<ushort> CiaTimerPipelines, byte SidBusValue, uint SidBusLifetime, ImmutableArray<byte> ColorRam,
    C64NativeReuContinuation? Reu = null, C64NativeTapeContinuation? Tape = null,
    ImmutableArray<C64NativeCiaSerialContinuation> CiaSerial = default,
    ImmutableArray<C64NativeCiaInterruptContinuation> CiaInterrupts = default,
    ImmutableArray<C64NativeCiaTodContinuation> CiaTod = default,
    SidNativeSnapshotState? Sid = null,
    ImmutableArray<C64Native1541CpuContinuation> DriveCpus = default,
    C64NativeCia1Input? Cia1Input = null, C64NativeTapePort? TapePort = null,
    ImmutableArray<C64NativeCiaPortB> CiaPortB = default, C64NativeMemoryExpansion? MemoryExpansion = null,
    C64NativeProcessorPort? ProcessorPort = null);
