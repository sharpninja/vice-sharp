using ViceSharp.Protocol;
using ViceSharp.Library.ViewModels;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Owns the original payload media and launcher-session scenario.</summary>
/// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-05; unit media is in memory with relative names, actual byte writes are integration-only.</remarks>
internal interface IXboxPayloadFixture : IDisposable
{
    /// <summary>Prepares the original disk or cartridge fixture.</summary>
    /// <param name="fileName">The original b.d64 or w.crt name.</param>
    /// <param name="payload">The original five input bytes.</param>
    /// <param name="kind">The original media kind.</param>
    /// <param name="cancellationToken">The original test cancellation input.</param>
    /// <returns>The corresponding game with relative or actual integration path.</returns>
    Task<AcquiredGame> CreateMediaAsync(string fileName, byte[] payload, MediaKind kind, CancellationToken cancellationToken);
    /// <summary>Creates a new launcher and independently observable session.</summary>
    /// <param name="attachResult">The existing scripted session result.</param>
    /// <returns>The launcher/session observation pair.</returns>
    IXboxLaunchProbe CreateLauncher(bool attachResult = true);
}
