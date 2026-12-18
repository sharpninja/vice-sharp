using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod. Paused TOD and its VICE power-phase state.</summary>
internal sealed record C64NativeCiaTodContinuation(
    ulong AlarmClock, ulong RandomState, int PowerTicks, int Period, uint Live, uint Alarm, uint Latch,
    int ClockHz, int PowerHz, int PowerPulse, byte Divider, bool Latched, bool Stopped);
