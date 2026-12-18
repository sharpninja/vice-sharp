using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ViceSharp.Build.Packaging;

/// <summary>One fully published, retained application release.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal sealed record UserDeploymentResult(string ReleasePath, UserDeploymentPaths Paths);
