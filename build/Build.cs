using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Nuke.Common;
using Nuke.Common.CI.AzurePipelines;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using Nuke.Common.Tools.Git;
using static Nuke.Common.Tools.DotNet.DotNetTasks;
using static Nuke.Common.Tools.Git.GitTasks;

// Azure DevOps pipelines (hand-maintained YAML: AutoGenerate = false).
// Pipeline definitions in ADO are wired to GitHub sharpninja/vice-sharp (not
// Azure Repos) so v* tags and main pushes on origin fire CI/release.
// Both dispatch to the self-hosted "Default" agent pool via
// DefaultPoolAzurePipelinesAttribute (native toolchain + NUGET_API_KEY).
// - azure-pipelines.ci.yml: CiTest on branch pushes + optional Octopus release.
// - azure-pipelines.release.yml: PublishNuget/Winget/etc. on v* tags + Octopus.
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
[DefaultPoolAzurePipelines(
    "ci",
    AzurePipelinesImage.WindowsLatest,
    AutoGenerate = false,
    InvokedTargets = new[] { nameof(CiTest) },
    TriggerBranchesInclude = new[] { "main", "feat/*" },
    PullRequestsBranchesInclude = new[] { "main" },
    CacheKeyFiles = new string[0])]
[DefaultPoolAzurePipelines(
    "release",
    AzurePipelinesImage.WindowsLatest,
    AutoGenerate = false,
    // All package-manager publishers run on a v* tag. PublishChocolatey packs
    // the package and pushes only when CHOCO_API_KEY is set in the agent env
    // (else it stages the .nupkg and warns), so it is safe to run either way.
    InvokedTargets = new[]
    {
        nameof(PublishNuget),
        nameof(PublishGitHubRelease),
        nameof(PublishWinget),
        nameof(PublishChocolatey),
        nameof(PublishScoop),
    },
    TriggerTagsInclude = new[] { "v*" },
    TriggerBranchesInclude = new string[0],
    CacheKeyFiles = new string[0])]
sealed partial class Build : NukeBuild
{
    public static int Main() => Execute<Build>(x => x.Compile);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly string Configuration = IsLocalBuild ? "Debug" : "Release";

    [Solution]
    readonly Solution Solution = null!;

    AbsolutePath ArtifactsDirectory => RootDirectory / "artifacts";

    Target Clean => _ => _
        .Before(Restore)
        .Executes(() =>
        {
            ArtifactsDirectory.CreateOrCleanDirectory();
            DotNetClean(s => s
                .SetProject(Solution));
        });

    Target Restore => _ => _
        .Executes(() =>
        {
            DotNetRestore(s => s
                .SetProjectFile(Solution));
        });

