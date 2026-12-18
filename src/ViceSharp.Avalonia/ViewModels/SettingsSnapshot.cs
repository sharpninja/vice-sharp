using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Threading;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>Preserved SettingsSnapshot declaration used by the existing desktop ViewModel.</summary>
/// <remarks>2026-12-12, FR-CFG-001/ac-01: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
/// <param name="LimiterRatePercent">Preserved LimiterRatePercent value in the original constructor order.</param>
/// <param name="LimiterEnabled">Preserved LimiterEnabled value in the original constructor order.</param>
/// <param name="MachineProfileId">Preserved MachineProfileId value in the original constructor order.</param>
/// <param name="Renderer">Preserved Renderer value in the original constructor order.</param>
/// <param name="DisplayScale">Preserved DisplayScale value in the original constructor order.</param>
/// <param name="CropMode">Preserved CropMode value in the original constructor order.</param>
/// <param name="AspectMode">Preserved AspectMode value in the original constructor order.</param>
/// <param name="Palette">Preserved Palette value in the original constructor order.</param>
/// <param name="AudioMode">Preserved AudioMode value in the original constructor order.</param>
/// <param name="InputMode">Preserved InputMode value in the original constructor order.</param>
/// <param name="PrimaryJoystickPort">Preserved PrimaryJoystickPort value in the original constructor order.</param>
/// <param name="SwapJoystickPorts">Preserved SwapJoystickPorts value in the original constructor order.</param>
/// <param name="ResourceMode">Preserved ResourceMode value in the original constructor order.</param>
/// <param name="PacingStrategy">Preserved PacingStrategy value in the original constructor order.</param>
internal sealed record SettingsSnapshot(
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
    string PacingStrategy);
