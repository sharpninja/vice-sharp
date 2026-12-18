using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export.
/// The paused drive CPU and bus data together with VICE's independent clock schedule and physical RAM.
/// 2026-11-27, ac-c64-native-c1541-mechanism-export. Carry the mechanism installed at the same drive clock.
/// </summary>
internal sealed record C64Native1541CpuContinuation(int Unit, ulong Clock, ushort Pc, byte A, byte X, byte Y,
    byte S, byte P, byte LastData, ulong LastHost, ulong StopClock, ushort Fraction, ulong Excess,
    uint LastOpcodeInfo, uint SyncFactor, ulong IrqClock, ulong NmiClock, uint PendingInterrupts,
    ImmutableArray<byte> Ram, ImmutableArray<NativeViaContinuation> Vias,
    C64Native1541MechanismContinuation? Mechanism = null);
