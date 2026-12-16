using System.Globalization;
using System.Xml.Linq;
using Nuke.Common;
using Nuke.Common.Tools.DotNet;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

/// <remarks>
/// 2026-12-12: Implements the operator's Linux-build, SSH-copy and prebuilt Windows
/// execution instructions. This is validation tooling with no product acceptance criteria.
/// </remarks>
partial class Build
{
    /// <summary>Fresh local directory receiving Windows validation binaries.</summary>
    [Parameter("Fresh local output directory for Windows desktop validation inputs")]
    readonly string DesktopValidationOutput = null!;

    /// <summary>Copied repository path used by the Windows test process.</summary>
    [Parameter("Copied repository root on C:/ or E:/ for Windows validation")]
    readonly string DesktopValidationExecutionRoot = null!;

    /// <summary>Already built test assembly to execute without project evaluation.</summary>
    [Parameter("Prebuilt test DLL to execute without building or restoring")]
    readonly string PrebuiltTestAssembly = null!;

    /// <summary>Explicit test filter for the requested desktop scope.</summary>
    [Parameter("Explicit filter for the prebuilt desktop test assembly")]
    readonly string PrebuiltTestFilter = null!;

    /// <summary>Comma-separated method identities that must occur in the retained TRX.</summary>
    [Parameter("Required fully qualified test methods, separated by commas")]
    readonly string PrebuiltRequiredMethods = null!;

    /// <summary>Optional exact selected-case denominator, when supplied by the caller.</summary>
    [Parameter("Expected prebuilt test-case count, or zero to retain the discovered count")]
    readonly int PrebuiltExpectedCases;

    /// <summary>Fresh result directory, on a permitted Windows scratch volume.</summary>
    [Parameter("Fresh result directory for the prebuilt desktop test run")]
    readonly string PrebuiltTestOutput = null!;

    /// <summary>Builds Windows desktop test inputs and the portable Nuke runner on Linux.</summary>
    /// <remarks>2026-12-12: Operational verification of the requested cross-host execution route; no deployment or packaging.</remarks>
    Target PrepareDesktopValidation => _ => _
        .Description("Build Windows desktop validation inputs locally for copying to Windows")
        .Executes(PrepareWindowsDesktopInputs);

    /// <summary>Runs an existing test DLL and retains every selected outcome without compiling.</summary>
    /// <remarks>2026-12-12: Executes copied validation inputs without project restore or build.</remarks>
    Target RunPrebuiltTests => _ => _
        .Description("Run an explicit prebuilt desktop test scope without building or restoring")
        .Executes(RunExistingDesktopTests);

