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

/// <summary>Preserved SidebarTab declaration used by the existing desktop ViewModel.</summary>
/// <remarks>2026-12-12, FR-SIDEBARUI-001/ac-3: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
public enum SidebarTab
{
    Peripherals,
    Settings,
    Monitor,
    History,

    /// <summary>PLAN-ROMM-001: the RomM game library tab.</summary>
    Library,

    /// <summary>PLAN-ROMM-001: the RomM list-management tab.</summary>
    Lists,

    /// <summary>PLAN-ROMM-001: the CSDb discovery tab.</summary>
    CsdbDiscovery,
}
