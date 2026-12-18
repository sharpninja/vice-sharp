using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, ac-c64-native-memhacks-readout. Detached expansion RAM plus
/// logical CPU/PIA registers and independent physical video mappings.
/// A PHI1 or PHI2 video offset of -1 keeps that phase on base C64 RAM.
/// </summary>
internal sealed record C64NativeMemoryExpansion(C64MemoryExpansionKind Kind, ushort IoBase,
    byte Register, byte CiaBank, byte VideoBank, byte LowBank, byte HighBank, bool WriteProtected,
    int VideoPhi1Base, int VideoPhi2Base, ImmutableArray<byte> PiaRegisters, ImmutableArray<byte> CpuSegments,
    ImmutableArray<byte> Ram);
