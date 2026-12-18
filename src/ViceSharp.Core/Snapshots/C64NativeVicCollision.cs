using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, ac-c64-native-vic-collision-latches. Loaded collision masks and the register whose clear is pending.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct C64NativeVicCollision(byte Sprite, byte Background, byte PendingClear);
