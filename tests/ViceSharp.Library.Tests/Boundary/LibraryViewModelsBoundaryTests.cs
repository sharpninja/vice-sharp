using FluentAssertions;
using ViceSharp.Library.ViewModels;
using Xunit;

namespace ViceSharp.Library.Tests.Boundary;

/// <summary>
/// FR-ROMM-PKG-001 (AC-PKG-03), TR-ROMM-BOUNDARY-001. Use case: the portable VM library must depend
/// on exactly ViceSharp.Protocol and hold NO HTTP / RomM.Client / engine / host / desktop-UI / WinRT
/// coupling, so it packs clean for nuget.org and both heads can consume it.
/// </summary>
/// <remarks>2026-12-13: Global best practice4.3/4.6. Preserve existing requirement documentation, case names, inputs, assertions, ordering and lifetimes while separating real filesystem/repository integration from isolated unit cases. No acceptance state changes.</remarks>
[Trait("Category", "Library")]
public sealed class LibraryViewModelsBoundaryTests
{

    /// <summary>
    /// AC-PKG-03, TR-ROMM-BOUNDARY-001: the compiled assembly references ViceSharp.Protocol and
    /// carries no HTTP/RomM/engine/host/UI metadata reference.
    /// </summary>
    [Fact]
    [Trait("AC", "AC-PKG-03")]
    public void Assembly_ReferencesNoHttpEngineOrUi()
    {
        var referenced = typeof(MediaExtensionMap).Assembly
            .GetReferencedAssemblies()
            .Select(n => n.Name ?? string.Empty)
            .ToArray();

        referenced.Should().Contain("ViceSharp.Protocol");

        foreach (string forbidden in new[]
        {
            "ViceSharp.Core", "ViceSharp.Chips", "ViceSharp.Architectures",
            "ViceSharp.Host", "ViceSharp.Hosting", "ViceSharp.Avalonia", "System.Net.Http",
        })
        {
            referenced.Should().NotContain(forbidden);
        }

        referenced.Should().NotContain(n =>
            n.StartsWith("RomM", StringComparison.Ordinal)
            || n.StartsWith("Grpc", StringComparison.Ordinal)
            || n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || n.StartsWith("Avalonia", StringComparison.Ordinal)
            || n.StartsWith("Microsoft.Windows", StringComparison.Ordinal)
            || n.StartsWith("Microsoft.UI", StringComparison.Ordinal));
    }
}
