using ViceSharp.Protocol;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Contains the original payload attachment and boot observations.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-05; no filesystem or UI implementation is exposed.</remarks>
internal interface IXboxLaunchProbe
{
    /// <summary>Gets the independent scripted or actual Xbox launcher.</summary>
    IGameLauncher Launcher { get; }
    /// <summary>Gets the original session attachment observation.</summary>
    (MediaSlot Slot, string Name, byte[] Payload)? Attached { get; }
    /// <summary>Gets the original disk autostart call count.</summary>
    int AutostartCalls { get; }
    /// <summary>Gets the original cartridge cold-reset call count.</summary>
    int ColdResetCalls { get; }
}
