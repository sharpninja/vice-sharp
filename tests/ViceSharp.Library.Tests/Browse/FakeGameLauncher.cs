using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;

namespace ViceSharp.Library.Tests.Browse;

/// <summary>An <see cref="IGameLauncher"/> that records each launch.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeGameLauncher : IGameLauncher
{
    public sealed record Call(AcquiredGame Game, MediaSlot Slot, bool Autostart);

    public List<Call> Calls { get; } = new();

    public Task<LaunchOutcome> LaunchAsync(
        AcquiredGame game,
        MediaSlot slot,
        bool autostart,
        CancellationToken cancellationToken = default)
    {
        Calls.Add(new Call(game, slot, autostart));
        return Task.FromResult(new LaunchOutcome(true, "Ready"));
    }
}
