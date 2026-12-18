using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Tape;

namespace ViceSharp.Core;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop.
/// Absolute transport clocks in the owning board's clock domain. A zero stop and null alarm are inactive.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct DatasetteMotorTiming(ulong StopClock, ulong? AlarmClock);
