namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record DisplaySettingsDto(
    string Renderer = "host",
    string Palette = "default",
    bool ShowBorder = true,
    bool MaintainAspectRatio = true,
    string Scale = "2x",
    string CropMode = "visible-area",
    string AspectMode = "vice-pixel-aspect",
    string PaletteRgb = "");
