using System.Globalization;
using Nuke.Common;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using ViceSharp.Build.Testing;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
partial class Build
{
    /// <summary>
    /// Runs the APP-EXCEPTION-001 mock contract tests as a focused, portable lane.
    /// 2026-11-26: retain zero-skip TRX evidence for TEST-APP-EXCEPTION-001,
    /// TEST-APP-EXCEPTION-002 and TEST-APP-EXCEPTION-003 before product binding.
    /// </summary>
    Target AppExceptionMockTest => _ => _
        .Description("Run exception mock contracts, negative controls, and real boundary bindings")
        .Executes(() =>
        {
            var results = RootDirectory / "TestResults" / "app-exception-mocks" /
                DateTime.Now.ToString("yyyyMMddTHHmmss", CultureInfo.InvariantCulture);
            const string trxName = "AppExceptionMockTests.trx";
            DotNetTest(s => s
                .SetProjectFile(RootDirectory / "tests" / "ViceSharp.Heads.Tests" / "ViceSharp.Heads.Tests.csproj")
                .SetConfiguration(Configuration)
                .SetResultsDirectory(results)
                .SetLoggers($"trx;LogFileName={trxName}")
                .SetFilter("FullyQualifiedName~AppExceptionMockTests|FullyQualifiedName~AppExceptionDesktopStateTests|FullyQualifiedName~AppExceptionRetirementTests"));

            var (passing, reason) = TrxOutcomes.Evaluate(TrxOutcomes.Summarize([results / trxName]));
            if (!passing)
                throw new InvalidOperationException(reason);
        });

    /// <summary>
    /// 2026-11-26: cross-builds the TEST-APP-EXCEPTION-001 through -003 desktop tests
    /// with a Windows x64 apphost so LEGION2 can run the same focused suite from a staged bundle.
    /// </summary>
    Target AppExceptionWindowsTestBuild => _ => _
        .Description("Build the desktop exception tests for Windows x64 without running them")
        .Executes(() =>
        {
            foreach (var project in new[] { "ViceSharp.Heads.Tests", "ViceSharp.Host.IntegrationTests" })
                DotNetBuild(s => s
                    .SetProjectFile(RootDirectory / "tests" / project / $"{project}.csproj")
                    .SetConfiguration(Configuration)
                    .SetRuntime("win-x64")
                    .SetSelfContained(false));
        });

    /// <summary>
    /// 2026-11-28: runs the native console and CLR process tests for
    /// TEST-APP-EXCEPTION-001/success-and-cancel, terminal-and-unobserved, and registration-and-task-owner.
    /// </summary>
    Target AppExceptionRuntimeTest => _ => _
        .Description("Run the isolated APP-EXCEPTION-001 runtime notification probes")
        .Executes(() =>
        {
            var project = RootDirectory / "tests" / "ViceSharp.Host.IntegrationTests" / "ViceSharp.Host.IntegrationTests.csproj";
            var results = RootDirectory / "TestResults" / "app-exception-runtime" /
                DateTime.Now.ToString("yyyyMMddTHHmmss", CultureInfo.InvariantCulture);
            const string trxName = "AppExceptionRuntimeTests.trx";
            const string runtimeCases = "FullyQualifiedName~AppExceptionRuntimeTests|FullyQualifiedName~ConsoleProcessSmokeTests";
            DotNetTest(s => s
                .SetProjectFile(project)
                .SetConfiguration(Configuration)
                .SetResultsDirectory(results)
                .SetLoggers($"trx;LogFileName={trxName}")
                .SetFilter(OperatingSystem.IsWindows() ? runtimeCases : $"({runtimeCases})&Host!=Windows"));

            var (passing, reason) = TrxOutcomes.Evaluate(TrxOutcomes.Summarize([results / trxName]));
            if (!passing)
                throw new InvalidOperationException(reason);
        });

