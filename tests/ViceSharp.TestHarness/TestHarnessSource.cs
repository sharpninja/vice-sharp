
namespace ViceSharp.TestHarness;

/// <summary>
/// Locates the source for test cases that verify repository files or launch
/// a companion executable from the checkout.
/// 2026-11-26, TR-VICE-ORACLE-001 ac-02/ac-04. Resolve the execution host's
/// checkout when binaries were built on a different host.
/// </summary>
/// <remarks>2026-12-12: TR-VICE-ORACLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal static class TestHarnessSource
{
    /// <summary>
    /// Find the test project from the executing output or its repository root.
    /// 2026-12-13, TR-VICE-ORACLE-001/ac-02/ac-04: no recorded build path or assembly metadata is used.
    /// </summary>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-VICE-ORACLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    internal static string FindDirectory()
    {
        const string projectName = "ViceSharp.TestHarness.csproj";
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, projectName)))
                return directory.FullName;
            if (File.Exists(Path.Combine(directory.FullName, "ViceSharp.slnx")))
            {
                var sourceDirectory = Path.Combine(directory.FullName, "tests", "ViceSharp.TestHarness");
                if (File.Exists(Path.Combine(sourceDirectory, projectName)))
                    return sourceDirectory;
            }
        }
        throw new InvalidOperationException("Unable to locate ViceSharp.TestHarness.csproj on the execution host.");
    }
}