    Target Compile => _ => _
        .DependsOn(Restore)
        .Executes(() =>
        {
            DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetNoRestore(true));
        });

    Target GitCommit => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            Git("add -A");
            Git("commit -m \"wip: $(Get-Date -Format 'yyyy-MM-dd HH:mm')\"");
        });

    /// <summary>
    /// The one selector of the ordinary gates (Test and CiTest; PLAN-NATIVERESTORE-001 D2, round 6 N20).
    /// Excludes Determinism (its own target), the slow, host-bound, non-deterministic aiUnit AI reviews
    /// (AiReview target), the quarantined not-yet-remediated parity ACs (ParityPending, admitted per slice as
    /// they flip green: PLAN-VICEPARITY-001), the legacy renderer tests awaiting per-cycle replacement
    /// (ParityLegacy, deleted as V-slices land), Integration, the tests bound to the retired shim DLL
    /// (ShimLegacy, rebound in Phases E and F; R6) and the real-bound VSF Slice 1 cases that only the
    /// cumulative NativeSnapshotCompatibilityTest target runs (VsfSlice1Real; N08).
    /// </summary>
    internal static string OrdinaryTestFilter => OrdinaryTestFilterFor(OperatingSystem.IsWindows(), OperatingSystem.IsLinux());

    [Parameter("Per-test hang timeout override for the ordinary Test target (defaults to 2m)")]
    readonly string TestHangTimeout = null!;

    /// <summary>
    /// 2026-11-23, PLAN-NATIVERESTORE-001 R16/A05. Select ordinary cases for the
    /// current OS and give opt-in diagnostics their own selection.
    /// </summary>
    internal static string OrdinaryTestFilterFor(bool isWindows, bool isLinux)
    {
        var filter = "Category!=Determinism&Category!=AiReview&Category!=ParityPending&Category!=ParityLegacy&Category!=Integration&Category!=ShimLegacy&Category!=VsfSlice1Real&Category!=Diagnostic";
        if (!isWindows)
            filter += "&Host!=Windows";
        if (!isLinux)
            filter += "&Host!=Linux";
        return filter;
    }

    /// <summary>
    /// The ordinary local gate. PLAN-NATIVERESTORE-001 D2 (A05, N11, N16): each test process retains a TRX in the
    /// results directory, and VICESHARP_NATIVE_LOAD_LOG names a file created empty before the test process starts
    /// (so the audit interval covers discovery) that must still exist and be empty afterwards.
    /// </summary>
    Target Test => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            var results = ResolvedTestResultsDirectory;
            Directory.CreateDirectory(results);
            var log = PrepareNativeLoadLog();
            // The vendored VICE data tree of the submodule is the local ROM root when the machine sets none
            // (the Phase A step 2 rerun of 2026-10-19 established this: docs/receipts/lockstep/20261019T103200-...).
            var romRoot = ResolveLocalRomRoot();
            var filter = OrdinaryTestFilter;
            var hangTimeout = string.IsNullOrWhiteSpace(TestHangTimeout) ? "2m" : TestHangTimeout;
            Serilog.Log.Information("Test: results {Results}, native load log {Log}, ROM root {RomRoot}, filter {Filter}", results, log, romRoot ?? "(machine default)", filter);

            DotNetTestSettings Configure(DotNetTestSettings settings) => settings
                .SetConfiguration(Configuration)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetResultsDirectory(results)
                .SetBlameHang(true)
                .SetBlameHangTimeout(hangTimeout)
                .SetBlameHangDumpType("none")
                .SetProcessEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", log)
                .When(_ => romRoot is not null, x => x.SetProcessEnvironmentVariable("VICESHARP_ROM_PATH", romRoot));

            try
            {
                int pacingExitCode = 0;
                if (OperatingSystem.IsLinux())
                {
                    // Run the Linux wall-clock integration checks in a fresh
                    // test host before the rest of the solution uses the host.
                    const string pipeline = "ViceSharp.TestHarness.EmulationPipelineSpeedDiagTests.AppPipeline_";
                    const string audio = "ViceSharp.TestHarness.WarpAudioDiscardTests.AppPipeline_";
                    var pacing = $"({filter})&(FullyQualifiedName~{pipeline}|FullyQualifiedName~{audio})";
                    DotNetTest(s => Configure(s)
                        .SetProjectFile(RootDirectory / "tests" / "ViceSharp.TestHarness" / "ViceSharp.TestHarness.csproj")
                        .SetFilter(pacing)
                        .SetDiagnosticsFile(results / "pacing-vstest-diag.log")
                        .SetLoggers("trx;LogFileName=ViceSharp.TestHarness.Pacing.trx")
                        .SetProcessExitHandler(process => pacingExitCode = process.ExitCode));
                    filter = $"({filter})&FullyQualifiedName!~{pipeline}&FullyQualifiedName!~{audio}";
                }

                DotNetTest(s => Configure(s)
                    .SetProjectFile(Solution)
                    .SetFilter(filter)
                    .SetDiagnosticsFile(results / "vstest-diag.log")
                    .SetLoggers("trx"));

                if (pacingExitCode != 0)
                    throw new InvalidOperationException($"Linux pacing tests exited {pacingExitCode}.");
            }
            finally
            {
                AssertNativeLoadLogEmpty(log);
            }
        });

    /// <summary>
    /// CI variant of <see cref="Test"/>: dependency-free and self-sufficient
    /// (restores and builds in-job) because the Nuke Azure generator gives
    /// every target its own job on a fresh agent and never moves artifacts
    /// between jobs - run 1029's Test job proved --skip + --no-build on a
    /// clean workspace finds no test assemblies. Local flows keep using Test.
    /// Single process: the .vsf-resume residue that once forced a
    /// SnapshotResume partition is fixed at the mechanism (PLAN-NATIVERESIDUE-001:
    /// TrueEmulation resource re-baseline + vicii.rc/idle_state clears at
    /// machine create in vice-shim.c; TEST-NATIVE-RESIDUE-01/02 guard it).
    /// ROM self-sufficiency: agents have no VICE data root and the repo ships
    /// no ROMs, so runs 1040-1064 failed 342 managed tests with
    /// DirectoryNotFoundException from MachineTestFactory.CreateC64RomProvider.
    /// EnsureCiRomRoot downloads the required dumps (hash-pinned) from the
    /// VICE-Team svn-mirror into artifacts and points VICESHARP_ROM_PATH at
    /// them for the test process only; when the machine already provides a
    /// root (env var or the untracked vendored data tree) it does nothing.
    /// </summary>
    Target CiTest => _ => _
        .Executes(() =>
        {
            var romRoot = EnsureCiRomRoot();
            DotNetTest(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetFilter(OrdinaryTestFilter)
                .When(_ => romRoot is not null, x => x
                    .SetProcessEnvironmentVariable("VICESHARP_ROM_PATH", romRoot)));
        });

    /// <summary>
    /// Returns a VICE data root for CI test runs, or null when the machine
    /// already provides one (VICESHARP_ROM_PATH / VICE_DATA_PATH env, or the
    /// untracked vendored tree at native/vice/vice/data that developer
    /// machines carry). Downloads are pinned to SHA256 values verified
    /// 2026-07-08 against both the local authoritative tree and the mirror.
    /// </summary>
    static string? EnsureCiRomRoot()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VICESHARP_ROM_PATH")) ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VICE_DATA_PATH")))
        {
            return null;
        }

        var vendored = RootDirectory / "native" / "vice" / "vice" / "data";
        if (File.Exists(vendored / "C64" / "kernal-901227-03.bin"))
        {
            return null;
        }

        var romRoot = RootDirectory / "artifacts" / "vice-data";
        var roms = EnsureCiRomRootCreateRoms();

        using var http = new System.Net.Http.HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ViceSharp-Build/1.0");
        foreach (var (relativePath, sha256) in roms)
        {
            var target = romRoot / relativePath;
            if (File.Exists(target) && HashMatches(target, sha256))
            {
                continue;
            }

            var url = $"https://raw.githubusercontent.com/VICE-Team/svn-mirror/main/vice/data/{relativePath}";
            var data = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
            var actual = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data));
            if (!string.Equals(actual, sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"ROM hash mismatch for {relativePath}: expected {sha256}, got {actual}. Refusing to stage an unverified dump.");
            }

            target.Parent.CreateDirectory();
            File.WriteAllBytes(target, data);
            Serilog.Log.Information("CiTest ROM bootstrap: staged {Rom} ({Bytes} bytes, sha256 verified)", relativePath, data.Length);
        }

        return romRoot;
    }

    static bool HashMatches(AbsolutePath path, string expectedSha256)
    {
        using var stream = File.OpenRead(path);
        var actual = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
        return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
    }

    Target DeterminismTest => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetTest(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetFilter("Category=Determinism"));
        });

    // Whole VICE-parity suite including quarantined (ParityPending) red tests:
    // the remediation burn-down. Non-blocking in CI; blocking locally at each
    // slice exit (PLAN-VICEPARITY-001).
    Target ParityTest => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetTest(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetFilter("Category=Parity"));
        });

    [Parameter("Override the NuGet/Arch package version. Default: release tag or GitVersion {Major}.{Minor}.{CommitsSinceVersionSource} (same scheme as the MSI).")]
    readonly string PackageVersionOverride = null!;

    AbsolutePath PackageProject => RootDirectory / "src" / "ViceSharp.Core.Package" / "ViceSharp.Core.Package.csproj";

    AbsolutePath PackagesOutputDirectory => ArtifactsDirectory / "packages";

    /// <summary>
    /// Pack the emulation-core assemblies (Abstractions, Chips, RomFetch,
    /// Core, Architectures and Peripherals.C64) into the single ViceSharp.Core NuGet and verify
    /// the package contents before declaring success.
    /// </summary>
    Target PackNuget => _ => _
        .DependsOn(Compile)
        .Executes(PackAllNugetPackages);

    /// <summary>
    /// The vX.Y.Z release tag on HEAD, or null. When present it wins the pack
    /// version: PublishNuget's gate requires packed versions to equal the tag
    /// (run 1054 failed exactly there - GitVersion's commit-height scheme
    /// yields X.Y.&lt;height&gt;, not the tagged X.Y.Z).
    /// </summary>
    string? HeadReleaseTagVersion()
    {
        var tags = ProcessTasks.StartProcess("git", "tag --points-at HEAD", RootDirectory, logOutput: false)
            .AssertZeroExitCode()
            .Output.Select(o => o.Text.Trim())
            .Where(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^v\d+\.\d+\.\d+$", System.Text.RegularExpressions.RegexOptions.NonBacktracking))
            .ToList();
        return tags.Count == 1 ? tags[0].TrimStart('v') : null;
    }

    /// <summary>
    /// The single "only publish a tagged v* commit" guard shared by every
    /// Publish* target. Returns the vX.Y.Z version (without the leading 'v')
    /// when HEAD carries exactly one such tag; otherwise throws before the
    /// target performs any publishing side effect. Call it as the first line of
    /// every publish target's Executes.
    /// </summary>
    string RequireReleaseTag(string targetName)
    {
        var version = HeadReleaseTagVersion();
        if (version is not null)
            return version;

        // A dry-run rehearses the flow without publishing, so it does not need a
        // real tag: fall back to the GitVersion so the version-dependent steps
        // (URL, MSI stamp, manifests) still run.
        if (PublishDryRun)
        {
            Serilog.Log.Warning("[dry-run] HEAD has no vX.Y.Z tag; using {Version} (GitVersion) for the rehearsal.", MsiVersion);
            return MsiVersion;
        }

        throw new InvalidOperationException(
            $"{targetName} only publishes a tagged release: HEAD must carry exactly one vX.Y.Z tag. " +
            "Tag the release commit (git tag vX.Y.Z) and run from that commit.");
    }

    // Shared by PackNuget (local flow, after Compile) and PublishNuget (the
    // Nuke-generated single-job release pipeline, which restores/builds and
    // packs on one agent because the Azure generator never downloads
    // artifacts between jobs - its download side is unimplemented upstream).
    void PackAllNugetPackages()
    {
            var version = string.IsNullOrWhiteSpace(PackageVersionOverride)
                ? HeadReleaseTagVersion() ?? MsiVersion
                : PackageVersionOverride;
            PackagesOutputDirectory.CreateOrCleanDirectory();
            var nupkg = PackCoreNugetBundle(version);
            using var zip = System.IO.Compression.ZipFile.OpenRead(nupkg);
            ValidateCoreNugetBundle(zip);

            var nuspecEntry = zip.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
            using var nuspecReader = new System.IO.StreamReader(nuspecEntry.Open());
            var nuspec = nuspecReader.ReadToEnd();
            ValidateCoreNugetDependencies(nuspec);

            Serilog.Log.Information(
                "ViceSharp.Core {Version}: core assemblies verified, dependencies present -> {Path}",
                version,
                nupkg);

            // ----- Individual packages -------------------------------------
            // Tool: dotnet tool package (embeds everything under tools/).
            // RewriteDeps: project refs to the bundled assemblies must become
            //   the single ViceSharp.Core dependency (NuGet has no dep-id
            //   override for project references).
            // Embeds: platform host shells embed all ViceSharp assemblies via
            //   ViceSharpEmbedPack.targets (ViceSharp.Avalonia is a tool and
            //   cannot be a package dependency).
            var individual = PackAllNugetPackagesCreateIndividual();

            foreach (var spec in individual)
            {
                // No NoRestore: each pack restores+builds its own project graph,
                // keeping the single-job CI release agent-agnostic (nothing here
                // depends on a prior whole-solution build).
                DotNetPack(s => s
                    .SetProject(RootDirectory / "src" / spec.Name / $"{spec.Name}.csproj")
                    .SetConfiguration(Configuration)
                    .SetProperty("PackageVersion", version)
                    .SetOutputDirectory(PackagesOutputDirectory));

                var packagePath = PackagesOutputDirectory / $"{spec.Name}.{version}.nupkg";
                Assert.FileExists(packagePath);

                if (spec.RewriteDeps)
                    RewriteBundledDependenciesToViceSharpCore(packagePath, version);

                VerifyPackage(packagePath, spec.Name, spec.Tool, spec.RewriteDeps, spec.Embeds);
            }

            Serilog.Log.Information(
                "Packed {Count} individual packages + ViceSharp.Core bundle {Version} -> {Dir}",
                individual.Length,
                version,
                PackagesOutputDirectory);
    }

    [Parameter("NuGet feed for PublishNuget. Default nuget.org v3.")]
    readonly string NugetSource = "https://api.nuget.org/v3/index.json";

    /// <summary>
    /// Publish the v-tagged release packages to the NuGet feed. Deliberately
    /// dependency-free so the Nuke-generated Azure release pipeline is a
    /// single self-sufficient job (the generator gives every target its own
    /// job on a fresh agent and never downloads artifacts between jobs):
    /// restores/builds the solution and packs fresh from the tagged checkout,
    /// then pushes. The API key comes from the NUGET_API_KEY environment
    /// variable and is never logged (Nuke redacts the ApiKey setting).
    /// Duplicate versions are skipped so re-runs are safe.
    /// </summary>
    Target PublishNuget => _ => _
        .Executes(ExecutePublishNuget);

    /// <summary>
    /// The sub-assembly ids that only exist inside the ViceSharp.Core
    /// bundle; a nuspec must never depend on them. (A dependency on
    /// ViceSharp.Core itself is correct: that IS the bundle.)
    /// </summary>
    static readonly string[] BundledOnlyIds =
    {
        "ViceSharp.Abstractions",
        "ViceSharp.Chips",
        "ViceSharp.Peripherals.C64",
        "ViceSharp.RomFetch",
        "ViceSharp.Architectures",
    };

    static void RewriteBundledDependenciesToViceSharpCore(AbsolutePath nupkgPath, string version)
    {
        using var archive = System.IO.Compression.ZipFile.Open(nupkgPath, System.IO.Compression.ZipArchiveMode.Update);
        var nuspecEntry = archive.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));

        System.Xml.Linq.XDocument doc;
        using (var read = nuspecEntry.Open())
        {
            doc = System.Xml.Linq.XDocument.Load(read);
        }

        var rewritten = false;
        foreach (var group in doc.Descendants().Where(e => string.Equals(e.Name.LocalName, "group", global::System.StringComparison.Ordinal) || string.Equals(e.Name.LocalName, "dependencies", global::System.StringComparison.Ordinal)).ToList())
        {
            var bundled = group.Elements()
                .Where(e => string.Equals(e.Name.LocalName, "dependency", global::System.StringComparison.Ordinal)
                            && BundledOnlyIds.Contains((string?)e.Attribute("id") ?? string.Empty, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (bundled.Count == 0)
                continue;

            var ns = bundled[0].Name.Namespace;
            bundled.ForEach(e => e.Remove());
            rewritten = true;

            var hasCore = group.Elements()
                .Any(e => string.Equals(e.Name.LocalName, "dependency", global::System.StringComparison.Ordinal)
                          && string.Equals((string?)e.Attribute("id"), "ViceSharp.Core", StringComparison.OrdinalIgnoreCase));
            if (!hasCore)
            {
                group.Add(new System.Xml.Linq.XElement(
                    ns + "dependency",
                    new System.Xml.Linq.XAttribute("id", "ViceSharp.Core"),
                    new System.Xml.Linq.XAttribute("version", version),
                    new System.Xml.Linq.XAttribute("exclude", "Build,Analyzers")));
            }
        }

        Assert.True(rewritten, $"{nupkgPath}: expected bundled-assembly dependencies to rewrite, found none");

        nuspecEntry.Delete();
        var replacement = archive.CreateEntry(nuspecEntry.FullName);
        using var write = replacement.Open();
        doc.Save(write);
    }

    static void VerifyPackage(AbsolutePath nupkgPath, string packageId, bool tool, bool rewritten, bool embeds)
    {
        using var zip = System.IO.Compression.ZipFile.OpenRead(nupkgPath);
        var entries = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();

        var nuspecName = entries.Single(e => e.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
        using var reader = new System.IO.StreamReader(zip.Entries.Single(e => string.Equals(e.FullName, nuspecName, global::System.StringComparison.Ordinal)).Open());
        var nuspec = reader.ReadToEnd();

        if (tool)
        {
            Assert.True(nuspec.Contains("DotnetTool", StringComparison.OrdinalIgnoreCase), $"{packageId}: missing DotnetTool package type");
            Assert.True(entries.Any(e => e.StartsWith("tools/", StringComparison.OrdinalIgnoreCase) && e.EndsWith($"{packageId}.dll", StringComparison.OrdinalIgnoreCase)),
                $"{packageId}: tool payload missing");
        }
        else if (string.Equals(packageId, "ViceSharp.SourceGen", global::System.StringComparison.Ordinal))
        {
            Assert.True(entries.Contains("analyzers/dotnet/cs/ViceSharp.SourceGen.dll"), $"{packageId}: analyzer payload missing");
            Assert.True(!entries.Any(e => e.StartsWith("lib/", StringComparison.OrdinalIgnoreCase)), $"{packageId}: analyzer package must not carry lib/");
        }
        else
        {
            Assert.True(entries.Any(e => e.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) && e.EndsWith($"{packageId}.dll", StringComparison.OrdinalIgnoreCase)),
                $"{packageId}: lib payload missing");
        }

        if (embeds)
        {
            Assert.True(entries.Any(e => e.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) && e.EndsWith("ViceSharp.Avalonia.dll", StringComparison.OrdinalIgnoreCase)),
                $"{packageId}: embedded ViceSharp assemblies missing");
        }

        if (rewritten || embeds || tool)
        {
            foreach (var id in BundledOnlyIds)
            {
                Assert.True(!nuspec.Contains($"id=\"{id}\"", StringComparison.OrdinalIgnoreCase),
                    $"{packageId}: nuspec still depends on bundled assembly {id}");
            }
        }

        if (rewritten)
        {
            Assert.True(nuspec.Contains("id=\"ViceSharp.Core\"", StringComparison.OrdinalIgnoreCase),
                $"{packageId}: rewritten nuspec must depend on ViceSharp.Core");
        }
    }

    Target RomFetch => _ => _
        .Executes(() =>
        {
            Serilog.Log.Information("RomFetch target — tool not yet implemented");
        });

    Target Pack => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            Serilog.Log.Information("Pack target — reserved for future NuGet packaging");
        });

    Target RunConsole => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetRun(s => s
                .SetProjectFile(RootDirectory / "src" / "ViceSharp.Console" / "ViceSharp.Console.csproj")
                .SetConfiguration(Configuration)
                .SetNoBuild(true));
        });

    Target RunAvalonia => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetRun(s => s
                .SetProjectFile(RootDirectory / "src" / "ViceSharp.Avalonia" / "ViceSharp.Avalonia.csproj")
                .SetConfiguration(Configuration)
                .SetNoBuild(true));
        });

    /// <summary>
    /// REPO-MAINT-001 wiki publishing. Regenerates the wiki source set from
    /// the MCP requirements store and pushes the Azure DevOps + GitHub wiki
    /// repos via tools/Publish-Wiki.ps1. Requires the ADO_PAT and
    /// GITHUB_TOKEN environment variables (each target is skipped if its
    /// token is absent so the target is safe to invoke without both).
    /// </summary>
    Target PublishWiki => _ => _
        .Executes(() =>
        {
            var script = RootDirectory / "tools" / "Publish-Wiki.ps1";
            Serilog.Log.Information("Invoking wiki publisher: {Script}", script);
            var args = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\" -Target both -RegenerateSource";
            RunProcess("pwsh.exe", args, throwOnNonZero: true);
        });

    [Parameter("owner/name of the GitHub mirror used for releases (gh --repo).")]
    readonly string GitHubRepo = "sharpninja/vice-sharp";

    /// <summary>
    /// On a vX.Y.Z tag, create (or update) the GitHub release for that tag on
    /// the GitHub mirror and attach the MSI installer plus the NuGet packages.
    /// GitHub `origin` is the source of truth, so the tagged commit + tag are
    /// pushed there first (authenticated through the release agent's gh CLI). The target
    /// is self-sufficient: the generated release job runs with --skip, so it
    /// packs its own .nupkg files and builds the MSI via a nested Nuke
    /// invocation rather than relying on DependsOn. Idempotent - a re-run of the
    /// same tag clobber-uploads assets instead of failing. The nuget.org push
    /// stays in PublishNuget's own job.
    /// </summary>
    Target PublishGitHubRelease => _ => _
        .Description("Create/update the GitHub release for the HEAD vX.Y.Z tag with the MSI + NuGet packages.")
        .Executes(ExecutePublishGitHubRelease);

    // ---- MSI / winget pipeline ----------------------------------------------

    [Parameter("Override the MSI/winget ProductVersion. Default: GitVersion {Major}.{Minor}.{CommitsSinceVersionSource}.")]
    readonly string MsiVersionOverride = null!;

    string? _msiVersionCache;

    /// <summary>
    /// MSI/winget ProductVersion, derived from GitVersion so each build past a
    /// new commit gets a fresh, upgradeable version (0.1.&lt;commitHeight&gt;).
    /// Falls back to the git commit count if GitVersion is unavailable. The WiX
    /// MajorUpgrade (AllowSameVersionUpgrades) makes same-version redeploys
    /// reinstall. Override with --msi-version-override.
    /// </summary>
    string MsiVersion => _msiVersionCache ??= ResolveMsiVersion();

    string ResolveMsiVersion()
    {
        if (!string.IsNullOrWhiteSpace(MsiVersionOverride))
            return MsiVersionOverride;

        // Primary: GitVersion (the repo's chosen versioning tool).
        try
        {
            var json = string.Join(
                "\n",
                ProcessTasks.StartProcess(
                        "dotnet-gitversion",
                        $"/targetpath \"{RootDirectory}\" /output json",
                        logOutput: false)
                    .AssertZeroExitCode()
                    .Output.Select(o => o.Text));
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var version =
                $"{r.GetProperty("Major").GetInt32()}." +
                $"{r.GetProperty("Minor").GetInt32()}." +
                $"{r.GetProperty("CommitsSinceVersionSource").GetInt32()}";
            Serilog.Log.Information("MSI version from GitVersion: {Version}", version);
            return version;
        }
        catch (Exception ex)
        {
            // Fallback: git commit height - monotonic and always available.
            Serilog.Log.Warning("GitVersion unavailable ({Message}); using git commit-count fallback", ex.Message);
            var count = string.Concat(
                    ProcessTasks.StartProcess("git", "rev-list --count HEAD", RootDirectory, logOutput: false)
                        .AssertZeroExitCode()
                        .Output.Select(o => o.Text))
                .Trim();
            return $"0.1.{(string.IsNullOrWhiteSpace(count) ? "0" : count)}";
        }
    }

    [Parameter("Winget package identifier (publisher.identifier). Default sharpninja.ViceSharp.")]
    readonly string WingetPackageId = "sharpninja.ViceSharp";

    [Parameter("Runtime identifier for the desktop publish that feeds PublishMsi. Default win-x64.")]
    readonly string MsiRuntimeIdentifier = "win-x64";

    [Parameter("Publish the MSI payload with native AOT instead of the standard ReadyToRun+single-file+trimmed JIT publish. Values: auto, true, false. Default auto (false).")]
    readonly string MsiAotEnabled = "auto";

    [Parameter("Allow packaging a Debug-configuration MSI (unoptimized emulator; ~10x slower). Values: auto, true, false. Default auto (false).")]
    readonly string MsiAllowDebug = "auto";

    [Parameter("Enable both debug gRPC surfaces in the installed MSI environment. Values: auto, true, false. Default auto (true for Debug, false otherwise).")]
    readonly string MsiEnableDebugGrpc = "auto";

    [Parameter("Bearer token installed for the Avalonia RemoteControl debug gRPC surface when --msi-enable-debug-grpc is true.")]
    readonly string MsiRemoteControlToken = "vicesharp-debug-local";

    [Parameter("Loopback port installed for the Avalonia RemoteControl debug gRPC surface when --msi-enable-debug-grpc is true.")]
    readonly int MsiRemoteControlPort = 53535;

    AbsolutePath AvaloniaProject => RootDirectory / "src" / "ViceSharp.Avalonia" / "ViceSharp.Avalonia.csproj";

    AbsolutePath AvaloniaPublishDir =>
        RootDirectory / "src" / "ViceSharp.Avalonia" / "bin" / Configuration / "net10.0" / MsiRuntimeIdentifier / "publish";

    AbsolutePath InstallerProject => RootDirectory / "installer" / "ViceSharp.Installer.wixproj";

    AbsolutePath InstallerOutputDir => ArtifactsDirectory / "installer";

    AbsolutePath MsiOutputPath => InstallerOutputDir / "ViceSharp.msi";

    AbsolutePath WingetOutputDir => ArtifactsDirectory / "winget";

    [Parameter("Store package (.msixupload/.appxupload/.msix/.appx) for ValidateStorePackage. When omitted, the newest upload package under src/ViceSharp.Xbox is used.")]
    readonly string? StorePackagePath;

    [Parameter("UWP configuration for DeployXboxLocal: Release-UWP (default) or Debug-UWP.")]
    readonly string XboxDeployConfiguration = "Release-UWP";

    [Parameter("Launch the app after DeployXboxLocal refreshes the layout. Default: true.")]
    readonly bool XboxLaunch = true;

    /// <summary>
    /// FEAT-XLOCALDEPLOY-001: builds the Xbox UWP head and refreshes the locally
    /// REGISTERED loose-file AppX layout in place, then relaunches the app - the
    /// session-proven dev loop as one command. Steps: stop a running instance (the
    /// copy would hit locked files), Restore+Build the head with the vswhere-located
    /// VS MSBuild (Restore heals the net10.0-fallback assets flip), robocopy the fresh
    /// output over Get-AppxPackage's InstallLocation (manifest excluded: the layout
    /// keeps its registered identity), and activate shell:AppsFolder. Prerequisite: a
    /// one-time VS deploy (F5) so the package IS registered; diagnostics land in
    /// LocalState\vicesharp.log.
    /// </summary>
    Target DeployXboxLocal => _ => _
        .Executes(ExecuteDeployXboxLocal);

    /// <summary>Locates the Visual Studio MSBuild (the proven UWP toolchain) via vswhere.</summary>
    static AbsolutePath ResolveVsMsBuild()
    {
        var vswhere = (AbsolutePath)Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            / "Microsoft Visual Studio" / "Installer" / "vswhere.exe";
        if (!vswhere.FileExists())
            throw new InvalidOperationException($"vswhere.exe not found at '{vswhere}' (install Visual Studio).");

        var probe = ProcessTasks.StartProcess(
            vswhere,
            "-latest -requires Microsoft.Component.MSBuild -find MSBuild\\**\\Bin\\MSBuild.exe",
            logOutput: false);
        probe.WaitForExit();

        var msbuild = probe.Output.Select(o => o.Text).FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        if (string.IsNullOrWhiteSpace(msbuild) || !File.Exists(msbuild))
            throw new InvalidOperationException("vswhere found no MSBuild with the required components.");

        return (AbsolutePath)msbuild;
    }

    /// <summary>
    /// FEAT-XSTOREPIPE-001: local Microsoft Store certification pre-flight. Runs the
    /// Windows App Certification Kit (appcert.exe) against the Xbox head's Store
    /// package and FAILS on any verdict other than PASS (verdict read from the report's
    /// OVERALL_RESULT). Optional by policy: Partner Center runs the authoritative
    /// certification on every upload; this target merely fails the same checks about an
    /// hour earlier. Constraints (per the WACK documentation): appcert.exe requires an
    /// ACTIVE USER SESSION (never Session0, so never a service-hosted agent) and admin
    /// rights; the pipeline exposes it behind the opt-in runWack parameter.
    /// </summary>
    Target ValidateStorePackage => _ => _
        .Executes(() =>
        {
            var package = ResolveStorePackage();
            Serilog.Log.Information("WACK input package: {Package}", package);

            // An .msixupload/.appxupload is a zip around the per-architecture package:
            // extract and validate the inner .msix/.appx (appcert tests packages, not uploads).
            var wackDirectory = ArtifactsDirectory / "wack";
            wackDirectory.CreateDirectory();

            var packagePath = package.ToString();
            AbsolutePath msix = package;
            if (packagePath.EndsWith(".msixupload", StringComparison.OrdinalIgnoreCase)
                || packagePath.EndsWith(".appxupload", StringComparison.OrdinalIgnoreCase))
            {
                var extractDirectory = wackDirectory / "extracted";
                extractDirectory.CreateOrCleanDirectory();
                ZipFile.ExtractToDirectory(packagePath, extractDirectory, overwriteFiles: true);
                msix = extractDirectory.GlobFiles("*.msix", "*.appx").FirstOrDefault()
                    ?? throw new InvalidOperationException(
                        $"The upload package '{package}' contains no .msix/.appx.");
                Serilog.Log.Information("Extracted inner package: {Msix}", msix);
            }

            var appcert = (AbsolutePath)Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                / "Windows Kits" / "10" / "App Certification Kit" / "appcert.exe";
            if (!appcert.FileExists())
                throw new InvalidOperationException(
                    $"appcert.exe not found at '{appcert}'. Install the Windows App Certification Kit (ships with the Windows SDK).");

            var report = wackDirectory / $"wack-report-{DateTime.Now:yyyyMMdd-HHmmss}.xml";

            // reset clears prior kit state; it needs admin, and a failure here surfaces
            // again in the test run, so it is deliberately tolerant.
            ProcessTasks.StartProcess(appcert, "reset", RootDirectory).WaitForExit();

            var test = ProcessTasks.StartProcess(
                appcert,
                $"test -appxpackagepath \"{msix}\" -reportoutputpath \"{report}\"",
                RootDirectory);
            test.WaitForExit();

            if (!report.FileExists())
                throw new InvalidOperationException(
                    $"WACK produced no report (appcert exit {test.ExitCode}). appcert.exe requires an active user session (never Session0) and admin rights.");

            // The report is the verdict (appcert's exit code only says the run completed).
            var overall = XDocument.Load(report).Root?.Attribute("OVERALL_RESULT")?.Value ?? "UNKNOWN";
            Serilog.Log.Information("WACK OVERALL_RESULT={Result}; report: {Report}", overall, report);

            if (!string.Equals(overall, "PASS", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"WACK verdict '{overall}' (anything but PASS fails the pre-flight). Report: {report}");
        });

    /// <summary>
    /// Resolves the Store package for <see cref="ValidateStorePackage"/>: the explicit
    /// --store-package-path when given, else the newest upload package (or packaged
    /// .msix) under the Xbox head.
    /// </summary>
    AbsolutePath ResolveStorePackage()
    {
        if (!string.IsNullOrWhiteSpace(StorePackagePath))
        {
            var explicitPath = (AbsolutePath)Path.GetFullPath(StorePackagePath);
            if (!explicitPath.FileExists())
                throw new InvalidOperationException($"--store-package-path '{explicitPath}' does not exist.");
            return explicitPath;
        }

        var headDirectory = RootDirectory / "src" / "ViceSharp.Xbox";
        var newest = headDirectory
            .GlobFiles("**/*.msixupload", "**/*.appxupload", "AppPackages/**/*.msix")
            .OrderByDescending(file => File.GetLastWriteTimeUtc(file))
            .FirstOrDefault();

        return newest ?? throw new InvalidOperationException(
            "No Store package found under src/ViceSharp.Xbox. Build one (UapAppxPackageBuildMode=StoreUpload) or pass --store-package-path.");
    }

    /// <summary>
    /// Publish the ViceSharp.Avalonia desktop GUI as a self-contained
    /// Windows desktop application, then pack it into a per-machine MSI via
    /// the WixToolset.Sdk wixproj at installer/. The MSI lands at
    /// artifacts/installer/ViceSharp.msi with version <see cref="MsiVersion"/>.
    /// </summary>
    Target PublishMsi => _ => _
        .DependsOn(Restore)
        .Executes(ExecutePublishMsi);

    static bool ResolveAutoBoolean(string value, bool autoValue, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
            return autoValue;
        if (bool.TryParse(value, out var parsed))
            return parsed;
        if (value is "1" or "0")
            return string.Equals(value, "1", global::System.StringComparison.Ordinal);

        throw new InvalidOperationException($"{parameterName} must be auto, true, false, 1, or 0.");
    }

    /// <summary>
    /// Install the most recent PublishMsi output silently via msiexec.
    /// The per-machine MSI requires elevation; when the current process is
    /// not already running as Administrator the target self-elevates via
    /// `gsudo` (preferred) or `sudo` (PowerShell 7.5+ on Windows 11) so a
    /// plain `pwsh ./build.ps1 InstallMsi` works for the user with a
    /// single UAC prompt. Exit code 3010 (success-reboot-required) is
    /// treated as success.
    /// </summary>
    Target InstallMsi => _ => _
        .DependsOn(PublishMsi)
        .Executes(() =>
        {
            if (!MsiOutputPath.FileExists())
                throw new InvalidOperationException(
                    $"MSI not found at {MsiOutputPath}. Run PublishMsi first.");

            var logPath = InstallerOutputDir / "install.log";
            var msiArgs = $"/i \"{MsiOutputPath}\" /qn /norestart /log \"{logPath}\"";

            int exitCode;
            if (IsCurrentProcessElevated())
            {
                Serilog.Log.Information("Installing {Msi} via msiexec /qn (already elevated)", MsiOutputPath);
                exitCode = RunProcess("msiexec.exe", msiArgs, throwOnNonZero: false);
            }
            else
            {
                var elevator = FindOnPath("gsudo.exe") ?? FindOnPath("gsudo")
                            ?? FindOnPath("sudo.exe") ?? FindOnPath("sudo");
                if (elevator is null)
                    throw new InvalidOperationException(
                        "InstallMsi needs Administrator privileges to write Program Files but "
                      + "neither gsudo nor sudo was found on PATH. Either install gsudo "
                      + "(`winget install gerardog.gsudo`) or run this target from an already "
                      + "elevated PowerShell session.");

                Serilog.Log.Information(
                    "Installing {Msi} via {Elevator} -> msiexec /qn (will trigger UAC prompt)",
                    MsiOutputPath, System.IO.Path.GetFileName(elevator));
                var elevatedArgs = $"msiexec.exe {msiArgs}";
                exitCode = RunProcess(elevator, elevatedArgs, throwOnNonZero: false);
            }

            if (exitCode is not (0 or 3010))
                throw new InvalidOperationException(
                    $"msiexec exited with code {exitCode}. See {logPath} for details "
                  + "(MSI error 1925 = elevation required; 1603 = generic install failure; "
                  + "consult the log's last 'Error' line).");

            Serilog.Log.Information("InstallMsi complete (exit {ExitCode})", exitCode);
        });

    static bool IsCurrentProcessElevated()
    {
        if (!OperatingSystem.IsWindows())
            return true;  // non-Windows: leave it to the user; msiexec is a no-op anyway
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Generate winget manifests for the latest PublishMsi output and stage
    /// them under artifacts/winget/. The manifests follow the winget singleton
    /// schema 1.6 (Version + Installer + DefaultLocale). When
    /// `wingetcreate` is available on PATH the target also runs
    /// `wingetcreate submit` to open a PR against microsoft/winget-pkgs;
    /// otherwise the manifests are left in artifacts/winget/ for manual PR.
    /// </summary>
    Target PublishWinget => _ => _
        .DependsOn(PublishGitHubRelease)
        .Executes(ExecutePublishWinget);

    /// <summary>
    /// True when the package already exists in microsoft/winget-pkgs, so a
    /// release should submit a version UPDATE rather than create a first-time
    /// NEW package. Probes the manifests folder through the GitHub contents API
    /// with the agent's gh CLI (no winget client needed on the agent). Falls
    /// back to false (first-time submit) when gh is unavailable - a plain submit
    /// also creates a new package, so this only affects new-vs-update wording.
    /// </summary>
    bool WingetPackageExists(string packageId)
    {
        var gh = FindOnPath("gh.exe") ?? FindOnPath("gh");
        if (gh is null) return false;
        var (publisher, identifier) = SplitWingetPackageId(packageId);
        var path = $"manifests/{publisher.Substring(0, 1).ToLowerInvariant()}/{publisher}/{identifier}";
        // A 404 here just means the package is not published yet (first-time),
        // so keep gh's "Not Found" off the warning stream.
        var exit = RunProcess(gh, $"api repos/microsoft/winget-pkgs/contents/{path} --silent", throwOnNonZero: false, logErrors: false);
        Serilog.Log.Information("winget-pkgs {Path} -> {Result}.", path, exit == 0 ? "exists (update)" : "not found (first-time)");
        return exit == 0;
    }

    static (string publisher, string identifier) SplitWingetPackageId(string id)
    {
        var parts = id.Split('.', 2);
        return parts.Length == 2 ? (parts[0], parts[1]) : (id, id);
    }

    static string? FindOnPath(string name)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in path.Split(System.IO.Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            try
            {
                var candidate = System.IO.Path.Combine(dir, name);
                if (System.IO.File.Exists(candidate)) return candidate;
            }
            catch { }
        }
        return null;
    }

    // logErrors=false routes stderr to debug instead of warning - use it for
    // probes where a non-zero exit is an expected answer (e.g. a 404 meaning
    // "not found"), so the output does not read as a failure.
    static int RunProcess(string fileName, string args, bool throwOnNonZero, bool logErrors = true)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(fileName, args)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = System.Diagnostics.Process.Start(psi)!;
        p.OutputDataReceived += (_, e) => { if (e.Data != null) Serilog.Log.Information(e.Data); };
        p.ErrorDataReceived  += (_, e) => { if (e.Data != null) { if (logErrors) Serilog.Log.Warning(e.Data); else Serilog.Log.Debug(e.Data); } };
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        p.WaitForExit();
        if (throwOnNonZero && p.ExitCode != 0)
            throw new InvalidOperationException($"{System.IO.Path.GetFileName(fileName)} exited with code {p.ExitCode}.");
        return p.ExitCode;
    }

    // Like RunProcess but also returns the combined stdout+stderr so the caller
    // can classify a non-zero exit (never throws on exit code).
    static (int ExitCode, string Output) RunProcessCapture(string fileName, string args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(fileName, args)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var sb = new System.Text.StringBuilder();
        using var p = System.Diagnostics.Process.Start(psi)!;
        p.OutputDataReceived += (_, e) => { if (e.Data != null) { Serilog.Log.Information(e.Data); lock (sb) sb.AppendLine(e.Data); } };
        p.ErrorDataReceived  += (_, e) => { if (e.Data != null) { Serilog.Log.Warning(e.Data); lock (sb) sb.AppendLine(e.Data); } };
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        p.WaitForExit();
        return (p.ExitCode, sb.ToString());
    }

    // True when a failed `choco push` was rejected for a reason a retry cannot
    // fix without moderator action: a 403 (a new version of a brand-new package
    // still pending moderation) or a 409 / duplicate (that version already
    // pushed). These are external policy states, not build defects.
    static bool IsChocoModerationRejection(string output)
    {
        if (string.IsNullOrEmpty(output))
            return false;

        string[] markers =
        {
            "Forbidden",
            "Conflict",
            "already been listed",
            "already exists",
            "A package version already exists",
        };
        return markers.Any(m => output.Contains(m, StringComparison.OrdinalIgnoreCase));
    }

    // ---- Package-manager publishing (winget / chocolatey / scoop) -----------
    // All three key off the single GitHub release MSI asset. WiX MSIs are NOT
    // byte-reproducible (per-build package code), so a checksum MUST be taken
    // over the exact released asset, never a locally rebuilt MSI. Hence these
    // targets DependsOn(PublishGitHubRelease) and download the released MSI.

    string ReleaseMsiUrl(string version) =>
        $"https://github.com/{GitHubRepo}/releases/download/v{version}/ViceSharp.msi";

    /// <summary>Download the MSI attached to the GitHub release for <paramref name="version"/> and return its local path.</summary>
    AbsolutePath DownloadReleasedMsi(string version)
    {
        var url = ReleaseMsiUrl(version);
        var dest = TemporaryDirectory / "ViceSharp.released.msi";
        Serilog.Log.Information("Downloading released MSI: {Url}", url);
        using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ViceSharp-build");
        // Retry: the asset URL can 404 for a few seconds right after the release
        // is published (propagation).
        Exception? last = null;
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                var bytes = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
                System.IO.File.WriteAllBytes(dest, bytes);
                Serilog.Log.Information("Downloaded {Bytes:N0} bytes.", bytes.Length);
                return dest;
            }
            catch (Exception ex)
            {
                last = ex;
                Serilog.Log.Warning("MSI download attempt {Attempt}/5 failed: {Message}", attempt, ex.Message);
                System.Threading.Thread.Sleep(TimeSpan.FromSeconds(5));
            }
        }
        throw new InvalidOperationException($"Failed to download the released MSI from {url} after 5 attempts.", last);
    }

    static string Sha256Hex(AbsolutePath file)
    {
        using var stream = System.IO.File.OpenRead(file);
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream));
    }

    [Parameter("Dry-run every publish target: do the local work (pack/build/hash/manifest) but skip every outward action (git tag push, GitHub release, nuget.org push, winget/choco/scoop submit) and log what would run.")]
    readonly bool PublishDryRun = false;

    /// <summary>Build the MSI locally via a nested Nuke invocation, stamped with the tag version.</summary>
    void BuildMsiLocally(string version)
    {
        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("MSI packaging requires Windows.");
        // Interpolate the path's .ToString(); a bare string + AbsolutePath
        // concatenation resolves through AbsolutePath and throws (not rooted).
        var buildPs1 = (RootDirectory / "build.ps1").ToString();
        RunProcess("pwsh.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{buildPs1}\" PublishMsi --configuration Release --msi-version-override {version}",
            throwOnNonZero: true);
        Assert.FileExists(MsiOutputPath);
    }

    /// <summary>
    /// The MSI to hash for a package-manager manifest: the released asset in a
    /// real run; the locally built MSI in a dry-run (no release exists to
    /// download from, so build it once and reuse it).
    /// </summary>
    AbsolutePath AcquireMsi(string version)
    {
        if (!PublishDryRun)
            return DownloadReleasedMsi(version);
        if (!MsiOutputPath.FileExists())
            BuildMsiLocally(version);
        Serilog.Log.Information("[dry-run] hashing the locally built MSI {Msi}.", MsiOutputPath);
        return MsiOutputPath;
    }

    AbsolutePath ChocolateySourceDir => RootDirectory / "packaging" / "chocolatey";
    AbsolutePath ChocolateyOutputDir => ArtifactsDirectory / "chocolatey";

    /// <summary>
    /// Build + push the Chocolatey package for the HEAD vX.Y.Z tag: stage the
    /// nuspec + tools, inject the released MSI URL + SHA256 into
    /// chocolateyinstall.ps1, `choco pack`, then `choco push` to
    /// community.chocolatey.org (subject to community moderation). The push is
    /// skipped - package left under artifacts/chocolatey - when ChocoApiKey or
    /// choco itself is unavailable.
    /// </summary>
    Target PublishChocolatey => _ => _
        .DependsOn(PublishGitHubRelease)
        .Executes(ExecutePublishChocolatey);

    AbsolutePath ScoopManifestPath => RootDirectory / "bucket" / "vice-sharp.json";

    /// <summary>
    /// Update the in-repo Scoop manifest (bucket/vice-sharp.json) for the HEAD
    /// vX.Y.Z tag - version, released MSI URL, and SHA256 (lowercase hex) - and
    /// push it to the GitHub mirror's default branch (authenticated via gh's
    /// credential helper) so `scoop update` sees the new version. Users add the
    /// bucket with:
    ///   scoop bucket add vicesharp https://github.com/sharpninja/vice-sharp
    /// The commit is based on the mirror's current main (not the detached tag
    /// checkout), so it lands as a normal main commit.
    /// </summary>
    Target PublishScoop => _ => _
        .DependsOn(PublishGitHubRelease)
        .Executes(() =>
        {
            var version = RequireReleaseTag(nameof(PublishScoop));

            var url = ReleaseMsiUrl(version);
            var sha = Sha256Hex(AcquireMsi(version)).ToLowerInvariant();
            var repoUrl = $"https://github.com/{GitHubRepo}.git";

            if (PublishDryRun)
            {
                // Do not touch the working tree (no fetch/checkout) in a dry-run.
                Serilog.Log.Information(
                    "[dry-run] would set bucket/vice-sharp.json version={Version} url={Url} hash={Sha} and push it to {Repo} main.",
                    version, url, sha, repoUrl);
                return;
            }

            // Base the manifest change on the mirror's current main so it lands
            // as a clean main commit (the pipeline runs on a detached tag).
            RunProcess("git", $"fetch --depth 1 {repoUrl} main", throwOnNonZero: true);
            RunProcess("git", "checkout -B scoop-publish FETCH_HEAD", throwOnNonZero: true);

            var json = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(ScoopManifestPath))!;
            json["version"] = version;
            json["architecture"]!["64bit"]!["url"] = url;
            json["architecture"]!["64bit"]!["hash"] = sha;
            var opts = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
            System.IO.File.WriteAllText(ScoopManifestPath, json.ToJsonString(opts) + "\n");

            RunProcess("git", $"add \"{ScoopManifestPath}\"", throwOnNonZero: true);
            RunProcess("git",
                $"-c user.email=ci@vicesharp -c user.name=\"ViceSharp CI\" commit -m \"chore(scoop): vice-sharp {version}\"",
                throwOnNonZero: false); // no-op if the manifest is unchanged
            RunProcess("git",
                $"-c credential.helper= -c credential.helper=\"!gh auth git-credential\" push {repoUrl} HEAD:main",
                throwOnNonZero: true);
            Serilog.Log.Information("Scoop manifest for {Version} pushed to the mirror's main.", version);
        });

    // ---- Xbox (UWP-on-console) head: PLAN-XBOXUWP S33 (IMPL-XBOXUWP-033) --------
    // Three targets for the ViceSharp.Xbox head, split by where they can run:
    //  - PublishXbox / DeployXbox: DEV-PC / MANUAL DEVICE targets. They need the
    //    windows-app / UWP workload and (for deploy) a paired Dev-Mode console, so
    //    they are NEVER wired into a CI/release pipeline. XboxCiConfigTests guards
    //    their absence from azure-pipelines.{ci,release}.yml.
    //  - ValidateXbox: the OFF-CONSOLE, workload-free gate. It runs on a plain
    //    net10.0 agent (no UWP workload, no console): solution build + the
    //    Category=Xbox tests + the Native-AOT link of the ViceSharpXboxUwp=false
    //    fallback head. It may optionally be wired into CI.
    // Rollback for a bad sideload is documented in
    // docs/xbox/on-console-setup-runbook.md (WinAppDeployCmd uninstall + redeploy).

    AbsolutePath XboxHeadProject => RootDirectory / "src" / "ViceSharp.Xbox" / "ViceSharp.Xbox.csproj";

    AbsolutePath TestHarnessProject => RootDirectory / "tests" / "ViceSharp.TestHarness" / "ViceSharp.TestHarness.csproj";

    [Parameter("DeployXbox: the Dev-Mode console IP (or host:port) passed to WinAppDeployCmd -ip.")]
    readonly string XboxConsoleIp = null!;

    [Parameter("DeployXbox: the Dev-Mode pairing PIN passed to WinAppDeployCmd -pin.")]
    readonly string XboxPairingPin = null!;

    [Parameter("DeployXbox: override the MSIX to sideload. Default: the newest .msix under the ViceSharp.Xbox build output.")]
    readonly string XboxMsixPath = null!;

    /// <summary>
    /// DEV-PC / MANUAL (never CI): publish the <c>ViceSharp.Xbox</c>
    /// UWP-on-Xbox-console head as a Release Native-AOT MSIX (the Store publish
    /// path). Requires the windows-app / UWP workload
    /// (<c>ViceSharpXboxUwp=true</c> switches the head to the
    /// net10.0-windows UWP TFM); on a workload-less agent this target is simply
    /// not invoked (CI never calls it), while the definition still compiles.
    /// </summary>
    Target PublishXbox => _ => _
        .Description("DEV-PC/MANUAL (never CI): publish the ViceSharp.Xbox head as a Release Native-AOT MSIX. Requires the windows-app / UWP workload.")
        .Executes(() =>
        {
            Serilog.Log.Information(
                "Publishing the ViceSharp.Xbox UWP-on-console head (Release, Native AOT, win-x64, ViceSharpXboxUwp=true) -> MSIX. " +
                "This needs the windows-app / UWP workload; see docs/xbox/on-console-setup-runbook.md.");
            DotNetPublish(s => s
                .SetProject(XboxHeadProject)
                .SetConfiguration("Release")
                .SetRuntime("win-x64")
                .SetProperty("ViceSharpXboxUwp", "true")
                .SetProperty("PublishAot", "true"));
        });

    /// <summary>
    /// DEV-PC / MANUAL (never CI): sideload the packaged <c>ViceSharp.Xbox</c>
    /// MSIX to a paired Dev-Mode console with <c>WinAppDeployCmd</c>
    /// (<c>install -file &lt;msix&gt; -ip &lt;ip&gt; -pin &lt;pin&gt;</c>). Pass the
    /// console with <c>--xbox-console-ip</c>, the Dev-Mode PIN with
    /// <c>--xbox-pairing-pin</c>, and optionally an explicit MSIX with
    /// <c>--xbox-msix-path</c>. Rollback (a bad sideload) is documented in
    /// docs/xbox/on-console-setup-runbook.md: <c>WinAppDeployCmd uninstall</c> then
    /// redeploy the prior known-good MSIX (or the Device Portal Add-app fallback).
    /// </summary>
    Target DeployXbox => _ => _
        .Description("DEV-PC/MANUAL (never CI): sideload the ViceSharp.Xbox MSIX to a Dev-Mode console via WinAppDeployCmd. Params: --xbox-console-ip, --xbox-pairing-pin, [--xbox-msix-path].")
        .Requires(() => XboxConsoleIp)
        .Requires(() => XboxPairingPin)
        .Executes(() =>
        {
            var msix = ResolveXboxMsix();
            var winAppDeploy = FindOnPath("WinAppDeployCmd.exe") ?? FindOnPath("WinAppDeployCmd")
                ?? throw new InvalidOperationException(
                    "WinAppDeployCmd not found on PATH (it ships with the Windows 10/11 SDK). Install the "
                  + "SDK, or use the Device Portal Add-app sideload documented in "
                  + "docs/xbox/on-console-setup-runbook.md.");

            Serilog.Log.Information("Sideloading {Msix} to console {Ip} via WinAppDeployCmd install.", msix, XboxConsoleIp);
            RunProcess(winAppDeploy,
                $"install -file \"{msix}\" -ip {XboxConsoleIp} -pin {XboxPairingPin}",
                throwOnNonZero: true);
            Serilog.Log.Information(
                "Deployed {Msix} to {Ip}. To roll back: WinAppDeployCmd uninstall -package <PackageFullName> "
              + "-ip {Ip} -pin <pin>, then redeploy the prior MSIX (docs/xbox/on-console-setup-runbook.md).",
                msix, XboxConsoleIp, XboxConsoleIp);
        });

    /// <summary>
    /// OFF-CONSOLE, workload-free Xbox gate (safe on a plain net10.0 CI agent, no
    /// UWP workload, no console): (1) the whole solution builds (via
    /// <see cref="Compile"/>), (2) the <c>Category=Xbox</c> tests pass, and (3) the
    /// workload-free fallback head (<c>ViceSharpXboxUwp=false</c>, so the plain
    /// net10.0 TFM) links clean under Native AOT - proving the reused managed core +
    /// Host.InProcess graph is trim/AOT safe before any device slice. This is the CI-
    /// eligible half of the Xbox build; the DEVICE targets (PublishXbox/DeployXbox)
    /// stay manual.
    /// </summary>
    Target ValidateXbox => _ => _
        .Description("OFF-CONSOLE, workload-free Xbox gate (plain net10.0 agent): solution build + Category=Xbox tests + Native-AOT link of the ViceSharpXboxUwp=false fallback head.")
        .DependsOn(Compile)
        .Executes(() =>
        {
            // (1) Category=Xbox tests. Compile already built the solution in
            // Configuration, so run the harness assembly with no rebuild/restore.
            DotNetTest(s => s
                .SetProjectFile(TestHarnessProject)
                .SetConfiguration(Configuration)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetFilter("Category=Xbox"));

            // (2) Native-AOT link of the workload-free fallback head. ViceSharpXboxUwp=false
            // keeps the plain net10.0 TFM (no UWP workload needed) while PublishAot=true
            // exercises the real trim/AOT link over the shipped core + Host.InProcess graph.
            DotNetPublish(s => s
                .SetProject(XboxHeadProject)
                .SetConfiguration("Release")
                .SetRuntime("win-x64")
                .SetProperty("ViceSharpXboxUwp", "false")
                .SetProperty("PublishAot", "true"));
        });

    /// <summary>
    /// Resolves the MSIX <see cref="DeployXbox"/> sideloads: the explicit
    /// <c>--xbox-msix-path</c> when given, else the newest <c>*.msix</c> under the
    /// ViceSharp.Xbox build output (PublishXbox produces it). Throws a directive to
    /// run PublishXbox / pass a path when none is found.
    /// </summary>
    AbsolutePath ResolveXboxMsix()
    {
        if (!string.IsNullOrWhiteSpace(XboxMsixPath))
        {
            var explicitPath = (AbsolutePath)XboxMsixPath;
            if (!System.IO.File.Exists(explicitPath))
                throw new InvalidOperationException($"--xbox-msix-path '{XboxMsixPath}' does not exist.");
            return explicitPath;
        }

        var searchRoot = XboxHeadProject.Parent / "bin";
        var newest = System.IO.Directory.Exists(searchRoot)
            ? searchRoot.GlobFiles("**/*.msix")
                .OrderByDescending(p => System.IO.File.GetLastWriteTimeUtc(p))
                .FirstOrDefault()
            : null;
        return newest
            ?? throw new InvalidOperationException(
                "No MSIX found under the ViceSharp.Xbox build output. Run PublishXbox first "
              + "(a dev PC with the windows-app / UWP workload), or pass --xbox-msix-path to a known-good MSIX.");
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private static (string RelativePath, string Sha256)[] EnsureCiRomRootCreateRoms() => new (string RelativePath, string Sha256)[]
        {
            ("C64/basic-901226-01.bin", "89878CEA0A268734696DE11C4BAE593EAAA506465D2029D619C0E0CBCCDFA62D"),
            ("C64/kernal-901227-03.bin", "83C60D47047D7BEAB8E5B7BF6F67F80DAA088B7A6A27DE0D7E016F6484042721"),
            ("C64/chargen-901225-01.bin", "FD0D53B8480E86163AC98998976C72CC58D5DD8EB824ED7B829774E74213B420"),
            // Variant-model ROMs referenced by C64MachineProfiles (run 1068:
            // 56 profile tests failed on missing GS/SX-64/Japanese/old-rev sets).
            ("C64/kernal-901227-01.bin", "F585600A2E47D0224459E878184D3F4CCE2665BFCCE65E61732530C6D89C4269"),
            ("C64/kernal-901227-02.bin", "675CF19A3E04BF68E41CC7A9010B353E51845ED9069DB65496C52B79F1E1385F"),
            ("C64/kernal-390852-01.bin", "0A644F5E7F6EF8CB67B07E7A80F3F9A35584D9B131294C64F6E747A7E5C8A789"),
            ("C64/kernal-251104-04.bin", "81AD3A08920F2782AB031BB3AE02789D1F5F216C3D24D262E752A2B13E9FAF73"),
            ("C64/kernal-901246-01.bin", "B2B430A134514AF11F3ED64C0929FC5241D8436BA7B12514EC02D1B2CB2FD533"),
            ("C64/kernal-906145-02.bin", "48AF48070EC9ADDA79AE7F65B772C422062EB12E69214A7CF788E6947A3B4117"),
            ("C64/chargen-906143-02.bin", "0F4A5B0F9EC0D86639BA316053E330FDD849692623A41F8DE4A420FCD47C55EE"),
            // Keymap data file (not a ROM): C64VkmKeyboardTests loads the
            // positional map through ViceDataPathResolver (run 1069's last 2 fails).
            ("C64/gtk3_pos.vkm", "DF7332C52430EC344C9821EAD8F16650CA31DC5676D0C40C5915E5594BD3493D"),
            ("DRIVES/dos1541-325302-01+901229-05.bin", "D1D45AFB46FD4E2B48D93CA367B889D75654A3B7ACF73044E51F6D880C09369E"),
            ("DRIVES/dos1541ii-251968-03.bin", "326C289C38753323D7E8167897447CF61EF35189D82EB8D75210ECE949ADDA7C"),
            // VIC-20 Iteration 2: managed boot + native xvic lockstep (default drive 8 = 1540).
            ("VIC20/basic-901486-01.bin", "8BE2D882E0EEB1C6923A43660236EA69D43CA8A3BD0613B1B6C910601584FBED"),
            ("VIC20/kernal.901486-07.bin", "FF6D1416B91A71F5240A5BB8ADC9FDC1B955374C48322CA47B3E436334F168FB"),
            ("VIC20/kernal.901486-06.bin", "8FC94BD895F488AC0AE1A52ABDC32988CD63C777770B89A9D415513098535CC2"),
            ("VIC20/chargen-901460-03.bin", "BDA280726CFE069CA70EF5E2F2D95A29F69D3950C859A12E6979464963FCF502"),
            ("DRIVES/dos1540-325302+3-01.bin", "A966E3FF6FD2DB7B8F6D57E4D105C589A92E88A6705201215604AC864CC3C27F"),
        };

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private static (string Name, bool Tool, bool RewriteDeps, bool Embeds)[] PackAllNugetPackagesCreateIndividual() => new (string Name, bool Tool, bool RewriteDeps, bool Embeds)[]
            {
                ("ViceSharp.Protocol", false, false, false),
                ("ViceSharp.Monitor", false, true, false),
                ("ViceSharp.Launcher", false, true, false),
                ("ViceSharp.AdhocHelper", false, true, false),
                ("ViceSharp.Host", false, true, false),
                ("ViceSharp.SourceGen", false, false, false),
                ("ViceSharp.Avalonia", true, false, false),
                ("ViceSharp.Console", true, false, false),
                ("ViceSharp.Host.MacOS", false, false, true),
                ("ViceSharp.Host.Android", false, false, true),
                ("ViceSharp.Host.iOS", false, false, true),
                ("ViceSharp.Host.Xbox", false, false, true),
                // PLAN-ROMM-001 L8: the RomM library integration packages. Plain
                // libraries with real published-package dependencies (Protocol, and
                // for the adapter also Library.ViewModels + RomM.Client[.Csdb]); no
                // dep-rewrite, no embedding, no tool payload.
                ("ViceSharp.Library.ViewModels", false, false, false),
                ("ViceSharp.RomM", false, false, false),
            };

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private AbsolutePath PackCoreNugetBundle(string version)
    {

            // The bundle pack below runs with --no-restore, so the bundle's
            // project graph must already be restored + built. Compile provides
            // that in the local flow; targets that call PackAllNugetPackages
            // directly (PublishGitHubRelease on a fresh agent with no obj/) do
            // not, so build it here. Idempotent/incremental when already built.
            DotNetBuild(s => s
                .SetProjectFile(PackageProject)
                .SetConfiguration(Configuration));

            DotNetPack(s => s
                .SetProject(PackageProject)
                .SetConfiguration(Configuration)
                // PackageId lives here, not in the csproj: setting it in the
                // project (or letting pack's implicit restore see it as a
                // global property) collides with the real ViceSharp.Core
                // project at restore time (ambiguous project name). Compile
                // already restored, so pack skips restore; the (incremental)
                // build must run because the assembly-collection target
                // depends on ResolveReferences (NoBuild would trip NETSDK1085
                // on the referenced projects).
                .EnableNoRestore()
                .SetProperty("PackageId", "ViceSharp.Core")
                .SetProperty("PackageVersion", version)
                .SetOutputDirectory(PackagesOutputDirectory));

            // Verify the core assemblies in lib/net10.0, no
            // placeholder assembly, no bundled external dependency DLLs, and
            // the three external runtime dependencies present in the nuspec.
            var nupkg = PackagesOutputDirectory / $"ViceSharp.Core.{version}.nupkg";
            Assert.FileExists(nupkg);
        return nupkg;
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ValidateCoreNugetBundle(System.IO.Compression.ZipArchive zip)
    {
            var libFiles = zip.Entries
                .Where(e => e.FullName.StartsWith("lib/", StringComparison.OrdinalIgnoreCase))
                .Select(e => e.FullName.Replace('\\', '/'))
                .OrderBy(n => n, global::System.Collections.Generic.Comparer<string>.Default)
                .ToList();

            foreach (var name in new[]
                     {
                         "ViceSharp.Abstractions",
                         "ViceSharp.Architectures",
                         "ViceSharp.Chips",
                         "ViceSharp.Core",
                         "ViceSharp.Peripherals.C64",
                         "ViceSharp.RomFetch",
                     })
            {
                Assert.True(
                    libFiles.Contains($"lib/net10.0/{name}.dll"),
                    $"{name}.dll missing from the package lib folder");
            }

            Assert.True(
                !libFiles.Any(f => f.Contains("ViceSharp.Core.Package")),
                "the packaging placeholder assembly leaked into the package");
            Assert.True(
                !libFiles.Any(f => f.Contains("YamlDotNet") || f.Contains("Microsoft.Extensions")),
                "external dependency assemblies must be nuspec dependencies, not bundled in lib/");
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecutePublishNuget() {
            // Fail fast before building or packing anything if HEAD is not a
            // tagged release (the detailed highest-build gate runs after pack).
            RequireReleaseTag(nameof(PublishNuget));

            var apiKey = Environment.GetEnvironmentVariable("NUGET_API_KEY");
            Assert.True(PublishDryRun || !string.IsNullOrWhiteSpace(apiKey), "NUGET_API_KEY environment variable is not set");

            // Build + pack in-job (reproducible from the tagged checkout).
            // PackAllNugetPackages restores+builds the bundle graph itself, so no
            // separate build is needed here. Deliberately NOT the whole solution:
            // the release agent must not drag in the native-oracle test harness.
            PackAllNugetPackages();

            if (PublishDryRun)
            {
                var packed = PackagesOutputDirectory.GlobFiles("*.nupkg");
                Serilog.Log.Information("[dry-run] packed {Count} package(s); would validate the tag and push to {Source}.",
                    packed.Count, NugetSource);
                return;
            }
        var (expectedVersion, packages) = ValidateNugetReleasePackages();

            foreach (var package in packages.OrderBy(p => p.Name, global::System.Collections.Generic.Comparer<string>.Default))
            {
                // A push error fails the target (DotNetNuGetPush throws on
                // non-zero exit); indexing latency is handled by the monitor
                // below and never fails the target.
                DotNetNuGetPush(s => s
                    .SetTargetPath(package)
                    .SetSource(NugetSource)
                    .SetApiKey(apiKey)
                    .EnableSkipDuplicate());
            }

            Serilog.Log.Information("Pushed {Count} packages to {Source}; monitoring indexing", packages.Count, NugetSource);
        MonitorNugetIndex(packages, expectedVersion);
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecutePublishGitHubRelease() {
            var version = RequireReleaseTag(nameof(PublishGitHubRelease));
            var tag = "v" + version;

            var gh = FindOnPath("gh.exe") ?? FindOnPath("gh")
                ?? throw new InvalidOperationException(
                    "gh CLI not found on PATH; the release agent must have an authenticated GitHub CLI.");

            var repoUrl = $"https://github.com/{GitHubRepo}.git";
            // The mirror must carry the tagged commit before a release can point
            // at it. Push the tag (which carries its commit + missing ancestors)
            // to GitHub, authenticating git through gh's credential helper. This
            // is the one point the release reaches out to the GitHub mirror.
            if (PublishDryRun)
                Serilog.Log.Information("[dry-run] would push tag {Tag} to {Repo}.", tag, repoUrl);
            else
                RunProcess("git",
                    $"-c credential.helper= -c credential.helper=\"!gh auth git-credential\" push {repoUrl} {tag}",
                    throwOnNonZero: true);

            // NuGet packages: packed in-process from the tagged checkout (the
            // nuget.org push stays in PublishNuget's own job; here we only need
            // the .nupkg files as release assets).
            PackAllNugetPackages();
            var assets = PackagesOutputDirectory.GlobFiles("*.nupkg")
                .Select(p => p.ToString()).ToList();

            // MSI: WiX packaging is Windows-only. Build it (stamped with the tag)
            // through a nested Nuke invocation so PublishMsi's Restore dependency
            // runs (the generated release job invokes this target with --skip, so
            // a DependsOn here would be skipped).
            if (OperatingSystem.IsWindows())
            {
                BuildMsiLocally(version);
                assets.Insert(0, MsiOutputPath);
            }
            else
            {
                Serilog.Log.Warning("Skipping MSI asset: WiX packaging requires Windows.");
            }

            var assetArgs = string.Join(" ", assets.Select(a => "\"" + a + "\""));

            if (PublishDryRun)
            {
                Serilog.Log.Information(
                    "[dry-run] would create/update GitHub release {Tag} on {Repo} with {Count} asset(s): {Assets}",
                    tag, GitHubRepo, assets.Count,
                    string.Join(", ", assets.Select(a => System.IO.Path.GetFileName(a))));
                return;
            }
        PublishGitHubReleaseAssets(gh, tag, assetArgs, assets);
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecuteDeployXboxLocal() {
            if (!string.Equals(XboxDeployConfiguration, "Release-UWP", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(XboxDeployConfiguration, "Debug-UWP", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"--xbox-deploy-configuration '{XboxDeployConfiguration}' is not a UWP configuration (Release-UWP or Debug-UWP).");
            }

            const string packageName = "sharpninja.ViceSharp.Xbox";
            const string exeName = "ViceSharp.Xbox";

            // 1. Stop a running instance: robocopy onto a running app hits locked files.
            FactoredWinPs($"Stop-Process -Name '{exeName}' -Force -ErrorAction SilentlyContinue");
        BuildXboxLocalOutput();

            // 3. The registered layout is the deploy destination.
            var installLocation = FactoredWinPs($"(Get-AppxPackage -Name '{packageName}').InstallLocation");
            if (string.IsNullOrWhiteSpace(installLocation) || !Directory.Exists(installLocation))
            {
                throw new InvalidOperationException(
                    $"Package '{packageName}' is not registered (Get-AppxPackage returned nothing). " +
                    "Deploy once from Visual Studio (F5 with a UWP configuration) to register the loose-file layout, then rerun.");
            }

            var output = RootDirectory / "src" / "ViceSharp.Xbox" / "bin" / "x64" / XboxDeployConfiguration
                / "net10.0-windows10.0.26100.0" / "win-x64";
            if (!output.DirectoryExists())
                throw new InvalidOperationException($"Build output not found at '{output}'.");

            // 4. Refresh the layout in place (exit codes 0-7 are robocopy success).
            //    NO /XO: the timestamp filter skipped older-but-different files, so
            //    switching deploy configurations left a FRANKENBUILD layout (Release
            //    head over newer Debug core libs). The layout must deterministically
            //    mirror whatever was just built.
            var robocopy = ProcessTasks.StartProcess(
                "robocopy",
                $"\"{output}\" \"{installLocation}\" /S /XF AppxManifest.xml /XD AppX /NJH /NJS /NDL /NFL /NP",
                RootDirectory);
            robocopy.WaitForExit();
            if (robocopy.ExitCode > 7)
                throw new InvalidOperationException($"robocopy failed with exit code {robocopy.ExitCode}.");

            Serilog.Log.Information(
                "Deployed {Configuration} build into the registered layout: {Layout}",
                XboxDeployConfiguration, installLocation);
        LaunchXboxLocalPackage(packageName);
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecutePublishMsi() {
            var isDebugMsi = string.Equals(Configuration, "Debug", StringComparison.OrdinalIgnoreCase);
            // A Debug MSI runs the per-cycle emulator on unoptimized JIT code (~10x slower;
            // a deployed Debug build measured ~50% of real time on a machine whose Release
            // build sustains ~500%). Local builds default Configuration to Debug, so require
            // an explicit opt-in before packaging one.
            if (isDebugMsi && !ResolveAutoBoolean(MsiAllowDebug, false, nameof(MsiAllowDebug)))
                throw new InvalidOperationException(
                    "PublishMsi with Configuration=Debug produces an unoptimized emulator. " +
                    "Pass --configuration Release (recommended) or --msi-allow-debug true to package a Debug build deliberately.");
            var aotEnabled = ResolveAutoBoolean(MsiAotEnabled, false, nameof(MsiAotEnabled));
            var enableDebugGrpc = ResolveAutoBoolean(MsiEnableDebugGrpc, isDebugMsi, nameof(MsiEnableDebugGrpc));
            if (enableDebugGrpc)
            {
                if (string.IsNullOrWhiteSpace(MsiRemoteControlToken))
                    throw new InvalidOperationException("MsiRemoteControlToken must be non-empty when debug gRPC surfaces are enabled.");
                if (MsiRemoteControlToken.Contains(';', StringComparison.Ordinal))
                    throw new InvalidOperationException("MsiRemoteControlToken cannot contain ';' because WiX DefineConstants uses ';' separators.");
                if (MsiRemoteControlPort <= 0 || MsiRemoteControlPort > 65535)
                    throw new InvalidOperationException("MsiRemoteControlPort must be in the range 1..65535.");
            }

            // Step 1: self-contained publish of ViceSharp.Avalonia. The standard
            // MSI payload is ALWAYS ReadyToRun + single-file + trimmed JIT (fast
            // startup, one exe, no unoptimized-deploy surprises); --msi-aot-enabled
            // true switches to a native AOT publish instead (AOT is inherently a
            // fully-trimmed single native exe, and PublishReadyToRun/
            // PublishSingleFile do not apply to it).
            Serilog.Log.Information(
                "Publishing ViceSharp.Avalonia ({Configuration}, self-contained {Mode}, DebugGrpc={DebugGrpc}, {Rid}) -> {Out}",
                Configuration,
                aotEnabled ? "native AOT" : "ReadyToRun+single-file+trimmed JIT",
                enableDebugGrpc,
                MsiRuntimeIdentifier,
                AvaloniaPublishDir);
        PublishMsiPayload(isDebugMsi, aotEnabled);

            var exePath = AvaloniaPublishDir / "ViceSharp.Avalonia.exe";
            if (!exePath.FileExists())
                throw new InvalidOperationException(
                    $"Expected Avalonia entry exe at {exePath} but it was not produced. PublishMsi cannot continue.");
        PruneMsiPayload(isDebugMsi);
        BuildMsiInstaller(enableDebugGrpc);
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecutePublishWinget() {
            var version = RequireReleaseTag(nameof(PublishWinget));

            WingetOutputDir.CreateOrCleanDirectory();

            // Hash the exact MSI attached to the GitHub release (WiX MSIs are not
            // byte-reproducible, so a rebuilt MSI would checksum differently than
            // the asset winget actually downloads and validates).
            var sha = Sha256Hex(AcquireMsi(version));
            Serilog.Log.Information("Released MSI SHA256: {Sha}", sha);

            var (publisher, identifier) = SplitWingetPackageId(WingetPackageId);
            var manifestsDir = WingetOutputDir / "manifests" / publisher.Substring(0, 1).ToLowerInvariant() / publisher / identifier / version;
            manifestsDir.CreateDirectory();
        WriteWingetVersionManifest(manifestsDir, version);
        WriteWingetInstallerManifest(manifestsDir, version, sha);
        WriteWingetLocaleManifest(manifestsDir, version, publisher);

            Serilog.Log.Information("Winget manifests staged at {Dir}", manifestsDir);
        var wingetcreate = ResolveWingetCreate();

            // Token sources, in order: WINGET_PAT, then GITHUB_TOKEN (the
            // machine-env convention, like NUGET_API_KEY), then the gh CLI. The
            // gh subprocess capture is the least reliable, so the env vars win.
            var token = Environment.GetEnvironmentVariable("WINGET_PAT");
            if (string.IsNullOrEmpty(token))
                token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
            if (string.IsNullOrEmpty(token))
            {
                var gh = FindOnPath("gh.exe") ?? FindOnPath("gh");
                if (gh is not null)
                    token = ProcessTasks.StartProcess(gh, "auth token", RootDirectory, logOutput: false)
                        .Output.Select(o => o.Text.Trim()).FirstOrDefault(t => t.Length > 0);
            }

            // New-vs-update: a package already in winget-pkgs gets a canonical
            // `update` (bumps only version + installer, preserving maintainer
            // locale edits); a new one gets a first-time `submit` of the
            // freshly-authored complete manifests.
            var exists = WingetPackageExists(WingetPackageId);
            var wingetCmd = exists
                ? $"update {WingetPackageId} --version {version} --urls \"{ReleaseMsiUrl(version)}\" --submit"
                : $"submit \"{manifestsDir}\"";
            var mode = exists ? "update" : "first-time submit";

            if (PublishDryRun)
                Serilog.Log.Information("[dry-run] {Id} -> {Mode}; would run: wingetcreate {Cmd}", WingetPackageId, mode, wingetCmd);
            else if (wingetcreate is null)
                Serilog.Log.Warning("wingetcreate unavailable; manifests left in {Dir} for a manual winget-pkgs PR.", manifestsDir);
            else if (string.IsNullOrEmpty(token))
                Serilog.Log.Warning("No WINGET_PAT and no gh token; manifests staged at {Dir} but NOT submitted.", manifestsDir);
            else
            {
                Serilog.Log.Information("{Id} -> {Mode}.", WingetPackageId, mode);
                RunProcess(wingetcreate, $"{wingetCmd} --token {token}", throwOnNonZero: true);
            }
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ExecutePublishChocolatey() {
            var version = RequireReleaseTag(nameof(PublishChocolatey));

            var choco = FindOnPath("choco.exe") ?? FindOnPath("choco");
            if (choco is null)
            {
                Serilog.Log.Warning("choco not on PATH; skipping the Chocolatey package.");
                return;
            }

            var url = ReleaseMsiUrl(version);
            var sha = Sha256Hex(AcquireMsi(version));
        var stage = StageChocolateyPackage(url, sha);

            RunProcess(choco,
                $"pack \"{stage / "vice-sharp.nuspec"}\" --version {version} --outputdirectory \"{ChocolateyOutputDir}\"",
                throwOnNonZero: true);

            var nupkg = ChocolateyOutputDir.GlobFiles($"vice-sharp.{version}.nupkg").FirstOrDefault()
                ?? throw new InvalidOperationException($"choco pack did not produce vice-sharp.{version}.nupkg.");

            if (PublishDryRun)
            {
                Serilog.Log.Information("[dry-run] packed {Nupkg}; would push it to chocolatey.org.", nupkg);
                return;
            }

            // Secrets reach the self-hosted release agent through its machine
            // environment (the same way PublishNuget reads NUGET_API_KEY).
            var chocoApiKey = Environment.GetEnvironmentVariable("CHOCO_API_KEY");
            if (string.IsNullOrWhiteSpace(chocoApiKey))
            {
                Serilog.Log.Warning("CHOCO_API_KEY not set; packed {Nupkg} but NOT pushing to chocolatey.org.", nupkg);
                return;
            }

            var (pushExit, pushOutput) = RunProcessCapture(choco,
                $"push \"{nupkg}\" --source https://push.chocolatey.org/ --api-key {chocoApiKey}");
            if (pushExit == 0)
            {
                Serilog.Log.Information("Pushed {Nupkg} to chocolatey.org (pending community moderation).", nupkg);
                return;
            }

            // chocolatey.org rejects a new version of a brand-new, not-yet-approved
            // package while a prior version is still in the moderation queue (403
            // Forbidden), and rejects an exact duplicate version (409 Conflict).
            // Neither is a build defect and a retry cannot help until moderation
            // clears, so warn and let the rest of the release stand rather than
            // reddening an otherwise-successful publish.
            if (IsChocoModerationRejection(pushOutput))
            {
                Serilog.Log.Warning(
                    "chocolatey.org rejected the push for {Nupkg} (moderation/duplicate; choco exit {Exit}). "
                    + "Package NOT updated - re-push once the pending version clears moderation.",
                    nupkg, pushExit);
                return;
            }

            throw new InvalidOperationException($"choco push failed with exit code {pushExit}.");
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void PublishGitHubReleaseAssets(string gh, string tag, string assetArgs, List<string> assets)
    {

            // Idempotent: create the release, or clobber-upload assets onto an
            // existing one so a re-run of the same tag does not fail.
            var exists = RunProcess(gh, $"release view {tag} --repo {GitHubRepo}", throwOnNonZero: false) == 0;
            if (exists)
            {
                Serilog.Log.Information("GitHub release {Tag} exists; uploading {Count} asset(s) with --clobber.", tag, assets.Count);
                RunProcess(gh, $"release upload {tag} {assetArgs} --clobber --repo {GitHubRepo}", throwOnNonZero: true);
            }
            else
            {
                RunProcess(gh, $"release create {tag} {assetArgs} --repo {GitHubRepo} --title {tag} --generate-notes", throwOnNonZero: true);
            }

            // gh can leave the release as a DRAFT, whose asset download URLs are
            // NOT public - which then 404s the winget/scoop/choco MSI download.
            // Explicitly publish it (idempotent when already published).
            RunProcess(gh, $"release edit {tag} --draft=false --repo {GitHubRepo}", throwOnNonZero: false);

            Serilog.Log.Information("GitHub release {Tag} published to {Repo} ({Count} asset(s)).", tag, GitHubRepo, assets.Count);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private static string FactoredWinPs(string command)
            {
                var process = ProcessTasks.StartProcess(
                    "powershell.exe",
                    $"-NoProfile -NonInteractive -Command \"{command}\"",
                    logOutput: false);
                process.WaitForExit();
                return string.Join('\n', process.Output.Select(o => o.Text)).Trim();
            }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void BuildXboxLocalOutput()
    {

            // 2. Build the head on the proven toolchain. GenerateProjectPriFile is
            //    EXPLICIT: incremental Build does not refresh resources.pri, and UWP
            //    loads page XAML from the pri - without it a XAML-only change deploys
            //    STALE UI (operator 2026-07-14: "None of that is what I asked for";
            //    the restyled HomePage.xbf was fresh while the layout pri still served
            //    the previous menu). Restore is the /restore SWITCH, not an entry
            //    target: /t:Restore,X evaluates the project ONCE, and after a fallback
            //    (dotnet) restore the stale nuget.g.targets does not import the MSIX
            //    targets, so GenerateProjectPriFile does not exist yet (MSB4057).
            //    /restore restores and then RE-EVALUATES before building.
            // Stamp the same product version the MSI uses so About (and assembly
            // metadata) show 1.2.N instead of the unstamped SDK default 1.0.0.0.
            var productVersion = MsiVersion;
            Serilog.Log.Information(
                "Stamping Xbox assemblies with Version/InformationalVersion={Version}",
                productVersion);

            var msbuild = ResolveVsMsBuild();
            var head = RootDirectory / "src" / "ViceSharp.Xbox" / "ViceSharp.Xbox.csproj";
            var build = ProcessTasks.StartProcess(
                msbuild,
                $"\"{head}\" /p:Configuration={XboxDeployConfiguration} /p:Platform=x64 " +
                $"/p:Version={productVersion} /p:AssemblyVersion={productVersion}.0 " +
                $"/p:FileVersion={productVersion}.0 /p:InformationalVersion={productVersion} " +
                $"/restore /t:Build,GenerateProjectPriFile /v:m /nologo",
                RootDirectory);
            build.WaitForExit();
            if (build.ExitCode != 0)
                throw new InvalidOperationException($"MSBuild failed with exit code {build.ExitCode}.");
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void LaunchXboxLocalPackage(string packageName)
    {

            // 5. Relaunch (opt-out via --xbox-launch false). Diagnostics:
            //    %LOCALAPPDATA%\Packages\<PFN>\LocalState\vicesharp.log
            if (XboxLaunch)
            {
                var familyName = FactoredWinPs($"(Get-AppxPackage -Name '{packageName}').PackageFamilyName");
                if (string.IsNullOrWhiteSpace(familyName))
                    throw new InvalidOperationException("Could not resolve the PackageFamilyName for launch.");

                FactoredWinPs($"Start-Process 'shell:AppsFolder\\{familyName}!App'");
                Serilog.Log.Information(
                    "Launched {Family}. Log: %LOCALAPPDATA%\\Packages\\{Family}\\LocalState\\vicesharp.log",
                    familyName, familyName);
            }
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void PublishMsiPayload(bool isDebugMsi, bool aotEnabled)
    {
            DotNetPublish(s =>
            {
                s = s
                    .SetProject(AvaloniaProject)
                    .SetConfiguration(Configuration)
                    .SetRuntime(MsiRuntimeIdentifier)
                    // Stamp the GitVersion semver into the published assembly (AssemblyVersion,
                    // FileVersion, InformationalVersion) so the running app can show it in the
                    // window title. Without this the exe stays at the default 1.0.0 and every
                    // deployed build looks identical. Matches the MSI ProductVersion below.
                    .SetVersion(MsiVersion)
                    .SetSelfContained(true)
                    .SetProperty("ILLinkTreatWarningsAsErrors", "false")
                    .SetProperty("DebugType", isDebugMsi ? "portable" : "none")
                    .SetProperty("DebugSymbols", isDebugMsi ? "true" : "false")
                    .SetProperty("DocumentationFile", string.Empty)
                    .SetProperty("GenerateDocumentationFile", "false")
                    .SetProperty("CopyDocumentationFilesFromPackages", "false");

                return aotEnabled
                    ? s.SetProperty("PublishAot", "true")
                    : s
                        .SetProperty("PublishAot", "false")
                        .SetProperty("PublishTrimmed", "true")
                        .SetProperty("TrimMode", "partial")
                        .SetProperty("PublishReadyToRun", "true")
                        .SetProperty("PublishSingleFile", "true")
                        .SetProperty("IncludeNativeLibrariesForSelfExtract", "true");
            });
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void PruneMsiPayload(bool isDebugMsi)
    {

            // Step 1b: prune oversized files we don't want in the MSI.
            // WiX 5's <Files Include="**"> harvest is all-or-nothing per
            // glob, so apply the exclusion here. The native PDBs are the
            // big ticket items (libSkiaSharp.pdb ~84 MB,
            // libHarfBuzzSharp.pdb ~21 MB) and end users never attach a
            // debugger from Program Files.
            string[] excludeGlobs = isDebugMsi
                ? ["**/*.xml", "**/*.dbg", "**/createdump.exe"]
                : ["**/*.pdb", "**/*.xml", "**/*.dbg", "**/createdump.exe"];
            long deletedBytes = 0;
            int deletedCount = 0;
            foreach (var glob in excludeGlobs)
            {
                foreach (var f in AvaloniaPublishDir.GlobFiles(glob))
                {
                    var size = new System.IO.FileInfo(f).Length;
                    f.DeleteFile();
                    deletedBytes += size;
                    deletedCount++;
                }
            }
            Serilog.Log.Information("Pruned {Count} debug/doc files from publish dir ({Bytes:N0} bytes / {Mb:F1} MB)",
                deletedCount, deletedBytes, deletedBytes / 1024.0 / 1024.0);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void BuildMsiInstaller(bool enableDebugGrpc)
    {

            // Step 2: build the WiX installer project.
            InstallerOutputDir.CreateOrCleanDirectory();
            Serilog.Log.Information(
                "Building installer wixproj with PublishedRoot={Root}, DebugGrpc={DebugGrpc}, RemoteControlPort={RemoteControlPort}",
                AvaloniaPublishDir,
                enableDebugGrpc,
                MsiRemoteControlPort);
            DotNetBuild(s => s
                .SetProjectFile(InstallerProject)
                .SetConfiguration(Configuration)
                .SetProperty("ProductVersion", MsiVersion)
                .SetProperty("PublishedRoot", AvaloniaPublishDir)
                .SetProperty("EnableDebugGrpc", enableDebugGrpc ? "true" : "false")
                .SetProperty("RemoteControlToken", enableDebugGrpc ? MsiRemoteControlToken : string.Empty)
                .SetProperty("RemoteControlPort", enableDebugGrpc ? MsiRemoteControlPort.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty));

            // Step 3: copy the produced MSI to artifacts/installer/.
            var built = (RootDirectory / "installer" / "bin" / "x64" / Configuration / "en-US")
                .GlobFiles("*.msi").FirstOrDefault();
            if (built is null || !built.FileExists())
                built = (RootDirectory / "installer" / "bin" / "x64" / Configuration)
                    .GlobFiles("*.msi").FirstOrDefault();
            if (built is null || !built.FileExists())
                throw new InvalidOperationException(
                    $"WiX did not produce an MSI under installer/bin/x64/{Configuration}. Check the wixproj build log.");

            built.CopyToDirectory(InstallerOutputDir, ExistsPolicy.FileOverwrite);
            var dest = InstallerOutputDir / built.Name;
            if (dest != MsiOutputPath)
                dest.Rename(MsiOutputPath.Name, ExistsPolicy.FileOverwrite);

            Serilog.Log.Information("MSI ready: {Path} ({Size:N0} bytes)", MsiOutputPath, new System.IO.FileInfo(MsiOutputPath).Length);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void WriteWingetVersionManifest(AbsolutePath manifestsDir, string version)
    {

            // Version manifest (root).
            var versionYaml =
$@"# yaml-language-server: $schema=https://aka.ms/winget-manifest.version.1.6.0.schema.json
PackageIdentifier: {WingetPackageId}
PackageVersion: {version}
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.6.0
";
            System.IO.File.WriteAllText(manifestsDir / $"{WingetPackageId}.yaml", versionYaml);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void WriteWingetInstallerManifest(AbsolutePath manifestsDir, string version, string sha)
    {

            // Installer manifest.
            var installerYaml =
$@"# yaml-language-server: $schema=https://aka.ms/winget-manifest.installer.1.6.0.schema.json
PackageIdentifier: {WingetPackageId}
PackageVersion: {version}
InstallerType: wix
Scope: machine
InstallModes:
  - silent
  - silentWithProgress
UpgradeBehavior: install
Installers:
  - Architecture: x64
    InstallerUrl: https://github.com/sharpninja/vice-sharp/releases/download/v{version}/ViceSharp.msi
    InstallerSha256: {sha}
    InstallerType: wix
ManifestType: installer
ManifestVersion: 1.6.0
";
            System.IO.File.WriteAllText(manifestsDir / $"{WingetPackageId}.installer.yaml", installerYaml);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void WriteWingetLocaleManifest(AbsolutePath manifestsDir, string version, string publisher)
    {

            // Default locale manifest.
            var localeYaml =
$@"# yaml-language-server: $schema=https://aka.ms/winget-manifest.defaultLocale.1.6.0.schema.json
PackageIdentifier: {WingetPackageId}
PackageVersion: {version}
PackageLocale: en-US
Publisher: {publisher}
PackageName: ViceSharp
License: GPL-2.0-or-later
ShortDescription: VICE-compatible Commodore 64 emulator (Avalonia GUI).
Description: |
  ViceSharp is a .NET 10 Commodore 64 emulator with VICE compatibility.
  This package installs the ViceSharp Avalonia desktop GUI: a full host
  with monitor, drive / tape attach, debug stepping, snapshot, frame
  capture, and cycle-accurate VIC-II / SID / CIA emulation.
Moniker: vicesharp
Tags:
  - commodore
  - c64
  - emulator
  - vice
PublisherUrl: https://github.com/sharpninja
PackageUrl: https://github.com/sharpninja/vice-sharp
ManifestType: defaultLocale
ManifestVersion: 1.6.0
";
            System.IO.File.WriteAllText(manifestsDir / $"{WingetPackageId}.locale.en-US.yaml", localeYaml);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private AbsolutePath StageChocolateyPackage(string url, string sha)
    {

            // Stage a copy of the package and inject the url + checksum into the
            // install script (the source stays a token template).
            var stage = ChocolateyOutputDir / "pkg";
            stage.CreateOrCleanDirectory();
            (stage / "tools").CreateDirectory();
            System.IO.File.Copy(ChocolateySourceDir / "vice-sharp.nuspec", stage / "vice-sharp.nuspec", overwrite: true);
            System.IO.File.Copy(ChocolateySourceDir / "tools" / "chocolateyuninstall.ps1", stage / "tools" / "chocolateyuninstall.ps1", overwrite: true);
            var install = System.IO.File.ReadAllText(ChocolateySourceDir / "tools" / "chocolateyinstall.ps1")
                .Replace("__URL__", url)
                .Replace("__SHA256__", sha);
            System.IO.File.WriteAllText(stage / "tools" / "chocolateyinstall.ps1", install);
        return stage;
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private (string ExpectedVersion, IReadOnlyCollection<AbsolutePath> Packages) ValidateNugetReleasePackages()
    {

            // PUBLISH-GATE: packages ship only from a tagged release commit
            // whose version is NEW: either a fresh minor (vX.Y.0, first tag
            // of its major.minor line) or a build-level increment within the
            // line (vX.Y.Z strictly above every existing vX.Y.* tag).
            // Guarantees published packages are exactly reproducible from a
            // tag and versions only move forward.
            var headTags = ProcessTasks.StartProcess("git", "tag --points-at HEAD", RootDirectory, logOutput: false)
                .AssertZeroExitCode()
                .Output.Select(o => o.Text.Trim())
                .Where(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^v\d+\.\d+\.\d+$", System.Text.RegularExpressions.RegexOptions.NonBacktracking))
                .ToList();
            Assert.True(headTags.Count == 1,
                $"PublishNuget requires HEAD to carry exactly one release tag (vX.Y.Z); found: [{string.Join(", ", headTags)}]");

            var releaseTag = headTags[0];
            var parts = releaseTag.TrimStart('v').Split('.');
            var releaseBuild = int.Parse(parts[2], global::System.Globalization.CultureInfo.CurrentCulture);

            var otherSameMinorBuilds = ProcessTasks.StartProcess("git", $"tag --list v{parts[0]}.{parts[1]}.*", RootDirectory, logOutput: false)
                .AssertZeroExitCode()
                .Output.Select(o => o.Text.Trim())
                .Where(t => t.Length > 0 && !string.Equals(t, releaseTag, global::System.StringComparison.Ordinal))
                .Select(t => int.Parse(t.Split('.')[2], global::System.Globalization.CultureInfo.CurrentCulture))
                .ToList();
            Assert.True(otherSameMinorBuilds.All(b => b < releaseBuild),
                $"PublishNuget requires {releaseTag} to be the highest build of the v{parts[0]}.{parts[1]}.* line; " +
                $"existing builds: [{string.Join(", ", otherSameMinorBuilds.OrderBy(b => b))}]");

            var expectedVersion = releaseTag.TrimStart('v');
            var packages = PackagesOutputDirectory.GlobFiles("*.nupkg");
            Assert.True(packages.Count > 0, $"no packages found in {PackagesOutputDirectory}");
            Assert.True(packages.All(p => p.Name.EndsWith($".{expectedVersion}.nupkg", StringComparison.OrdinalIgnoreCase)),
                $"packed versions do not match release tag {releaseTag}; repack from the tagged commit");
        return (expectedVersion, packages);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void MonitorNugetIndex(IReadOnlyCollection<AbsolutePath> packages, string expectedVersion)
    {

            // Resolution monitor: poll the v3 flat container until every
            // pushed id@version is queryable, up to 10 minutes. Timeout is
            // reported, not fatal (nuget.org indexing latency is not a
            // publish failure).
            var packageIds = packages
                .Select(p => p.NameWithoutExtension)
                .Select(n => n.Substring(0, n.Length - expectedVersion.Length - 1))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var pending = new HashSet<string>(packageIds, StringComparer.OrdinalIgnoreCase);
            var deadline = DateTime.UtcNow + TimeSpan.FromMinutes(10);
            using var http = new System.Net.Http.HttpClient();

            while (pending.Count > 0 && DateTime.UtcNow < deadline)
            {
                foreach (var id in pending.ToList())
                {
                    try
                    {
                        var url = $"https://api.nuget.org/v3-flatcontainer/{id.ToLowerInvariant()}/index.json";
                        var json = http.GetStringAsync(url).GetAwaiter().GetResult();
                        using var doc = JsonDocument.Parse(json);
                        var found = doc.RootElement.GetProperty("versions").EnumerateArray()
                            .Any(v => string.Equals(v.GetString(), expectedVersion, StringComparison.OrdinalIgnoreCase));
                        if (found)
                        {
                            pending.Remove(id);
                            Serilog.Log.Information("Resolved on nuget.org: {Id} {Version}", id, expectedVersion);
                        }
                    }
                    catch (Exception)
                    {
                        // 404 until first indexing; transient errors retry on
                        // the next sweep.
                    }
                }

                if (pending.Count > 0)
                    System.Threading.Thread.Sleep(TimeSpan.FromSeconds(20));
            }

            if (pending.Count == 0)
            {
                Serilog.Log.Information("All {Count} packages resolved on nuget.org at {Version}", packageIds.Count, expectedVersion);
            }
            else
            {
                Serilog.Log.Warning(
                    "Publish succeeded but {Count} package(s) not yet resolvable after 10 minutes (indexing latency): {Ids}",
                    pending.Count,
                    string.Join(", ", pending.OrderBy(i => i, global::System.Collections.Generic.Comparer<string>.Default)));
            }
        ReportNugetRegistry(http);
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void ReportNugetRegistry(System.Net.Http.HttpClient http)
    {

            // Registry listing: after the validated push, enumerate every
            // ViceSharp package nuget.org reports (search API), so the run
            // log records the full published surface. Non-fatal on search
            // hiccups.
            try
            {
                var searchJson = http
                    .GetStringAsync("https://azuresearch-usnc.nuget.org/query?q=ViceSharp&prerelease=true&take=100")
                    .GetAwaiter().GetResult();
                using var searchDoc = JsonDocument.Parse(searchJson);
                var listed = searchDoc.RootElement.GetProperty("data").EnumerateArray()
                    .Select(e => (
                        Id: e.GetProperty("id").GetString() ?? string.Empty,
                        Version: e.GetProperty("version").GetString() ?? string.Empty,
                        Downloads: e.TryGetProperty("totalDownloads", out var d) ? d.GetInt64() : 0))
                    .Where(e => e.Id.StartsWith("ViceSharp", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                Serilog.Log.Information("nuget.org lists {Count} ViceSharp package(s):", listed.Count);
                foreach (var entry in listed)
                    Serilog.Log.Information("  {Id} {Version} (downloads: {Downloads})", entry.Id, entry.Version, entry.Downloads);
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning("Package listing after publish failed (non-fatal): {Message}", ex.Message);
            }
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private string? ResolveWingetCreate()
    {

            // Submit the manifests as a PR to microsoft/winget-pkgs. Install the
            // Microsoft.WingetCreate .NET tool if it is not already on PATH, and
            // authenticate with WINGET_PAT or, failing that, the release agent's
            // gh CLI token.
            var wingetcreate = FindOnPath("wingetcreate.exe") ?? FindOnPath("wingetcreate");
            if (wingetcreate is null && !PublishDryRun)
            {
                // wingetcreate is NOT a dotnet global tool (not on nuget.org); it
                // ships as a standalone exe. Use the CURRENT build - the
                // /self-contained aka.ms link is stale at 1.0.4.0, while
                // /latest serves the current framework-dependent build.
                Serilog.Log.Information("wingetcreate not found; downloading the current standalone build.");
                var exe = TemporaryDirectory / "wingetcreate.exe";
                using (var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    var bytes = http.GetByteArrayAsync("https://aka.ms/wingetcreate/latest").GetAwaiter().GetResult();
                    System.IO.File.WriteAllBytes(exe, bytes);
                }
                wingetcreate = exe.FileExists() ? exe.ToString() : null;
                // The current build is framework-dependent and targets an older
                // .NET; roll forward to whatever runtime the agent has installed.
                Environment.SetEnvironmentVariable("DOTNET_ROLL_FORWARD", "LatestMajor");
            }
        return wingetcreate;
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private static void ValidateCoreNugetDependencies(string nuspec)
    {
            foreach (var dependencyId in new[]
                     {
                         "Microsoft.Extensions.Configuration.Abstractions",
                         "Microsoft.Extensions.Configuration",
                         "YamlDotNet",
                     })
            {
                Assert.True(
                    nuspec.Contains($"id=\"{dependencyId}\"", StringComparison.Ordinal),
                    $"nuspec is missing the {dependencyId} dependency");
            }
    }
}
