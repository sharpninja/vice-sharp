using System.Reflection;

namespace ViceSharp.Abstractions;

/// <summary>Resolves the running desktop executable's product version for its title.</summary>
/// <remarks>2026-12-18: FR-UI-001/desktop-title-semver keeps the declared package version independent of the SDK's informational source revision.</remarks>
public static class DesktopProductVersion
{
    /// <summary>Reads the exact product stamp, falling back to version information in legacy builds.</summary>
    public static string Read(Assembly assembly)
    {
        foreach (var metadata in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(metadata.Key, "ViceSharp.SemVer", StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(metadata.Value))
                return metadata.Value;
        }

        return FromInformationalVersion(assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString());
    }

    /// <summary>Formats legacy informational versions without their source metadata.</summary>
    public static string FromInformationalVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return "0.0.0";

        var plus = version.IndexOf('+');
        return plus < 0 ? version : version[..plus];
    }
}
