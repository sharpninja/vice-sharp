using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-readout. Pinned C64MEMHACKS device selectors.</summary>
internal enum C64MemoryExpansionKind : byte
{
    C64_256K = 1,
    Plus60K = 2,
    Plus256K = 3,
}
