using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary and ac-c64-native-tape-zero-gap.
/// C64 datasette state after native TAP attachment, including the complete loaded file.
/// </summary>
internal sealed record C64NativeTapeContinuation(
    int Mode, bool Motor, bool AlarmPending, ulong AlarmClock, ulong MotorStopClock, ulong LastWriteClock,
    ulong PendingGap, ulong ElapsedGap, int Direction, int Position, int ZeroGapDelay, ImmutableArray<byte> Image,
    bool LastWriteHigh = true, bool ReadOnly = false);
