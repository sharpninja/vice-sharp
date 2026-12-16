namespace ViceSharp.Build.Tests;

/// <summary>Resolves the checkout explicitly configured for build integration tests.</summary>
/// <remarks>2026-12-13: Remove compiled source-root metadata and the working-directory fallback. Nuke supplies VICESHARP_BUILD_REPOSITORY_ROOT only to the integration process. Build-tool maintenance has no new product AC.</remarks>
/// <remarks>2026-12-13: Analyzer maintenance explicitly preserves the original null parameter name for this parameterless environment-root resolver. Build-tool operation has no product AC.</remarks>
internal static class RepoPaths
{
    /// <summary>Gets the validated runtime checkout root for integration fixtures.</summary>
    /// <exception cref="InvalidOperationException">The integration root is not configured.</exception>
    /// <exception cref="ArgumentException">The configured root is not fully qualified.</exception>
    /// <exception cref="DirectoryNotFoundException">The configured root does not contain the required checkout files.</exception>
    public static string Root { get; } = ResolveRoot();

    /// <summary>Validates the explicit runtime checkout root without a source or current-directory fallback.</summary>
    /// <returns>The fully qualified configured checkout root.</returns>
    /// <exception cref="InvalidOperationException">The integration root is not configured.</exception>
    /// <exception cref="ArgumentException">The configured root is not fully qualified.</exception>
    /// <exception cref="DirectoryNotFoundException">The configured root does not contain the required checkout files.</exception>
    private static string ResolveRoot()
    {
        string? configured = Environment.GetEnvironmentVariable("VICESHARP_BUILD_REPOSITORY_ROOT");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Build integration tests require VICESHARP_BUILD_REPOSITORY_ROOT from the Nuke BuildTest target.");
        if (!Path.IsPathFullyQualified(configured))
            throw new ArgumentException("VICESHARP_BUILD_REPOSITORY_ROOT must be fully qualified.", paramName: null);

        string root = Path.GetFullPath(configured);
        if (!System.IO.File.Exists(Path.Combine(root, "ViceSharp.slnx"))
            || !System.IO.File.Exists(Path.Combine(root, "build", "_build.csproj")))
            throw new DirectoryNotFoundException($"Configured build integration root is not a checkout: '{root}'.");

        return root;
    }

    /// <summary>Combines an integration fixture's relative file name with the configured root.</summary>
    /// <param name="relative">The checkout-relative fixture file name.</param>
    /// <returns>The file name beneath the configured checkout root.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="relative"/> is null.</exception>
    public static string File(string relative) => Path.Combine(Root, relative);
}
