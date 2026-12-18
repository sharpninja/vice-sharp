using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary.
/// Live REC state after VICE has loaded the cartridge and its REU1764 module.
/// </summary>
internal sealed record C64NativeReuContinuation(
    ImmutableArray<byte> Registers, ImmutableArray<byte> Ram, byte FloatingBus, bool IrqAsserted)
{
    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-reu-restore. Exact RAM length shared by native admission and REC apply.</summary>
    internal const int RamLength = Reu1764Controller.Capacity;
}