    /// <summary>
    /// Runs the PLAN-NATIVERESTORE-001 R16 host integration lane for
    /// TR-PLAT-001/ac-2. Selects the current host's platform-specific cases
    /// and the portable snapshot check, retains the TRX and requires each case to pass.
    /// 2026-11-23: document the approved host selection and evidence criteria.
    /// </summary>
    Target HostIntegrationTest => _ => _
        .Description("Run ViceSharp host integration tests for the current OS and retain the TRX")
        .Executes(() =>
        {
            var project = RootDirectory / "tests" / "ViceSharp.Host.IntegrationTests" / "ViceSharp.Host.IntegrationTests.csproj";
            var results = RootDirectory / "TestResults" / "host-integration" / DateTime.Now.ToString("yyyyMMddTHHmmss", CultureInfo.CurrentCulture);
            // Keep capability-gated and quarantined cases out of the ordinary host integration run.
            var filter = "Category=Integration&Capability!=Ffmpeg&Category!=Diagnostic&Category!=ShimLegacy&Category!=ParityLegacy";
            if (!OperatingSystem.IsWindows())
                filter += "&Host!=Windows";
            if (!OperatingSystem.IsLinux())
                filter += "&Host!=Linux";

            const string trxName = "ViceSharp.Host.IntegrationTests.trx";
            DotNetTest(s => s
                .SetProjectFile(project)
                .SetConfiguration(Configuration)
                .SetResultsDirectory(results)
                .SetLoggers($"trx;LogFileName={trxName}")
                .SetDiagnosticsFile(results / "vstest-diag.log")
                .SetBlameHang(true)
                .SetBlameHangTimeout("2m")
                .SetFilter(filter));

            var document = System.Xml.Linq.XDocument.Load(results / trxName);
            var counters = document.Descendants().Single(x => string.Equals(x.Name.LocalName, "Counters", global::System.StringComparison.Ordinal));
            int total = int.Parse(counters.Attribute("total")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
            int passed = int.Parse(counters.Attribute("passed")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
            if (total == 0 || total != passed)
                throw new InvalidOperationException($"ViceSharp.Host.IntegrationTests: every selected test must pass ({passed}/{total}).");
        });

    /// <summary>
    /// Runs build unit and integration projects outside ViceSharp.slnx with the original host filter.
    /// Every selected case must pass; zero selected cases and nonpassing counters fail each project.
    /// </summary>
    /// <remarks>2026-12-13: Preserve all build-test cases in separate projects, supply the runtime checkout root only to integration, and retain distinct TRX evidence. Build-tool maintenance has no new product AC.</remarks>
    Target BuildTest => _ => _
        .Description("Run isolated and integration Nuke build tests with host selection; every selected test must pass")
        .Executes(() =>
        {
            var resultsRoot = RootDirectory / "TestResults" / "build-tests" / DateTime.Now.ToString("yyyyMMddTHHmmss", global::System.Globalization.CultureInfo.CurrentCulture);
            string? hostFilter = BuildTestFilter.For(OperatingSystem.IsLinux());
            var projects = new[]
            {
                (Directory: "build.tests", Name: "ViceSharp.Build.Tests", IsIntegration: false),
                (Directory: "build.integration.tests", Name: "ViceSharp.Build.IntegrationTests", IsIntegration: true),
            };
            foreach (var project in projects)
            {
                var results = resultsRoot / project.Name;
                string trxName = project.Name + ".trx";
                DotNetTest(s => s
                    .SetProjectFile(RootDirectory / project.Directory / (project.Name + ".csproj"))
                    .SetConfiguration(Configuration)
                    .SetResultsDirectory(results)
                    .SetLoggers($"trx;LogFileName={trxName}")
                    .When(_ => project.IsIntegration, x => x.SetProcessEnvironmentVariable("VICESHARP_BUILD_REPOSITORY_ROOT", RootDirectory))
                    .When(_ => hostFilter is not null, x => x.SetFilter(hostFilter)));
                var document = System.Xml.Linq.XDocument.Load(results / trxName);
                var counters = document.Descendants().Single(x => string.Equals(x.Name.LocalName, "Counters", global::System.StringComparison.Ordinal));
                int total = int.Parse(counters.Attribute("total")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
                int passed = int.Parse(counters.Attribute("passed")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
                Serilog.Log.Information("BuildTest {Project}: selected {Total}, passed {Passed}, host filter {Filter}",
                    project.Name, total, passed, hostFilter ?? "none");
                if (total == 0 || total != passed)
                    throw new InvalidOperationException($"{project.Name}: every selected test must pass ({passed}/{total}).");
            }
        });
}
