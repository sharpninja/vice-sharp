using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, ac-c64-native-cia1-input-restore. Eight keyboard rows and the two effective digital joystick masks.</summary>
internal sealed record C64NativeCia1Input(ImmutableArray<byte> Rows, byte Port1, byte Port2);
