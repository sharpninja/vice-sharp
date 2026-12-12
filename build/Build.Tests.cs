using System.Globalization;
using Nuke.Common;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using ViceSharp.Build.Testing;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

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
            var results = RootDirectory / "TestResults" / "host-integration" / DateTime.Now.ToString("yyyyMMddTHHmmss");
            var filter = "Category=Integration&Capability!=Ffmpeg";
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
                .SetFilter(filter));

            var document = System.Xml.Linq.XDocument.Load(results / trxName);
            var counters = document.Descendants().Single(x => x.Name.LocalName == "Counters");
            int total = int.Parse(counters.Attribute("total")!.Value);
            int passed = int.Parse(counters.Attribute("passed")!.Value);
            if (total == 0 || total != passed)
                throw new InvalidOperationException($"ViceSharp.Host.IntegrationTests: every selected test must pass ({passed}/{total}).");
        });

    /// <summary>
    /// PLAN-NUKETESTS-001 / TR-BUILD-001 ac-12: runs the Nuke build tests in build.tests/ (outside
    /// ViceSharp.slnx, so Test and CiTest never see them). Linux-host cases are excluded by filter on
    /// other hosts, never skipped. Fails when zero tests are selected or any selected test does not pass.
    /// </summary>
    Target BuildTest => _ => _
        .Description("Run the Nuke build tests (build.tests) with host selection; every selected test must pass")
        .Executes(() =>
        {
            var project = RootDirectory / "build.tests" / "ViceSharp.Build.Tests.csproj";
            var results = RootDirectory / "TestResults" / "build-tests" / DateTime.Now.ToString("yyyyMMddTHHmmss");
            string? hostFilter = BuildTestFilter.For(OperatingSystem.IsLinux());
            DotNetTest(s => s
                .SetProjectFile(project)
                .SetConfiguration(Configuration)
                .SetResultsDirectory(results)
                .SetLoggers("trx;LogFileName=ViceSharp.Build.Tests.trx")
                .When(_ => hostFilter is not null, x => x.SetFilter(hostFilter)));
            var document = System.Xml.Linq.XDocument.Load(results / "ViceSharp.Build.Tests.trx");
            var counters = document.Descendants().Single(x => x.Name.LocalName == "Counters");
            int total = int.Parse(counters.Attribute("total")!.Value);
            int passed = int.Parse(counters.Attribute("passed")!.Value);
            Serilog.Log.Information(
                "BuildTest: selected {Total}, passed {Passed}, host filter {Filter} (Linux-host cases are pinned by LinuxHostTrait_MarksOnlyTheDeploymentContract)",
                total, passed, hostFilter ?? "none");
            if (total == 0 || total != passed)
                throw new InvalidOperationException($"ViceSharp.Build.Tests: every selected test must pass ({passed}/{total}).");
        });
}
