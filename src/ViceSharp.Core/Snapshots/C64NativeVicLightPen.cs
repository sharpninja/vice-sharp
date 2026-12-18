using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, ac-c64-native-vic-light-pen. Loaded pin and beam fields after stock VIC-II undump.</summary>
internal readonly record struct C64NativeVicLightPen(ulong? TriggerClock, byte X, byte Y, byte Extra, bool Low, bool Triggered);
