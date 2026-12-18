using System.ComponentModel;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Exposes original attachment and observable-status assertions without constructing a platform store.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-06/07; real adapters forward the original PropertyChanged event directly.</remarks>
internal interface ILaunchBoundarySubject : INotifyPropertyChanged
{
    /// <summary>Gets the original status observation.</summary>
    string Status { get; }
    /// <summary>Runs the original attachment action.</summary>
    /// <param name="autostart">The original theory value.</param>
    /// <param name="cancellationToken">The original test cancellation input.</param>
    /// <returns>The original launch outcome.</returns>
    Task<LaunchOutcome> AttachAsync(bool autostart, CancellationToken cancellationToken);
}
