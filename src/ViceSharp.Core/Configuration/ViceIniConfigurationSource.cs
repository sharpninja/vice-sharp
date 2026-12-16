using Microsoft.Extensions.Configuration;

namespace ViceSharp.Core.Configuration;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// IConfiguration source backed by a Classic VICE INI file. Resources are
/// exposed as <c>Section:Resource</c> configuration keys (e.g.
/// <c>C64SC:VICIIModel</c>). The matching provider also writes changes back
/// through <see cref="ViceIniDocument"/> (read-modify-write), preserving the
/// file's unknown resources and value quoting.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-CFG-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class ViceIniConfigurationSource : IConfigurationSource
{
    public required string FilePath { get; init; }

    /// <summary>When true (default) a missing file yields empty configuration instead of throwing.</summary>
    public bool Optional { get; init; } = true;

    public IConfigurationProvider Build(IConfigurationBuilder builder) => new ViceIniConfigurationProvider(this);
}
