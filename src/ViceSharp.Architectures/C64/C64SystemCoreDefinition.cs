using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;

/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record C64SystemCoreDefinition(
    string Id,
    string DisplayName,
    C64BoardModel Board,
    C64PlaPolicy Pla,
    C64BusPolicy Bus,
    bool KeyboardMatrixConnected,
    bool TapePortConnected,
    bool IecBusConnected,
    bool Cia2Connected,
    bool CartridgeBootExpected,
    IReadOnlyDictionary<string, string>? Traits = null) : ISystemCoreDefinition
{
    public string Family => "x64sc";

    public string BoardPolicy => Board.ToString();

    public string AddressDecoderPolicy => Pla.ToString();

    public string BusPolicy => Bus.ToString();

    /// <summary>
    /// C64 REU trigger address from pinned VICE mainc64cpu.c STORE and STORE_DUMMY.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// </summary>
    public ushort? CpuDmaTriggerAddress => 0xFF00;

    /// <summary>
    /// 2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1 and
    /// TR-REU1764-C64-001 ac-composition. Select an optional expansion cartridge.
    /// </summary>
    public int? ExpansionCartridgeSelector { get; init; }

    /// <summary>
    /// Explicit VICE-compatible serial trap flags for the emulated virtual drives.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    public ushort RomTrapDriveMask { get; init; }

    /// <summary>
    /// Select the cycle-ordered C64 CPU and its machine control paths.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// </summary>
    public bool UseStagedCpu { get; init; }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Use the stock x64sc packed
    /// instruction view for the direct windows supplied by the board.
    /// </summary>
    public bool UsePackedInstructionFetch { get; init; }

    /// <summary>
    /// Optional initial x64sc random seed for deterministic startup and replay.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// </summary>
    public ulong? StartupRandomSeed { get; init; }

    IReadOnlyDictionary<string, string> ISystemCoreDefinition.Traits => Traits ?? EmptyTraits;

    private static readonly IReadOnlyDictionary<string, string> EmptyTraits =
        new Dictionary<string, string>(StringComparer.Ordinal);
}
