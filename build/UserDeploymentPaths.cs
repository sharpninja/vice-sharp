using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ViceSharp.Build.Packaging;

/// <summary>TR-BUILD-001 / TR-PLAT-001: user-owned Linux desktop installation paths.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record UserDeploymentPaths(string UserHome, string DataHome)
{
    internal string InstallRoot => Path.Combine(DataHome, "vicesharp");
    internal string Releases => Path.Combine(InstallRoot, "releases");
    internal string Current => Path.Combine(InstallRoot, "current");
    internal string Launcher => Path.Combine(UserHome, ".local", "bin", "vicesharp");
    internal string Desktop => Path.Combine(DataHome, "applications", "vicesharp.desktop");
    internal string Icon => Path.Combine(DataHome, "icons", "hicolor", "scalable", "apps", "vicesharp.svg");
}
