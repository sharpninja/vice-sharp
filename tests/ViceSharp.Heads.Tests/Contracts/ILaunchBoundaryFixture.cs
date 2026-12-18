using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Owns the controlled boundary collaborators and original observation lifetime.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-06/07 and existing recents recovery context. Temp directories and actual VM setup are integration-only.</remarks>
internal interface ILaunchBoundaryFixture : IDisposable
{
    /// <summary>Gets the isolated subject or forwarding production adapter.</summary>
    ILaunchBoundarySubject Subject { get; }
    /// <summary>Gets or sets the existing scripted attachment failure.</summary>
    Exception? TargetFailure { get; set; }
    /// <summary>Gets or sets the existing scripted postlaunch recents failure.</summary>
    Exception? RecentsFailure { get; set; }
    /// <summary>Gets the existing recents-load call observation.</summary>
    int RecentsLoadCalls { get; }
    /// <summary>Gets the actual or scripted last attachment path.</summary>
    string? LastPath { get; }
    /// <summary>Gets or sets the existing browse selection.</summary>
    RomTile? SelectedTile { get; set; }
    /// <summary>Gets the original second.t64 retry fixture.</summary>
    RomTile Second { get; }
}
