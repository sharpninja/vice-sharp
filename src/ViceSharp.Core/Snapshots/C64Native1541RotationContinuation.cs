using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
/// Native live rotation and media-transition timing as installed at the pause.
/// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Keep the physical write latch and motor inputs.
/// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Keep the installed complex read circuit.
/// </summary>
internal sealed record C64Native1541RotationContinuation(ulong Clock, uint Accumulator, int Frequency,
    int SpeedZone, int BitCount, uint ReadShift, byte WriteShift, bool ComplexMode,
    ulong AttachClock, ulong DetachClock, ulong AttachDetachClock, int Rpm, int WobbleFactor, byte WriteLatch,
    C64Native1541ReferenceCircuit Circuit);
