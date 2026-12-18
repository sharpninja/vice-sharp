using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
/// The live reference phase, divider and flux circuitry of the head.
/// </summary>
internal sealed record C64Native1541ReferenceCircuit(ulong Lead, uint Index, uint NoFluxCounter, uint NoiseState,
    int Ue7Reload, int Ue7, int Uf4, int SoDelay, int FilterCounter, int FilterState, int PreviousFilterState,
    int WriteFlux);
