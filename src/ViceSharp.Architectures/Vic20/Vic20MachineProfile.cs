using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;

namespace ViceSharp.Architectures.Vic20;

/// <summary>
/// Concrete VIC-20 machine model profile (PAL/NTSC, clocks, ROMs, default 1540 drive).
/// </summary>
/// <remarks>
/// FR-PRF-005, FR-VIC20-001, FR-VIC20-006.
/// Clocks match VICE <c>vic20.h</c>: PAL 1108405/71/312, NTSC 1022727/65/261.
/// </remarks>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record Vic20MachineProfile(
    string Id,
    string DisplayName,
    IReadOnlyList<string> Aliases,
    long NominalClockHz,
    VideoStandard VideoStandard,
    int CyclesPerLine,
    int RasterLines,
    Vic20VicModel Vic,
    string RomSet,
    string BasicRomName = Vic20ViceRomNames.Basic,
    string KernalRomName = Vic20ViceRomNames.KernalPal,
    string CharacterRomName = Vic20ViceRomNames.Character,
    bool KeyboardEnabled = true,
    bool CartridgeBootExpected = false,
    DriveModel DefaultDriveModel = DriveModel.C1540,
    string DefaultDriveDosRomName = C1541ViceRomNames.Dos1540,
    Vic20Expansion Expansion = Vic20Expansion.Unexpanded,
    Vic20SystemCoreDefinition? CoreDefinition = null) : IMachineProfile
{
    public string Family => "xvic";

    public double RefreshRateHz => NominalClockHz / (double)(CyclesPerLine * RasterLines);

    /// <summary>Exposes VIC-I model through the shared profile string used by C64 as VicIIModel.</summary>
    public string VicIIModel => Vic.ToString();

    /// <summary>VIC-20 has no SID; empty marker for shared profile surface.</summary>
    public string SidModel => "None";

    public string BoardModel => Expansion == Vic20Expansion.Unexpanded
        ? "Unexpanded"
        : $"Exp{(int)Expansion}K";

    public ISystemCoreDefinition SystemCore { get; } =
        CoreDefinition ?? Vic20SystemCoreDefinition.Unexpanded(DefaultDriveModel, DefaultDriveDosRomName);
}
