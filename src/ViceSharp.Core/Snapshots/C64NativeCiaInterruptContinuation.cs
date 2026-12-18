using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
/// Paused IFR stages in absolute native clocks, with independent physical line state.
/// </summary>
internal sealed record C64NativeCiaInterruptContinuation(
    ulong NextClock, ulong? LastRead, ulong? IdleAlarm, uint Delay, byte AckFlags, byte NewFlags, bool LineAsserted);
