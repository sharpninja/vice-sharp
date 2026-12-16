namespace ViceSharp.Avalonia.Persistence;

/// <summary>Durable user preferences (the Settings tab).</summary>
/// <remarks>2026-12-12, FR-CFG-001 ac-01. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed record PersistedSettings(
    double LimiterRatePercent,
    bool LimiterEnabled,
    string MachineProfileId,
    string Renderer,
    string DisplayScale,
    string CropMode,
    string AspectMode,
    string Palette,
    string AudioMode,
    string InputMode,
    string PrimaryJoystickPort,
    bool SwapJoystickPorts,
    string ResourceMode,
    int DockSide,
    string PacingStrategy = "VICE",
    double MasterVolumePercent = 100,
    bool Muted = false);
