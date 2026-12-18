using Nuke.Common;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
partial class Build
{
    [Parameter("Run the RomM desktop contract mock gate before implementation")]
    readonly bool RommContractMocks;

    /// <summary>Runs managed RomM desktop unit tests and the separately classified Local integration lane.</summary>
    /// <remarks>2026-12-13, TR-ROMM-BOUNDARY-001: preserve internal fake seams, mock-only Heads selection, per-project TRX and opt-in live integration boundaries after test reclassification. This is gate maintenance, not a new acceptance criterion.</remarks>
    /// <remarks>2026-12-13: Global rule 4.3 provider ownership. Ordinary order is Heads unit61, Heads integration51, Library unit89 and Local35 (236 projected executions); the existing mock flag retains only unit Romm46. No new product AC.</remarks>
    Target RommDesktopTest => _ => _
        .Description("Build and test managed RomM desktop/library projects without the native harness")
        .Executes(() =>
        {
            var previous = Environment.GetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS");
            try
            {
                Environment.SetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS", RommContractMocks ? "1" : null);
                var projects = RommContractMocks
                    ? new[] { "ViceSharp.Heads.Tests" }
                    : new[] { "ViceSharp.Heads.Tests", "ViceSharp.Heads.IntegrationTests", "ViceSharp.Library.Tests", "ViceSharp.Library.IntegrationTests" };
                foreach (var project in projects)
                {
                    var results = RootDirectory / "TestResults" / "romm-desktop" /
                        $"{DateTime.Now:yyyyMMddTHHmmss}-{(RommContractMocks ? "mocks" : "real")}";
                    DotNetTest(s => s
                        .SetProjectFile(RootDirectory / "tests" / project / $"{project}.csproj")
                        .SetConfiguration(Configuration)
                        .SetResultsDirectory(results)
                        .SetLoggers($"trx;LogFileName={project}.trx")
                        // PLAN-NUKETESTS-001: the Linux-only deployment cases moved to build.tests
                        // (target BuildTest), so the Library tests need no host filter here.
                        // 2026-12-13: keep the relocated filesystem/repository cases separate from the seven opt-in live cases.
                        .When(_ => !RommContractMocks && string.Equals(project, "ViceSharp.Heads.IntegrationTests", StringComparison.Ordinal),
                            x => x.SetFilter("Category=Integration"))
                        .When(_ => !RommContractMocks && string.Equals(project, "ViceSharp.Library.IntegrationTests", StringComparison.Ordinal),
                            x => x.SetFilter("Category=Integration&LibraryLane=Local"))
                        .When(_ => RommContractMocks, x => x.SetFilter("FullyQualifiedName~RommDesktopContractTests")));
                    var document = System.Xml.Linq.XDocument.Load(results / $"{project}.trx");
                    var counters = document.Descendants().Single(x => string.Equals(x.Name.LocalName, "Counters", global::System.StringComparison.Ordinal));
                    int total = int.Parse(counters.Attribute("total")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
                    int passed = int.Parse(counters.Attribute("passed")!.Value, global::System.Globalization.CultureInfo.CurrentCulture);
                    if (total == 0 || total != passed)
                        throw new InvalidOperationException($"{project}: every selected test must pass ({passed}/{total}).");
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("VICESHARP_ROMM_CONTRACT_MOCKS", previous);
            }
        });
}
