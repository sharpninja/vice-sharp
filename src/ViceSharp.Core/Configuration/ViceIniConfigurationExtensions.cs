using Microsoft.Extensions.Configuration;

namespace ViceSharp.Core.Configuration;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>Builder extension for adding a VICE INI file as a configuration source.</summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-CFG-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class ViceIniConfigurationExtensions
{
    public static IConfigurationBuilder AddViceIni(this IConfigurationBuilder builder, string filePath, bool optional = true)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return builder.Add(new ViceIniConfigurationSource { FilePath = filePath, Optional = optional });
    }
}
