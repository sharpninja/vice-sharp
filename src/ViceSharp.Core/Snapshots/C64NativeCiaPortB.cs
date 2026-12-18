using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, ac-c64-native-cia-portb-output. Loaded timer pins and last driven Port B.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct C64NativeCiaPortB(byte Toggles, byte Pulses, byte Published);
