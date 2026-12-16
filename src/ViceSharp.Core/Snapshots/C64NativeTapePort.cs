using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, ac-c64-native-tape-port-selection. Selector and empty transport from the loaded stock runtime.
/// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Preserve both empty transport clocks.
/// </summary>
internal sealed record C64NativeTapePort(bool Active, int Device, bool Motor, int EmptyMode,
    DatasetteMotorTiming EmptyTiming = default, ulong LastWriteClock = 0, bool LastWriteHigh = true)
{
    internal const int None = 0;
    internal const int Datasette = 1;
}
