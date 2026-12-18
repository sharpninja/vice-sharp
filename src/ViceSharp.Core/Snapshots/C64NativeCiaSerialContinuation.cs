using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. The paused SDR and its remaining half-edges, in CIA index order.</summary>
internal sealed record C64NativeCiaSerialContinuation(
    ulong? AlarmClock, uint Delay, int HalfEdges, ushort Shifter, byte Sdr,
    bool Buffered, bool CntOutput, bool ForceFinish, bool SpInput, bool CntInput);
