namespace ViceSharp.Abstractions;

/// <summary>
/// Describes board-level machine policy applied by the architecture builder.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from ISystemCore.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface ISystemCoreDefinition
{
    /// <summary>Stable definition identifier used by profiles and tests.</summary>
    string Id { get; }

    /// <summary>Human-readable core name.</summary>
    string DisplayName { get; }

    /// <summary>Emulator family this system core belongs to.</summary>
    string Family { get; }

    /// <summary>Board wiring policy selected by the machine variant.</summary>
    string BoardPolicy { get; }

    /// <summary>Address decoding or PLA policy selected by the machine variant.</summary>
    string AddressDecoderPolicy { get; }

    /// <summary>Shared bus arbitration and contention policy selected by the machine variant.</summary>
    string BusPolicy { get; }

    /// <summary>
    /// Optional address that triggers a DMA device after a CPU write.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// The machine supplies this bus parameter when its expansion hardware defines a trigger.
    /// </summary>
    ushort? CpuDmaTriggerAddress => null;

    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-composition. Optional native selector
    /// for a cartridge expansion. The selected machine family resolves it.
    /// </summary>
    int? ExpansionCartridgeSelector => null;

    /// <summary>
    /// Optional serial ROM trap enable flags. Bit n selects virtual drive n (8 through 11).
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    ushort RomTrapDriveMask => 0;

    /// <summary>
    /// Select the staged cycle CPU at machine construction.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// </summary>
    bool UseStagedCpu => false;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Enable stock translated
    /// instruction fetch on a staged core with a compatible board map.
    /// </summary>
    bool UsePackedInstructionFetch => false;

    /// <summary>
    /// Optional explicit startup seed for the configured VICE board random stream.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Supply the recorded value
    /// for from-reset replay, including a valid seed of zero.
    /// </summary>
    ulong? StartupRandomSeed => null;

    /// <summary>True when the core connects the normal keyboard matrix to machine I/O.</summary>
    bool KeyboardMatrixConnected { get; }

    /// <summary>True when the core connects a datasette cassette port to machine I/O.</summary>
    bool TapePortConnected { get; }

    /// <summary>True when the core connects the IEC serial bus to machine I/O.</summary>
    bool IecBusConnected { get; }

    /// <summary>True when the core connects the second CIA to machine I/O.</summary>
    bool Cia2Connected { get; }

    /// <summary>True when the model normally requires cartridge boot wiring.</summary>
    bool CartridgeBootExpected { get; }

    /// <summary>Additional named policy traits for architecture-specific behavior.</summary>
    IReadOnlyDictionary<string, string> Traits { get; }
}