    /// <summary>Builds isolated win-x64 outputs for the copied validation packet.</summary>
    /// <exception cref="ArgumentException">A required output or execution path is absent or unsupported.</exception>
    /// <exception cref="InvalidOperationException">A required Nuke option is absent.</exception>
    /// <exception cref="IOException">The requested output already exists.</exception>
    /// <exception cref="PlatformNotSupportedException">The cross-host preparation is requested outside Linux.</exception>
    /// <remarks>2026-12-12: Preserve ordinary output directories and local metadata defaults; explicitly bind Library and Harness source metadata to the copied Windows root.</remarks>
    /// <remarks>2026-12-13: Honor the operator's unit-test path correction by removing machine-specific source and requirements metadata overrides; include the separate local Library integration assembly.</remarks>
    /// <remarks>2026-12-13: Global rule 4.3. Prepare six distinct Windows test outputs including Heads integration, preserving existing scratch guards, PathMap and DLL-only execution. No new product AC.</remarks>
    private void PrepareWindowsDesktopInputs()
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("Prepare the Windows desktop validation inputs on Linux, then copy them for execution.");
        RequireValidationSetting(DesktopValidationOutput, nameof(DesktopValidationOutput));
        RequireValidationSetting(DesktopValidationExecutionRoot, nameof(DesktopValidationExecutionRoot));
        var executionRoot = DesktopValidationExecutionRoot.Replace('\\', '/').TrimEnd('/');
        RequireWindowsScratchPath(executionRoot);
        var output = Path.GetFullPath(DesktopValidationOutput);
        if (Directory.Exists(output) || File.Exists(output))
            throw new IOException($"Validation output must be fresh: {output}");
        Directory.CreateDirectory(output);
        string[] projects = ["ViceSharp.Heads.Tests", "ViceSharp.Heads.IntegrationTests", "ViceSharp.Library.Tests",
            "ViceSharp.Library.IntegrationTests", "ViceSharp.TestHarness", "ViceSharp.Host.IntegrationTests"];
        foreach (var project in projects)
        {
            DotNetBuild(s => s.SetProjectFile(RootDirectory / "tests" / project / $"{project}.csproj")
                .SetConfiguration(Configuration).SetRuntime("win-x64")
                .SetOutputDirectory(Path.Combine(output, project))
                .SetProperty("SelfContained", "false")
                .SetProperty("PathMap", $"{RootDirectory}={executionRoot}"));
        }
        DotNetBuild(s => s.SetProjectFile(RootDirectory / "build" / "_build.csproj")
            .SetConfiguration("Debug").SetRuntime("win-x64")
            .SetOutputDirectory(Path.Combine(output, "runner"))
            .SetProperty("SelfContained", "false")
            .SetProperty("PathMap", $"{RootDirectory}={executionRoot}"));
    }

    /// <summary>Checks the operator-selected Windows scratch volume without assuming the local host OS.</summary>
    /// <param name="path">The Windows path, normalized to forward slashes.</param>
    /// <exception cref="ArgumentException">The path is outside C: or E:.</exception>
    /// <remarks>2026-12-12: Honor the explicit instruction to keep temporary Windows output off F:.</remarks>
    private static void RequireWindowsScratchPath(string path)
    {
        if (!path.StartsWith("C:/", StringComparison.OrdinalIgnoreCase)
            && !path.StartsWith("E:/", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Windows validation scratch must use C:/ or E:/.", nameof(path));
    }

    /// <summary>Checks a Nuke configuration value without treating a field name as a method parameter.</summary>
    /// <param name="value">The supplied option value.</param>
    /// <param name="option">The option's actual name.</param>
    /// <exception cref="InvalidOperationException">The named option is absent or blank.</exception>
    /// <remarks>2026-12-12: Keep configuration errors distinct from method argument validation.</remarks>
    private static void RequireValidationSetting(string? value, string option)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"The {option} option must be supplied.");
    }

    /// <summary>Runs a DLL directly through the test runner, retaining diagnostic and hang evidence.</summary>
    /// <exception cref="InvalidOperationException">A required assembly, filter, method list or result path is absent.</exception>
    /// <exception cref="FileNotFoundException">The prebuilt test assembly is missing.</exception>
    /// <exception cref="IOException">The result directory already exists.</exception>
    /// <remarks>2026-12-12: No project, build, restore, installation or source cleanup occurs here.</remarks>
    private void RunExistingDesktopTests()
    {
        RequireValidationSetting(PrebuiltTestAssembly, nameof(PrebuiltTestAssembly));
        RequireValidationSetting(PrebuiltTestFilter, nameof(PrebuiltTestFilter));
        RequireValidationSetting(PrebuiltRequiredMethods, nameof(PrebuiltRequiredMethods));
        RequireValidationSetting(PrebuiltTestOutput, nameof(PrebuiltTestOutput));
        var assembly = Path.GetFullPath(PrebuiltTestAssembly);
        var results = Path.GetFullPath(PrebuiltTestOutput);
        if (!File.Exists(assembly))
            throw new FileNotFoundException("The prebuilt test assembly does not exist.", assembly);
        if (OperatingSystem.IsWindows())
        {
            RequireWindowsScratchPath(results.Replace('\\', '/'));
            RequireWindowsScratchPath(RootDirectory.ToString().Replace('\\', '/'));
        }
        if (Directory.Exists(results) || File.Exists(results))
            throw new IOException($"Test output must be fresh: {results}");
        Directory.CreateDirectory(results);
        var audit = Path.Combine(results, "native-load.log");
        File.WriteAllText(audit, string.Empty);
        var previousAudit = Environment.GetEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG");
        var previousMocks = Environment.GetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS");
        try
        {
            Environment.SetEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", audit);
            Environment.SetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS", RommContractMocks ? "1" : null);
            DotNetTest(s => s.SetProjectFile(assembly).SetNoBuild(true).SetNoRestore(true)
                .SetResultsDirectory(results).SetLoggers("trx;LogFileName=prebuilt.trx")
                .SetFilter(PrebuiltTestFilter).SetDiagnosticsFile(Path.Combine(results, "vstest-diag.log"))
                .SetBlameHang(true).SetBlameHangTimeout("2m"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", previousAudit);
            Environment.SetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS", previousMocks);
        }
        VerifyPrebuiltDesktopResults(Path.Combine(results, "prebuilt.trx"), audit);
    }

    /// <summary>Requires passing selected cases, every named method and no native VICE load.</summary>
    /// <param name="trx">The raw test-run receipt.</param>
    /// <param name="audit">The raw native-load audit log.</param>
    /// <exception cref="InvalidOperationException">A required case, method or audit condition fails.</exception>
    /// <remarks>2026-12-12: Preserve raw receipts and reject missing, failed or skipped selected cases.</remarks>
    private void VerifyPrebuiltDesktopResults(string trx, string audit)
    {
        var document = XDocument.Load(trx);
        var counters = document.Descendants().Single(x => string.Equals(x.Name.LocalName, "Counters", StringComparison.Ordinal));
        var total = int.Parse(counters.Attribute("total")!.Value, CultureInfo.InvariantCulture);
        var passed = int.Parse(counters.Attribute("passed")!.Value, CultureInfo.InvariantCulture);
        var rows = document.Descendants().Where(x => string.Equals(x.Name.LocalName, "UnitTestResult", StringComparison.Ordinal)).ToArray();
        var observed = document.Descendants().Where(x => string.Equals(x.Name.LocalName, "TestMethod", StringComparison.Ordinal))
            .Select(x => $"{x.Attribute("className")!.Value}.{x.Attribute("name")!.Value}").ToHashSet(StringComparer.Ordinal);
        var required = PrebuiltRequiredMethods.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).ToArray();
        var missing = required.Where(x => !observed.Contains(x)).ToArray();
        if (total == 0 || total != passed || rows.Length != total || required.Length == 0 || missing.Length != 0
            || rows.Any(x => !string.Equals(x.Attribute("outcome")?.Value, "Passed", StringComparison.Ordinal))
            || (PrebuiltExpectedCases > 0 && total != PrebuiltExpectedCases) || new FileInfo(audit).Length != 0)
            throw new InvalidOperationException($"Prebuilt scope failed: {passed}/{total}; missing methods: {string.Join(", ", missing)}; native bytes: {new FileInfo(audit).Length}.");
        Serilog.Log.Information("Prebuilt tests: {Passed}/{Total}, required methods {Methods}, native VICE loads 0", passed, total, required.Length);
    }
}
