using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, ac-c64-native-vic-raster-irq. Raw IRQ flags and programmed raster state from the paused VIC-II.</summary>
internal sealed record C64NativeRasterIrq(uint CompareLine, byte Status, bool Triggered);
