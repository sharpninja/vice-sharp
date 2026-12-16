using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-28, ac-c64-native-port-charge. Keep the post-PLA output history and both stock charge timers.</summary>
internal readonly record struct C64NativeProcessorPort(byte OutputHistory,
    C64ProcessorPortCharge.PinCharge Pin6, C64ProcessorPortCharge.PinCharge Pin7);
