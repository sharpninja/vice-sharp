using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;

namespace ViceSharp.Library.Tests.Browse;

/// <summary>A settable <see cref="ICurrentMachineProvider"/> that can raise its change event.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed class FakeMachineProvider : ICurrentMachineProvider
{
    public string Slug { get; set; } = "c64";

    public string GetActivePlatformSlug() => Slug;

    public event EventHandler? PlatformChanged;

    public void Raise() => PlatformChanged?.Invoke(this, EventArgs.Empty);
}
