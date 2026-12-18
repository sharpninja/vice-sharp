namespace ViceSharp.Library.Tests;

/// <summary>Locates the copied repository for actual source/configuration integration checks.</summary>
/// <remarks>2026-12-13: Global best practice4.3/4.6. Resolve runtime ancestry only inside the integration assembly; no embedded machine root or unit-test locator.</remarks>
internal static class RepoPaths
{
    /// <summary>The repository root found above the integration test binary directory.</summary>
    public static string Root { get; } = ResolveRoot();

    /// <summary>Finds the original repository structure above the running integration assembly.</summary>
    /// <returns>The discovered repository directory.</returns>
    /// <exception cref="DirectoryNotFoundException">No copied repository is an ancestor of the test assembly.</exception>
    private static string ResolveRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (global::System.IO.File.Exists(Path.Combine(directory.FullName, "ViceSharp.slnx"))
                && global::System.IO.File.Exists(Path.Combine(directory.FullName, "src", "ViceSharp.Library.ViewModels", "ViceSharp.Library.ViewModels.csproj")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("The integration test assembly must be below the copied ViceSharp repository.");
    }

    /// <summary>Resolves a repository-relative integration input.</summary>
    /// <param name="relative">The relative input path.</param>
    /// <returns>The path under the discovered integration repository.</returns>
    public static string File(string relative) => Path.Combine(Root, relative);
}