using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;

/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record C64MachineProfile(
    string Id,
    string DisplayName,
    IReadOnlyList<string> Aliases,
    long NominalClockHz,
    VideoStandard VideoStandard,
    int CyclesPerLine,
    int RasterLines,
    C64VicIIModel VicII,
    C64SidModel Sid,
    C64BoardModel Board,
    string RomSet,
    string BasicRomName = C64ViceRomNames.Basic,
    string KernalRomName = C64ViceRomNames.KernalRev3,
    string CharacterRomName = C64ViceRomNames.Character,
    bool KeyboardEnabled = true,
    bool CartridgeBootExpected = false,
    C64SystemCoreDefinition? CoreDefinition = null) : IMachineProfile
{
    public string Family => "x64sc";

    public double RefreshRateHz => NominalClockHz / (double)(CyclesPerLine * RasterLines);

    public string VicIIModel => VicII.ToString();

    public string SidModel => Sid.ToString();

    public string BoardModel => Board.ToString();

    /// <summary>
    /// 2026-11-26, FR-CIA-002 ac-02. Select the power source from pinned
    /// c64model.c:304–316. The SX-64 uses 60 Hz on either video standard.
    /// </summary>
    public int? CiaTodPowerFrequencyHz => Board == C64BoardModel.SX64 || VideoStandard == VideoStandard.Ntsc ? 60 : 50;

    private readonly C64SystemCoreDefinition _defaultSystemCore =
        C64SystemCoreDefinitions.ForProfile(Board, KeyboardEnabled, CartridgeBootExpected);

    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-composition. Honor typed core overrides
    /// when a provider copies a machine profile to configure its peripherals.
    /// </summary>
    public ISystemCoreDefinition SystemCore => CoreDefinition ?? _defaultSystemCore;
}
