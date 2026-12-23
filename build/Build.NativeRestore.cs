using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using ViceSharp.Build.Testing;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

/// <summary>
/// PLAN-NATIVERESTORE-001 D2: the ordinary gate's load-log and TRX retention, the per-host fixture generation
/// target, the cross-host publication target and the cumulative real-bound VSF target (F05, R12, N11, N14).
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
partial class Build
{
    [Parameter("Test: path of the VICESHARP_NATIVE_LOAD_LOG file. Created empty before the test process starts; the target fails when it is missing or not empty afterwards (PLAN-NATIVERESTORE-001 D2, N11). Default artifacts/test-results/<timestamp>/native-load.log.")]
    readonly string NativeLoadLog = null!;

    [Parameter("Test and NativeSnapshotCompatibilityTest: directory that receives one TRX per project. Default artifacts/test-results/<timestamp>.")]
    readonly string TestResultsDirectory = null!;

    [Parameter("NativeSnapshotCompatibilityTest: the slice through which the real-bound VSF cases run (1, 2 or 3).")]
    readonly int NativeSnapshotThroughSlice;

    /// <summary>Run the selected source-derived regression methods together through the isolated native test harness.</summary>
    [Parameter("NativeSnapshotRuntimeTest: comma-separated fully qualified test methods for one native regression run.")]
    readonly string NativeSnapshotRuntimeMethods = null!;

    [Parameter("NativeSnapshotRuntimeTest: expected case count for the explicit native regression selection.")]
    readonly int NativeSnapshotRuntimeCaseCount;

    /// <summary>Optional data-row filter inside the explicit native method selection.</summary>
    /// <remarks>2026-12-12: Select current C64 rows from mixed-system theories without selecting deferred rows; default method selection is unchanged.</remarks>
    [Parameter("NativeSnapshotRuntimeTest: optional additional VSTest filter for rows of the explicitly selected methods.")]
    readonly string NativeSnapshotRuntimeCaseFilter = null!;

    [Parameter("NativeSnapshotRuntimeTest: compiled TestHarness output directory when using detached build artifacts.")]
    readonly string NativeSnapshotHarnessOutput = null!;

    /// <summary>2026-11-28, TEST-SNP-002. Run the native ABI contract without the managed runtime suite.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the native process contract for both machine leases.")]
    readonly bool NativeSnapshotRuntimeContractOnly;

    [Parameter("NativeRestoreRegressionTest: VSTest filter for the current Phase D managed regression group.")]
    readonly string PhaseDRegressionFilter = null!;

    /// <summary>2026-11-24, Phase E A2. Run the selected observer cases through the focused Nuke target.</summary>
    [Parameter("NativeRestoreRegressionTest: select the NativeClockProbe test project.")]
    readonly bool NativeClockProbeRegression;

    /// <summary>Selects compiler and trace integration cases separately from the isolated probe contracts.</summary>
    /// <remarks>2026-12-13: Preserve the operator's unit/integration boundary; the pinned runtime remains in NativeSnapshotRuntimeTest. This is gate maintenance with no new product acceptance criterion.</remarks>
    [Parameter("NativeRestoreRegressionTest: select the NativeClockProbe compiler/trace integration project, excluding the separately gated pinned runtime.")]
    readonly bool NativeClockProbeIntegrationRegression;

    /// <summary>2026-11-27, TEST-SNP-002. Select the focused native SID and 1541 cases.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the focused SID and 1541 cases.")]
    readonly bool NativeSnapshotDevicesOnly;

    /// <summary>2026-11-27. Select the public READY restore case for a focused runtime run.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run the public C64 READY restore case only.")]
    readonly bool NativeSnapshotPublicReadyOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the two stock armed CLI public restore cases.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 IRQ-after-CLI snapshot cases.")]
    readonly bool NativeSnapshotPublicCliOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the paused VIC-II raster IRQ public restore cases.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 raster IRQ snapshot cases.")]
    readonly bool NativeSnapshotRasterIrqOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-vic-collision-latches. Select the stock VIC-II collision checkpoint cases.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 VIC-II collision snapshot cases.")]
    readonly bool NativeSnapshotVicCollisionOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-vic-sprite-continuation. Select the stock VIC-II sprite continuations.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 VIC-II sprite snapshot cases.")]
    readonly bool NativeSnapshotVicSpriteOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-vic-light-pen. Select the native PAL light-pen continuations.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 VIC-II light-pen snapshot cases.")]
    readonly bool NativeSnapshotVicLightPenOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-vic-draw-continuation. Select the stock graphics comparator mocks.</summary>
    [Parameter("NativeSnapshotRuntimeTest: exercise only the scripted VIC-II graphics, border, and frame-start continuations.")]
    readonly bool NativeSnapshotVicDrawMockOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-vic-draw-continuation. Select both PAL models' draw continuations.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 VIC-II graphics, border, and frame-start snapshot cases.")]
    readonly bool NativeSnapshotVicDrawOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-fsdrive-filename. Select the staged FSDRIVE fixture comparator.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the scripted C64 FSDRIVE filename cases.")]
    readonly bool NativeSnapshotFsDriveMockOnly;

    /// <summary>2026-11-27, TEST-SNP-002 ac-c64-native-fsdrive-filename. Select the two PAL boards' serial continuations.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 FSDRIVE filename restore cases.")]
    readonly bool NativeSnapshotFsDriveOnly;

    /// <summary>2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Run the stock CIA2 pin projection.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public PAL CIA2 fast IEC pin cases.")]
    readonly bool NativeSnapshotFastIecOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the public keyboard and joystick snapshot cases.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 CIA1 input snapshot cases.")]
    readonly bool NativeSnapshotCia1InputOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the focused stock VIC bank and GLUE checkpoint comparison.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 GLUE bank switch cases.")]
    readonly bool NativeSnapshotGlueOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the isolated public TAP restore and eject case.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public C64 TAP restore case.")]
    readonly bool NativeSnapshotTapeProjectionOnly;

    [Parameter("Run only the stock C64 cassette selector cases on both PAL boards.")]
    readonly bool NativeSnapshotTapePortOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Check the empty transport alarm sequence on both PAL boards.</summary>
    [Parameter("Run only the stock C64 Datasette motor-stop cases.")]
    readonly bool NativeSnapshotDatasetteStopOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Select the mounted PLAY and native reattachment cases.</summary>
    [Parameter("Run only the stock C64 mounted TAP motor-stop cases.")]
    readonly bool NativeSnapshotMountedTapeStopOnly;

    [Parameter("Run only the C64 CIA timer-driven Port B snapshot cases on both PAL boards.")]
    readonly bool NativeSnapshotCiaPortBOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the active and IRQ-pending 1764 snapshots in isolation.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the two C64 REU1764 snapshots.")]
    readonly bool NativeSnapshotReuOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the public registered 1541 restore and topology rejection case.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the public 1541 restore case.")]
    readonly bool NativeSnapshotDriveTopologyOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the public 1541 restore against its stock VIA2 receipt.</summary>
    [Parameter("NativeSnapshotRuntimeTest: compare the restored 1541 guest VIA2 trace against the supplied receipt.")]
    readonly bool NativeSnapshotDriveGuestVia2Only;

    /// <summary>2026-11-27, TEST-SNP-002. Exercise the required mounted 1541 fixture through the public service.</summary>
    [Parameter("NativeSnapshotRuntimeTest: require the mounted 1541 fixture and replay its stock guest VIA2 trace.")]
    readonly bool NativeSnapshotMountedDriveOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the read-only installed GCR export against the pinned runtime.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the read-only 1541 GCR export case.")]
    readonly bool NativeSnapshotGcrOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the mounted GCR Port B binding against the pinned runtime.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the mounted 1541 VIA2 Port B continuation case.")]
    readonly bool NativeSnapshotGcrPortBOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the mounted and empty 1541 data-port bindings.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the 1541 VIA2 Port A and empty-mechanism bindings.")]
    readonly bool NativeSnapshotGcrPortAOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the scoped 1541 raw write and shared-port bindings.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run the mounted 1541 write circuit and affected port regressions.")]
    readonly bool NativeSnapshotGcrWriteOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the mounted 1541 seek and Port B regressions.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the mounted 1541 seeks and related Port B regressions.")]
    readonly bool NativeSnapshotGcrSeekOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the drive CPU SO branch and existing firmware read bindings.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the 1541 CPU branch overflow and related regressions.")]
    readonly bool NativeSnapshotDriveBranchOnly;

    /// <summary>2026-11-27, TEST-SNP-002. Run the drive CPU status, BIT and related SO regressions.</summary>
    [Parameter("NativeSnapshotRuntimeTest: run only the 1541 CPU status overflow and related regressions.")]
    readonly bool NativeSnapshotDriveStatusOnly;

    [Parameter("NativeSnapshotFixtureContractTest: run only the independent manifest preservation mock and its negative controls.")]
    readonly bool NativeSnapshotFixtureMocksOnly;

    [Parameter("NativeSnapshotFixtureContractTest: run the focused Slice 1 prerequisite and acceptance contract mocks.")]
    readonly bool NativeSnapshotFixtureAcceptanceMocksOnly;
    [Parameter("GenerateNativeSnapshotFixtures: directory holding xvic-observer (and x64sc-observer). Default artifacts/immutable-vice/<commit>/bin-<host>.")]
    readonly string ObserverBinDirectory = null!;

    [Parameter("GenerateNativeSnapshotFixtures: the VICE data root passed as -directory. Default artifacts/immutable-vice/<commit>/work-<host>/vice/data.")]
    readonly string ViceDataDirectory = null!;

    [Parameter("GenerateNativeSnapshotFixtures: output directory for candidates, stderr streams and receipts. Default artifacts/native-snapshot-fixtures/<timestamp>.")]
    readonly string FixtureOutputDirectory = null!;

    [Parameter("PublishNativeSnapshotFixtures: comma-separated candidate receipt directories of every host (the GenerateNativeSnapshotFixtures output of each).")]
    readonly string FixtureReceiptDirectories = null!;

    [Parameter("PublishNativeSnapshotFixtures: comma-separated required hosts, including both LAB-OMARCHY and PAYTON-LEGION2.")]
    readonly string FixtureRequiredHosts = DefaultFixtureRequiredHosts;

    const string PinnedViceCommit = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    internal const string DefaultFixtureRequiredHosts = "LAB-OMARCHY,PAYTON-LEGION2";

    static readonly string[] NativeSafeTestProjects =
    [
        "tests/ViceSharp.NativeClockProbe.Tests/ViceSharp.NativeClockProbe.Tests.csproj",
        "tests/ViceSharp.OracleContract.Tests/ViceSharp.OracleContract.Tests.csproj",
        "tests/ViceSharp.VsfCompatibility.Tests/ViceSharp.VsfCompatibility.Tests.csproj",
    ];

    /// <summary>
    /// The Slice 1 xvic fixtures and their model-specific instruction-boundary checkpoint clocks.
    /// 2026-11-23, PLAN-NATIVERESTORE-001 D5b/R17: use the exact clocks from the Linux
    /// 20261021T053000-phase-d-d5-linux/r17-probe-100002 receipts until two-host acceptance is measured.
    /// </summary>
    static readonly (string Id, string Model, string FileName, ulong Trigger, string[] Roms)[] XvicFixtures =
    [
        ("xvic-pal-unexpanded", "vic20", "ready-xvic-pal-unexpanded.vsf", 100_002, ["VIC20/basic-901486-01.bin", "VIC20/kernal.901486-07.bin", "VIC20/chargen-901460-03.bin"]),
        ("xvic-ntsc-unexpanded", "vic20ntsc", "ready-xvic-ntsc-unexpanded.vsf", 100_002, ["VIC20/basic-901486-01.bin", "VIC20/kernal.901486-06.bin", "VIC20/chargen-901460-03.bin"]),
    ];

    string HostTag => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";
    string RunStamp { get; } = DateTime.Now.ToString("yyyyMMddTHHmmss", global::System.Globalization.CultureInfo.CurrentCulture);

    AbsolutePath ResolvedTestResultsDirectory => TestResultsDirectory is { Length: > 0 }
        ? (AbsolutePath)Path.GetFullPath(TestResultsDirectory)
        : ArtifactsDirectory / "test-results" / RunStamp;

    AbsolutePath ResolvedNativeLoadLog => NativeLoadLog is { Length: > 0 }
        ? (AbsolutePath)Path.GetFullPath(NativeLoadLog)
        : ResolvedTestResultsDirectory / "native-load.log";

    AbsolutePath FixtureGeneratorProject => RootDirectory / "tools" / "ViceSharp.SnapshotFixtureGenerator" / "ViceSharp.SnapshotFixtureGenerator.csproj";

    /// <summary>Creates the empty load log before the test process starts (the audit interval begins before discovery, N16).</summary>
    AbsolutePath PrepareNativeLoadLog()
    {
        var log = ResolvedNativeLoadLog;
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        File.WriteAllText(log, string.Empty);
        return log;
    }

    /// <summary>
    /// The ROM root for a local Test run: null when VICESHARP_ROM_PATH or VICE_DATA_PATH is already set (the machine
    /// decides), otherwise the submodule's vendored data tree when it carries a C64 directory, otherwise null.
    /// </summary>
    string? ResolveLocalRomRoot()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VICESHARP_ROM_PATH")) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VICE_DATA_PATH")))
            return null;
        var vendored = RootDirectory / "native" / "vice" / "vice" / "data";
        return Directory.Exists(vendored / "C64") ? vendored.ToString() : null;
    }

    /// <summary>Fails when the load log is missing or holds any attempt (N11).</summary>
    static void AssertNativeLoadLogEmpty(AbsolutePath log)
    {
        if (!File.Exists(log))
            throw new InvalidOperationException($"Native load log missing after the run: {log}");
        var lines = File.ReadAllLines(log).Where(l => l.Length > 0).ToArray();
        if (lines.Length > 0)
            throw new InvalidOperationException($"Native load log is not empty ({lines.Length} attempt(s)): {string.Join(" | ", lines.Take(10))}");
        Serilog.Log.Information("Native load log {Log} exists and is empty", log);
    }

    Target GenerateNativeSnapshotFixtures => _ => _
        .Description("Per host: run xvic-observer twice per Slice 1 fixture at its approved instruction-boundary trigger, with the ROM allowlist and -seed 1. BLOCKED unless the write and MAINCPU clocks match the trigger (R17).")
        .DependsOn(Compile)
        .Executes(() =>
        {
            var bin = ObserverBinDirectory is { Length: > 0 } ? (AbsolutePath)Path.GetFullPath(ObserverBinDirectory) : ArtifactsDirectory / "immutable-vice" / PinnedViceCommit / ("bin-" + HostTag);
            var data = ViceDataDirectory is { Length: > 0 } ? (AbsolutePath)Path.GetFullPath(ViceDataDirectory) : ArtifactsDirectory / "immutable-vice" / PinnedViceCommit / ("work-" + HostTag) / "vice" / "data";
            var output = FixtureOutputDirectory is { Length: > 0 } ? (AbsolutePath)Path.GetFullPath(FixtureOutputDirectory) : ArtifactsDirectory / "native-snapshot-fixtures" / RunStamp;
            var observer = bin / (OperatingSystem.IsWindows() ? "xvic-observer.exe" : "xvic-observer");
            var host = Environment.MachineName;
            Directory.CreateDirectory(output);
            var blocked = new List<string>();
            var failed = new List<string>();
            foreach (var (id, model, _, trigger, roms) in XvicFixtures)
            {
                for (var run = 1; run <= 2; run++)
                {
                    var receipt = output / $"{id}-{host}-{run}.candidate.json";
                    var arguments = new List<string>
                    {
                        "generate", "--fixture-id", id, "--machine", "xvic", "--model", model, "--machine-arg", "-memory", "--machine-arg", "none",
                        "--trigger", trigger.ToString(System.Globalization.CultureInfo.InvariantCulture), "--observer", observer, "--data", data,
                        "--candidate", output / $"{id}-{host}-{run}.vsf", "--stderr", output / $"{id}-{host}-{run}.stderr", "--host", host, "--receipt", receipt,
                    };
                    foreach (var rom in roms) { arguments.Add("--rom"); arguments.Add(rom); }
                    var exit = RunFixtureGenerator(arguments);
                    Serilog.Log.Information("{Fixture} run {Run}: exit {Exit} (0 accepted candidate, 3 blocked, 1 failed); receipt {Receipt}", id, run, exit, receipt);
                    if (exit == 3) blocked.Add($"{id} run {run}");
                    else if (exit != 0) failed.Add($"{id} run {run}");
                }
            }
            Serilog.Log.Information("Candidate receipts in {Output}; classify across hosts with PublishNativeSnapshotFixtures --fixture-receipt-directories <this>,<other host>", output);
            if (blocked.Count > 0)
                throw new InvalidOperationException($"BLOCKER-R12-XVIC-CHECKPOINT on {host}: {string.Join(", ", blocked)}; no fixture written, candidates retained in {output}");
            if (failed.Count > 0)
                throw new InvalidOperationException($"fixture generation failed on {host}: {string.Join(", ", failed)}; see the receipts in {output}");
        });

    Target PublishNativeSnapshotFixtures => _ => _
        .Description("Cross-host: classify the candidate receipts of every host for each Slice 1 fixture; publish only an accepted fixture and its manifest entry; BLOCKED otherwise")
        .DependsOn(Compile)
        .Requires(() => FixtureReceiptDirectories)
        .Executes(() =>
        {
            var pathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var directories = FixtureReceiptDirectories.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(d => Path.TrimEndingDirectorySeparator(Path.GetFullPath(d))).Distinct(pathComparer).ToArray();
            var manifest = RootDirectory / "docs" / "requirements" / "oracles" / "vice-vsf-state-transfer-manifest.json";
            var fixtureDirectory = RootDirectory / "tests" / "ViceSharp.TestHarness" / "Fixtures" / "Vsf";
            var hosts = ResolveFixtureRequiredHosts(FixtureRequiredHosts);
            var blocked = new List<string>();
            foreach (var (id, _, fileName, trigger, _) in XvicFixtures)
            {
                var receipts = directories.SelectMany(d => Directory.EnumerateFiles(d, $"{id}-*.candidate.json")).OrderBy(p => p, StringComparer.Ordinal).ToArray();
                var classification = ArtifactsDirectory / "native-snapshot-fixtures" / RunStamp / $"{id}.classification.json";
                var blockers = RootDirectory / "docs" / "requirements" / "oracles" / "vice-vsf-fixture-blockers.json";
                var arguments = new List<string> { "classify", "--fixture-id", id, "--trigger", trigger.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "--vice-commit", PinnedViceCommit, "--out", classification, "--blockers", blockers };
                foreach (var r in receipts) { arguments.Add("--receipt"); arguments.Add(r); }
                foreach (var h in hosts) { arguments.Add("--host"); arguments.Add(h); }
                var exit = RunFixtureGenerator(arguments);
                if (exit != 0) { blocked.Add(id); continue; }
                var publish = new List<string> { "publish", "--classification", classification, "--receipt", receipts[0], "--fixture", fixtureDirectory / fileName, "--manifest", manifest, "--manifest-path", $"tests/ViceSharp.TestHarness/Fixtures/Vsf/{fileName}" };
                foreach (var h in hosts) { publish.Add("--host"); publish.Add(h); }
                if (RunFixtureGenerator(publish) != 0) blocked.Add(id + " (publish refused)");
            }
            if (blocked.Count > 0)
                throw new InvalidOperationException($"BLOCKER-R12-XVIC-CHECKPOINT: not published: {string.Join(", ", blocked)} (hosts {string.Join(", ", hosts)})");
        });

    /// <summary>
    /// Resolves the required publication hosts independently of the input receipts.
    /// 2026-11-23, PLAN-NATIVERESTORE-001 D5b/R17: require both measured lab hosts even with an explicit override.
    /// </summary>
    internal static string[] ResolveFixtureRequiredHosts(string value)
    {
        var hosts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (!DefaultFixtureRequiredHosts.Split(',').All(host => hosts.Contains(host, StringComparer.OrdinalIgnoreCase)))
            throw new ArgumentException($"Fixture publication requires both {DefaultFixtureRequiredHosts}.", nameof(value));
        return hosts;
    }

    int RunFixtureGenerator(IReadOnlyList<string> arguments)
    {
        var process = ProcessTasks.StartProcess(
            "dotnet",
            string.Join(' ', new[] { "run", "--project", FixtureGeneratorProject.ToString(), "--configuration", Configuration, "--no-build", "--" }.Concat(arguments.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a))),
            RootDirectory,
            logOutput: true);
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>
    /// Runs the focused managed fixture contracts without building or loading native VICE.
    /// 2026-11-23, PLAN-NATIVERESTORE-001 D5b/R17: retain a focused TRX for the fixture publication mock and binding.
    /// </summary>
    Target NativeSnapshotFixtureContractTest => _ => _
        .Description("Run the managed snapshot fixture contract tests and retain their TRX")
        .Executes(() =>
        {
            var project = RootDirectory / "tests" / "ViceSharp.VsfCompatibility.Tests" / "ViceSharp.VsfCompatibility.Tests.csproj";
            var results = ResolvedTestResultsDirectory / "native-snapshot-contract";
            var trx = results / "ViceSharp.VsfCompatibility.Tests.trx";
            var filter = NativeSnapshotFixtureMocksOnly
                ? "FullyQualifiedName~Publisher_ManifestPreservationMock"
                : NativeSnapshotFixtureAcceptanceMocksOnly
                    ? "FullyQualifiedName~VsfSlice1PrerequisiteContractTests|FullyQualifiedName~VsfSlice1ManifestAndResumeContractTests|FullyQualifiedName~NativeLaunchPreconditionContractTests|FullyQualifiedName~NativeLaunchPreconditionImplementationTests"
                    : "FullyQualifiedName~SnapshotFixtureGeneratorImplementationTests";
            Directory.CreateDirectory(results);
            DotNetTest(s => s.SetProjectFile(project).SetConfiguration(Configuration).SetFilter(filter)
                .SetResultsDirectory(results).SetLoggers("trx;LogFileName=ViceSharp.VsfCompatibility.Tests.trx"));
            var (passing, reason) = TrxOutcomes.Evaluate(TrxOutcomes.Summarize([trx]));
            if (!passing) throw new InvalidOperationException(reason);
            Serilog.Log.Information("Snapshot fixture contract: {Result}", reason);
        });

    /// <summary>
    /// 2026-11-27, PLAN-VSFLOCKSTEP-001 Slices 2 and 3, TEST-SNP-002.
    /// Retain the earlier C64 bridge and READY checks and add the full C64 continuation case selection.
    /// </summary>
    Target NativeSnapshotCompatibilityTest => _ => _
        .Description("Run the cumulative real VSF gate through the selected slice and report its retained outcomes.")
        .DependsOn(Compile)
        .Requires(() => NativeSnapshotThroughSlice >= 1 && NativeSnapshotThroughSlice <= 4)
        .Requires(() => NativeSnapshotThroughSlice == 1 || OperatingSystem.IsLinux())
        .Executes(ExecuteNativeSnapshotCompatibilityTest);

    /// <summary>2026-11-27. A fresh compatibility run needs its own evidence path.</summary>
    private static void AssertNewTrx(AbsolutePath file)
    {
        if (File.Exists(file))
            throw new InvalidOperationException($"Results already exist in {file}. Use a new test results directory.");
    }

    /// <summary>2026-11-27, TEST-SNP-002. Enable the additional MOS6569 READY case when its pinned evidence is supplied.</summary>
    private static bool HasMos6569ReadyFixture =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_MOS6569_READY_VSF"));

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-03. Keep real native process
    /// integration evidence outside the ordinary test and native-load audit.
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Run the managed binding using
    /// an isolated copy of the test output and both pinned libraries.
    /// </summary>
    Target NativeSnapshotRuntimeTest => _ => _
        .Description("Run the pinned Linux snapshot runtime through both native machine leases.")
        .DependsOn(Compile)
        .Requires(() => OperatingSystem.IsLinux())
        .Executes(() =>
        {
            var results = ResolvedTestResultsDirectory;
            Directory.CreateDirectory(results);
            if (!string.IsNullOrWhiteSpace(NativeSnapshotRuntimeMethods)
                || NativeSnapshotDevicesOnly || NativeSnapshotPublicReadyOnly || NativeSnapshotPublicCliOnly || NativeSnapshotTapeProjectionOnly
                || NativeSnapshotTapePortOnly || NativeSnapshotDatasetteStopOnly || NativeSnapshotMountedTapeStopOnly
                || NativeSnapshotCiaPortBOnly
                || NativeSnapshotReuOnly || NativeSnapshotDriveTopologyOnly || NativeSnapshotDriveGuestVia2Only || NativeSnapshotGcrOnly
                || NativeSnapshotGcrPortBOnly || NativeSnapshotGcrPortAOnly || NativeSnapshotGcrWriteOnly
                || NativeSnapshotGcrSeekOnly || NativeSnapshotDriveBranchOnly || NativeSnapshotDriveStatusOnly
                || NativeSnapshotRasterIrqOnly || NativeSnapshotVicCollisionOnly || NativeSnapshotVicSpriteOnly || NativeSnapshotVicLightPenOnly
                || NativeSnapshotVicDrawMockOnly || NativeSnapshotVicDrawOnly
                || NativeSnapshotFsDriveMockOnly || NativeSnapshotFsDriveOnly
                || NativeSnapshotFastIecOnly
                || NativeSnapshotCia1InputOnly || NativeSnapshotGlueOnly
                || NativeSnapshotMountedDriveOnly)
            {
                RunManagedSnapshotRuntimeBinding(results);
                return;
            }
            var project = RootDirectory / "tests" / "ViceSharp.NativeClockProbe.IntegrationTests" / "ViceSharp.NativeClockProbe.IntegrationTests.csproj";
            var vic20 = RootDirectory / "tests" / "ViceSharp.TestHarness" / "Fixtures" / "Vsf" / "ready-xvic-pal-unexpanded.vsf";
            DotNetTest(s => s.SetProjectFile(project).SetConfiguration(Configuration)
                .SetNoRestore(true).SetNoBuild(true)
                .SetFilter("FullyQualifiedName~NativeSnapshotRuntimeContractTests.Runtime_preserves_the_pinned_snapshot_boundary")
                .SetResultsDirectory(results).SetLoggers("trx;LogFileName=ViceSharp.NativeClockProbe.IntegrationTests.trx")
                .SetProcessEnvironmentVariable("VICESHARP_SNAPSHOT_RUNTIME_TEST_OUTPUT", results)
                .SetProcessEnvironmentVariable("VICESHARP_PINNED_VIC20_VSF", vic20));
            if (!NativeSnapshotRuntimeContractOnly)
                RunManagedSnapshotRuntimeBinding(results);
        });

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Stage the runtime where the
    /// production assembly resolver finds it, outside ordinary test output.
    /// 2026-11-26, ac-c64-native-tape-play-apply and ac-c64-native-tape-sense.
    /// Run each tape case in an isolated test process and require its TRX result.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
    /// Include the loaded 1541 mechanism under the dedicated native runtime.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Verify empty-drive restore and mapped reads.
    /// 2026-11-27, ac-c64-native-c1541-live-rotation-export. Check rotation after the native loader has finished.
    /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Validate the first mapped control write after restore.
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Validate the first complex Port B read after restore.
    /// 2026-11-27, ac-c64-native-c1541-guest-via2-resume. Observe the first real firmware mechanism accesses.
    /// 2026-11-27, ac-c64-native-c1541-taken-branch-resume. Check the restored firmware branch bus timing.
    /// 2026-11-27, ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read. Observe the mapped absolute instructions.
    /// 2026-11-27, ac-c64-native-c1541-ca2-consumes-byte-ready-edge. Verify the firmware's second PCR write.
    /// </summary>
    private void RunManagedSnapshotRuntimeBinding(AbsolutePath results, bool publicReadyOnly = false,
        bool c64Continuation = false, Action<string, string?>? record = null)
    {
        var (harness, isolated) = StageManagedSnapshotHarness(results);

        if (!c64Continuation && !publicReadyOnly && !string.IsNullOrWhiteSpace(NativeSnapshotRuntimeMethods))
        {
            NativeBindingRunSelectedNativeMethods(results, harness, isolated);
            return;
        }

        if (publicReadyOnly)
        {
            NativeBindingRunPublicReady(results, c64Continuation, record, harness, isolated);
            return;
        }
        if (!c64Continuation && NativeBindingRunFocusedBinding(results, c64Continuation, record, harness, isolated))
            return;

        if (c64Continuation)
            NativeBindingRunMountedDrive(results, record, harness, isolated);
        NativeBindingRunDriveTopology(results, record, harness, isolated);
        if (!c64Continuation && NativeSnapshotDriveTopologyOnly)
            return;

        NativeBindingRunC64Devices(results, record, harness, isolated);
        if (!c64Continuation && NativeSnapshotDevicesOnly)
            return;
        NativeBindingRunC64Continuation(results, c64Continuation, record, harness, isolated);
    }

    /// <summary>
    /// 2026-11-23, PLAN-NATIVERESTORE-001 D6/R18 and TR-BASELINE-CORRECTNESS-001 ac-01.
    /// Runs a focused group under the ordinary selection and native-load audit, retaining its TRX.
    /// </summary>
    /// <remarks>2026-12-13: Keep isolated probe contracts and environment-dependent compiler/trace cases in separate projects, preserving host selection, TRX and the native-load audit.</remarks>
    Target NativeRestoreRegressionTest => _ => _
        .Description("Run an explicitly selected Phase D managed regression group and retain its TRX")
        .DependsOn(Compile)
        .Requires(() => PhaseDRegressionFilter)
        .Executes(() =>
        {
            var results = ResolvedTestResultsDirectory;
            if (NativeClockProbeRegression && NativeClockProbeIntegrationRegression)
                throw new InvalidOperationException("Select either probe unit contracts or probe integration cases, not both.");
            var projectName = NativeClockProbeIntegrationRegression ? "ViceSharp.NativeClockProbe.IntegrationTests"
                : NativeClockProbeRegression ? "ViceSharp.NativeClockProbe.Tests" : "ViceSharp.TestHarness";
            var selection = NativeClockProbeIntegrationRegression ? NativeProbeCompilerIntegrationFilter() : OrdinaryTestFilter;
            var trxFileName = projectName + ".trx";
            var trx = results / trxFileName;
            var project = RootDirectory / "tests" / projectName / (projectName + ".csproj");
            Directory.CreateDirectory(results);
            var log = PrepareNativeLoadLog();
            var romRoot = ResolveLocalRomRoot();
            try
            {
                DotNetTest(s => s.SetProjectFile(project).SetConfiguration(Configuration)
                    .SetNoRestore(true).SetNoBuild(true).SetFilter($"({PhaseDRegressionFilter})&{selection}")
                    .SetResultsDirectory(results).SetLoggers($"trx;LogFileName={trxFileName}")
                    .SetProcessEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", log)
                    .When(_ => romRoot is not null, x => x.SetProcessEnvironmentVariable("VICESHARP_ROM_PATH", romRoot)));
                var (passing, reason) = TrxOutcomes.Evaluate(TrxOutcomes.Summarize([trx]));
                if (!passing) throw new InvalidOperationException(reason);
                Serilog.Log.Information("Phase D focused regression gate: {Result}", reason);
            }
            finally
            {
                AssertNativeLoadLogEmpty(log);
            }
        });

    /// <summary>Selects host-applicable native compiler/trace bindings while retaining the dedicated pinned-runtime gate.</summary>
    /// <returns>The explicit integration and host filter for the compiler/trace lane.</returns>
    /// <remarks>2026-12-13: Classification maintenance preserves every migrated case; the runtime contract is selected only by NativeSnapshotRuntimeTest.</remarks>
    private static string NativeProbeCompilerIntegrationFilter()
    {
        var filter = "Category=Integration&FullyQualifiedName!~NativeSnapshotRuntimeContractTests.Runtime_preserves_the_pinned_snapshot_boundary";
        if (!OperatingSystem.IsWindows())
            filter += "&Host!=Windows";
        if (!OperatingSystem.IsLinux())
            filter += "&Host!=Linux";
        return filter;
    }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    /// <remarks>2026-12-12, PLAN-NATIVERESTORE-001: Preserve the configuration-selector exception payload with its deliberate null parameter name.</remarks>
    private void NativeBindingRunSelectedNativeMethods(AbsolutePath results, AbsolutePath harness, AbsolutePath isolated)
    {
        var methods = NativeSnapshotRuntimeMethods.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).ToArray();
        RunNativeSnapshotBatch(results, harness, isolated, methods, NativeSnapshotRuntimeCaseCount, NativeSnapshotRuntimeCaseFilter);
    }

    /// <summary>2026-12-22, PLAN-VSFLOCKSTEP-001 task 5. Stage the shared harness and pinned runtimes for a native batch.</summary>
    private (AbsolutePath Harness, AbsolutePath Isolated) StageManagedSnapshotHarness(AbsolutePath results)
    {
        var runtime = Environment.GetEnvironmentVariable("VICESHARP_PINNED_SNAPSHOT_RUNTIME_DIR")
            ?? throw new InvalidOperationException("Set VICESHARP_PINNED_SNAPSHOT_RUNTIME_DIR for the native integration.");
        var harness = RootDirectory / "tests" / "ViceSharp.TestHarness";
        var source = string.IsNullOrWhiteSpace(NativeSnapshotHarnessOutput)
            ? harness / "bin" / Configuration.ToString() / "net10.0"
            : (AbsolutePath)Path.GetFullPath(NativeSnapshotHarnessOutput);
        var isolated = results / "managed-native-runtime";
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string destination = Path.Combine(isolated, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }

        foreach (string library in new[] { "libvice_x64.so", "libvice_xvic.so" })
            File.Copy(Path.Combine(runtime, library), isolated / library);
        return (harness, isolated);
    }

    /// <summary>2026-12-22, PLAN-VSFLOCKSTEP-001 task 5. Require the existing PAL and NTSC VIC-20 transfer and continuation cases.</summary>
    private void RunVic20CompatibilityStage(AbsolutePath results, Action<string, string?> record)
    {
        var output = results / "slice4-vic20-continuation";
        Directory.CreateDirectory(output);
        var (harness, isolated) = StageManagedSnapshotHarness(output);
        const string suite = "ViceSharp.TestHarness.Vic20.Vic20NativeSnapshotStagingTests.";
        RunNativeSnapshotBatch(output, harness, isolated,
        [
            suite + "Public_ready_restore_installs_the_1540_checkpoint",
            suite + "Stages_the_pinned_xvic_board_and_launch_fields",
            suite + "Stock_generic_block_rom_restores_through_the_public_service",
            suite + "Restores_optional_stock_board_roms",
            suite + "Checkpoint_mapped_cpu_bus_matches_pinned_xvic",
            suite + "Checkpoint_opcode_fetch_registers_match_diagnostic_xvic",
            suite + "Boot_mapped_cpu_state_matches_pinned_xvic",
            suite + "Saved_nmi_is_latched_independently_of_its_via_pin",
            suite + "Saved_released_irq_obeys_first_fetch_boundary",
            suite + "Timer_interrupt_pending_at_native_checkpoint_resumes_in_lockstep",
            suite + "Restored_interlace_fields_continue_at_the_pinned_xvic_raster",
            suite + "Public_restore_installs_expansion_cartridge_and_embedded_media",
            suite + "Restored_raster_registers_match_pinned_xvic_counter",
            suite + "Native_lease_does_not_inherit_raw_tracks_from_prior_snapshot",
            suite + "Public_restore_preserves_both_vic_i_draw_banks_and_their_write_pointer",
            suite + "Native_kernal_fetch_remains_independent_of_the_saved_data_rom"
        ], expectedCount: 47, record: record, checkpointOutput: output);
    }

    /// <summary>Run exactly the specified native methods and retain the results even when a cumulative lane fails.</summary>
    private void RunNativeSnapshotBatch(AbsolutePath results, AbsolutePath harness, AbsolutePath isolated,
        string[] methods, int expectedCount, string? caseFilter = null, Action<string, string?>? record = null,
        AbsolutePath? checkpointOutput = null)
    {
        if (methods.Length == 0 || methods.Any(method => !method.StartsWith("ViceSharp.TestHarness.", StringComparison.Ordinal)
            || method.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_'))))
            throw new ArgumentException("Supply fully qualified TestHarness methods.", paramName: null);

        const string trx = "ViceSharp.TestHarness.native-batch.trx";
        var path = results / trx;
        AssertNewTrx(path);
        var filter = string.Join("|", methods.Select(method => "FullyQualifiedName=" + method));
        if (!string.IsNullOrWhiteSpace(caseFilter))
            filter = $"({filter})&({caseFilter})";
        int exitCode = 0;
        DotNetTest(s =>
        {
            var settings = s.SetProjectFile(harness / "ViceSharp.TestHarness.csproj").SetConfiguration(Configuration)
                .SetNoRestore(true).SetNoBuild(true).SetOutput(isolated)
                .SetFilter(filter)
                .SetResultsDirectory(results).SetLoggers($"trx;LogFileName={trx}")
                .SetDiagnosticsFile(results / "vstest-diag.log").SetBlameHang(true).SetBlameHangTimeout("2m")
                .SetProcessEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", results / "managed-native-load.log")
                .SetProcessExitHandler(process => exitCode = process.ExitCode);
            return checkpointOutput is null ? settings
                : settings.SetProcessEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_OUTPUT", checkpointOutput);
        });
        if (!File.Exists(path))
        {
            var missingReport = $"Native regression process exited {exitCode} without {trx}.";
            if (record is null)
                throw new InvalidOperationException(missingReport);
            record(path, missingReport);
            return;
        }

        var summary = TrxOutcomes.Summarize([path]);
        var missing = methods.Except(summary.Cases.Select(item => item.FullName), StringComparer.Ordinal).ToArray();
        var (passing, reason) = TrxOutcomes.Evaluate(summary);
        Serilog.Log.Information("Native regression batch: {Result}. TRX: {Path}", reason, path);
        var failure = exitCode != 0 || !passing || missing.Length != 0
            || (expectedCount > 0 && summary.Total != expectedCount)
            ? $"Native regression batch exited {exitCode}. {reason}. Expected cases: {expectedCount}. Actual cases: {summary.Total}. Missing methods: {string.Join(", ", missing)}"
            : null;
        if (record is not null)
            record(path, failure);
        else if (failure is not null)
            throw new InvalidOperationException(failure);
    }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private bool NativeBindingRunFocusedBinding(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
        {
        if (NativeBindingFocusGroup1(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup2(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup3(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup4(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup5(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup6(results, c64Continuation, record, harness, isolated)) return true;
        if (NativeBindingFocusGroup7(results, c64Continuation, record, harness, isolated)) return true;
        return false;
    }


    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunC64Devices(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
        {
            NativeBindingRunGcr(results, record, harness, isolated);
            NativeBindingRunGcrPortB(results, record, harness, isolated);
            NativeBindingRunGcrPortA(results, record, harness, isolated);
            NativeBindingRunGcrWrite(results, record, harness, isolated);
            NativeBindingRunGcrSeek(results, record, harness, isolated);
            NativeBindingRunDriveOverflowBranches(results, record, harness, isolated);
            NativeBindingRunDriveOverflowStatus(results, record, harness, isolated);
            NativeBindingRunDriveBitOverflow(results, record, harness, isolated);
            NativeBindingRunDriveImmediateOverflow(results, record, harness, isolated);
            NativeBindingRunDriveMappedArithmetic(results, record, harness, isolated);
            NativeBindingRunDriveCompoundArithmetic(results, record, harness, isolated);
            NativeBindingRunDriveStackSequence(results, record, harness, isolated);

            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_restore_matches_CA2_consumption_of_the_pending_byte_ready_edge",
                "native-snapshot-1541-second-pcr", 1);
            NativeBindingRunTakenFirmwareBranch(results, record, harness, isolated);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_restore_clocks_first_absolute_via2_accesses",
                "native-snapshot-1541-absolute-via2", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_restore_matches_first_firmware_generated_via2_accesses",
                "native-snapshot-1541-guest-via2", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_install_continues_rotation_through_first_port_b_read",
                "native-snapshot-1541-first-port-b", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_install_resumes_rotation_before_the_first_pcr_write",
                "native-snapshot-1541-first-pcr", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationSnapshotTests.Native_lease_exports_live_rotation_separately_from_saved_anchors",
                "native-snapshot-1541-live-rotation", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationSnapshotTests.Native_first_lease_exports_simple_pending_rotation",
                "native-snapshot-1541-fresh-rotation", 1);
            NativeBindingRunEmptyMechanismPorts(results, record, harness, isolated);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeSidVoiceSnapshotTests.Native_resume_preserves_active_voice", "native-snapshot-sid", 2);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveCpuSnapshotTests.Native_lease_exports_paused_1541_cpu", "native-snapshot-1541-cpu", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaSnapshotTests.Native_lease_keeps_both_drive_vias_paused", "native-snapshot-1541-via", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveClockScheduleTests.Native_schedule_resumes_at_the_stock_stop_and_fraction",
                "native-snapshot-1541-clock", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveCpuInstallTests.Native_cpu_state_installs_on_the_registered_coordinated_drive",
                "native-snapshot-1541-cpu-install", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaInstallTests.Native_via_pair_resumes_at_the_stock_timer_and_irq_boundaries",
                "native-snapshot-1541-via-install", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaInstallTests.Native_drive_pushes_the_irq_frame_at_the_stock_source_clocks",
                "native-snapshot-1541-irq-entry", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaInstallTests.Native_drive_reads_the_irq_vector_and_first_handler_at_the_stock_source_clocks",
                "native-snapshot-1541-irq-vector", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaInstallTests.Native_drive_admits_the_already_pending_irq_at_the_restored_boundary",
                "native-snapshot-1541-pending-irq", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveViaInstallTests.Native_coordinated_apply_restores_saved_drive_iec_pulls_without_edges",
                "native-snapshot-1541-iec-restore", 1);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveMechanismSnapshotTests.Native_lease_exports_the_paused_drive_mechanism_without_advancing",
                "native-snapshot-1541-mechanism", 1);
        }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunC64Continuation(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
        {
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeSnapshotRuntimeBindingTests.Native_resume_projects", "native-snapshot", 1);
            if (!c64Continuation)
                NativeBindingRunPublicReady(results, c64Continuation, record, harness, isolated);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_CLI_IRQ_VSF"))
                || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64C_CLI_IRQ_VSF")))
                NativeBindingRunPublicCli(results, record, harness, isolated);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_RASTER_IRQ_VSF_DIR"))
                || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64C_RASTER_IRQ_VSF_DIR")))
                NativeBindingRunRasterIrq(results, record, harness, isolated);
            if (c64Continuation)
            {
                NativeBindingRunCia1Input(results, record, harness, isolated);
                NativeBindingRunGlue(results, record, harness, isolated);
                NativeBindingRunTapePort(results, record, harness, isolated);
                NativeBindingRunDatasetteStop(results, record, harness, isolated);
                NativeBindingRunMountedTapeStop(results, record, harness, isolated);
                NativeBindingRunCiaPortB(results, record, harness, isolated);
                NativeBindingRunVicCollision(results, record, harness, isolated);
                NativeBindingRunVicSprite(results, record, harness, isolated);
                NativeBindingRunVicLightPen(results, record, harness, isolated);
                NativeBindingRunVicDraw(results, record, harness, isolated);
                NativeBindingRunFsDrive(results, record, harness, isolated);
                NativeBindingRunFastIec(results, record, harness, isolated);
                NativeBindingRunBinding(results, record, harness, isolated, "C64ViceSnapshotStateBridgeTests.Native_board_restores_independent_processor_port_charge",
                    "native-snapshot-c64-port-charge", 2);
            }
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_REU_VSF")))
                NativeBindingRunReu(results, record, harness, isolated);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_VSF")))
            {
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeSnapshotTests.Native_resume_exports", "native-snapshot-tape-export", 1);
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeSnapshotTests.Native_resume_drives", "native-snapshot-tape-play", 1);
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeSnapshotTests.Native_resume_preserves_cassette_sense", "native-snapshot-tape-sense", 1);
                NativeBindingRunTapeProjection(results, record, harness, isolated);
            }
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_V0_VSF")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeSnapshotTests.Native_resume_uses_the_saved_v0_zero_gap", "native-snapshot-tape-v0", 1);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_LONG_GAP_VSF")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeSnapshotTests.Native_resume_preserves_long_gap_alarm_chunks", "native-snapshot-tape-long-gap", 1);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64C_SERIAL_VSF_DIR")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeCiaSerialSnapshotTests.Native_resume_preserves_serial_output", "native-snapshot-cia-serial", 6);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64C_IRQ_VSF_DIR")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeCiaInterruptSnapshotTests.Native_resume_preserves_acknowledged_interrupt", "native-snapshot-cia-irq", 2);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64_CIA2_PENDING_NMI_VSF")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeCia2NmiSnapshotTests.Native_resume_preserves_pending_nmi_independently", "native-snapshot-cia2-nmi", 4);
            if (c64Continuation || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VICESHARP_C64C_TOD_SIX_VSF")))
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeCiaTodSnapshotTests.Native_resume_preserves_tod", "native-snapshot-cia-tod", 3);
        }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunPublicReady(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
        {
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeSnapshotRuntimeBindingTests.Native_public_restore_resumes_the_pinned_ready_fixture",
                "native-snapshot-public-ready", 1);
            if (c64Continuation || HasMos6569ReadyFixture)
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeSnapshotRuntimeBindingTests.Native_public_restore_resumes_the_pinned_mos6569_ready_fixture",
                    "native-snapshot-mos6569-public-ready", 1);
        }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunPublicCli(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeSavedOpcodeTests.Native_public_restore_resumes_the_stock_armed_CLI",
                "native-snapshot-public-cli", 2);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunRasterIrq(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicRasterIrqTests.Native_public_restore_preserves_the_stock_raster_irq",
                "native-snapshot-raster-irq", 2);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunCia1Input(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeInputSnapshotTests.Native_public_restore_matches_stock_cia1_input",
                "native-snapshot-cia1-input", 2);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGlue(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
        {
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeGlueSnapshotTests.Native_public_glue_mos8565",
                "native-snapshot-glue-mos8565", 1, lineBufferStdout: true);
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeGlueSnapshotTests.Native_public_glue_mos6569",
                "native-snapshot-glue-mos6569", 1, lineBufferStdout: true);
        }

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunTapeProjection(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapeProjectionTests.Native_public_restore_tracks_the_embedded_tape_slot",
                "native-snapshot-tape-projection", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunTapePort(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeTapePortTests.Native_public_restore_preserves_the_stock_cassette_selection",
                "native-snapshot-tape-port", 4, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDatasetteStop(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDatasetteMotorStopTests.Native_public_restore_preserves_the_empty_datasette_motor_stop",
                "native-snapshot-datasette-stop", 4, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunMountedTapeStop(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeMountedDatasetteStopTests.Native_public_restore_matches_mounted_motor_stop_and_reattachment",
                "native-snapshot-mounted-tape-stop", 4, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunCiaPortB(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeCiaPortBSnapshotTests.Native_public_restore_replays_stock_cia_portb_outputs",
                "native-snapshot-cia-portb", 6, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunVicCollision(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicCollisionSnapshotTests.Native_public_restore_continues_stock_collision_reads",
                "native-snapshot-vic-collision", 10, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunVicSprite(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicSpriteSnapshotTests.Native_public_restore_continues_stock_sprite_dma",
                "native-snapshot-vic-sprite", 8, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunVicLightPen(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicLightPenSnapshotTests.Native_public_restore_continues_stock_light_pen",
                "native-snapshot-vic-light-pen", 8, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunVicDraw(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicDrawSnapshotTests.Native_public_restore_continues_stock_draw_pipeline",
                "native-snapshot-vic-draw", 10, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunFsDrive(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeFsDriveSnapshotTests.Native_public_restore_resumes_stock_filename_buffer",
                "native-snapshot-fsdrive", 8, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunFastIec(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeFsDriveSnapshotTests.Native_public_restore_matches_stock_fast_iec_pins",
                "native-snapshot-fast-iec", 2, lineBufferStdout: true);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunReu(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeReuSnapshotTests.Native_resume_exports", "native-snapshot-reu", 2);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveTopology(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_public_restore_requires_matching_1541",
                "native-snapshot-1541-public", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunMountedDrive(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_public_restore_resumes_the_stock_mounted_1541_via2",
                "native-snapshot-1541-mounted-guest-via2", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGcr(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541GcrTrackTests.Native_drive_exports_the_read_only_d64_as_exact_gcr_tracks",
                "native-snapshot-1541-gcr", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGcrPortB(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MountedPortBTests.Native_install_reads_the_active_gcr_through_via2_port_b",
                "native-snapshot-1541-gcr-port-b", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGcrPortA(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MountedPortATests.Native_port_a_resumes_the_shift_latch_and_media_transition_order",
                "native-snapshot-1541-gcr-port-a", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGcrWrite(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MountedWriteTests.Native_mapped_writes_rotate_before_replacing_the_latch",
                "native-snapshot-1541-gcr-write", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunGcrSeek(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MountedSeekTests.Native_via2_seek_preserves_the_bit_position_and_motor_order",
                "native-snapshot-1541-gcr-seek", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveOverflowBranches(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541OverflowBranchTests.Native_drive_overflow_branches_sample_the_mechanism_after_displacement",
                "native-snapshot-1541-branch-so", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveOverflowStatus(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541OverflowStatusTests.Native_drive_status_matches_stack_and_overflow_phase",
                "native-snapshot-1541-status-so", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveBitOverflow(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541BitOverflowTests.Native_drive_bit_matches_flags_and_overflow_phase",
                "native-snapshot-1541-bit-so", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveImmediateOverflow(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541ImmediateOverflowTests.Native_drive_immediate_arithmetic_matches_pinned_overflow_phase",
                "native-snapshot-1541-immediate-so", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveMappedArithmetic(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MappedArithmeticTests.Native_drive_mapped_arithmetic_matches_pinned_reads_and_so",
                "native-snapshot-1541-mapped-alu", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveCompoundArithmetic(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541MappedArithmeticTests.Native_drive_compound_arithmetic_matches_pinned_write_clocks_and_so",
                "native-snapshot-1541-rmw-alu", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunDriveStackSequence(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64Native1541StackSequenceTests.Native_drive_stack_matches_pinned_bus_and_cpu_state",
                "native-snapshot-1541-stack-sequence", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunTakenFirmwareBranch(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_restore_clocks_the_taken_firmware_branch_dummy_read",
                "native-snapshot-1541-taken-branch", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunEmptyMechanismPorts(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated) =>
            NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveMechanismInstallTests.Native_install_preserves_empty_mechanism_and_first_port_reads",
                "native-snapshot-1541-mechanism-install", 1);

    /// <summary>2026-12-12: Preserve the existing PLAN-NATIVERESTORE-001 binding operation and retained evidence contract.</summary>
    private void NativeBindingRunBinding(AbsolutePath results, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated, string method, string suffix, int expectedCount, bool lineBufferStdout = false)
        {
            string trx = $"ViceSharp.TestHarness.{suffix}.trx";
            var path = results / trx;
            AssertNewTrx(path);
            var project = harness / "ViceSharp.TestHarness.csproj";
            var filter = $"FullyQualifiedName~{method}";
            var logger = $"trx;LogFileName={trx}";
            var loadLog = results / "managed-native-load.log";
            int exitCode = 0;
            if (lineBufferStdout)
            {
                var stdbuf = ToolResolver.GetPathTool("stdbuf");
                var environment = Environment.GetEnvironmentVariables().Cast<DictionaryEntry>()
                    .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!, StringComparer.Ordinal);
                environment["VICESHARP_NATIVE_LOAD_LOG"] = loadLog;
                stdbuf($"-oL {DotNetPath} test {project} --configuration {Configuration} --no-restore --no-build --output {isolated} --filter {filter} --results-directory {results} --logger {logger}",
                    environmentVariables: environment,
                    exitHandler: process => exitCode = process.ExitCode);
            }
            else
            {
                DotNetTest(s => s.SetProjectFile(project).SetConfiguration(Configuration)
                    .SetNoRestore(true).SetNoBuild(true).SetOutput(isolated).SetFilter(filter)
                    .SetResultsDirectory(results).SetLoggers(logger)
                    .SetProcessEnvironmentVariable("VICESHARP_NATIVE_LOAD_LOG", loadLog)
                    .SetProcessExitHandler(process => exitCode = process.ExitCode));
            }
            string? failure = null;
            if (!File.Exists(path))
                failure = $"{method} exited {exitCode} without writing {trx}.";
            else
            {
                var summary = TrxOutcomes.Summarize([path]);
                if (exitCode != 0 || summary.Passed != expectedCount || summary.Total != expectedCount
                    || summary.Cases.Any(test => !test.FullName.Contains(method, StringComparison.Ordinal)))
                    failure = $"{method}: exit {exitCode}, expected {expectedCount} passing cases, got {summary.Passed} of {summary.Total} in {trx}.";
            }
            if (record is not null)
                record(path, failure);
            else if (failure is not null)
                throw new InvalidOperationException(failure);
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    /// <remarks>2026-12-13: integration project ownership maintenance preserves existing requirement context, category filters, all real assertions and runtime/native-probe gates; no new product or build AC.</remarks>
    private void ExecuteNativeSnapshotCompatibilityTest() {
            bool c64Continuation = NativeSnapshotThroughSlice >= 3;
            var results = ResolvedTestResultsDirectory / "native-snapshot";
            Directory.CreateDirectory(results);
            var trx = new List<string>();
            var incomplete = new List<string>();
            foreach (var project in NativeSafeTestProjects.Append("tests/ViceSharp.VsfCompatibility.IntegrationTests/ViceSharp.VsfCompatibility.IntegrationTests.csproj"))
            {
                var name = Path.GetFileNameWithoutExtension(project);
                var file = results / (name + ".trx");
                // Preserve the three native-safe discovery receipts and add the real integration owner.
                // Only the integration project is required to report real compatibility cases.
                FactoredRunCompatibilityGroup(results, trx, incomplete, RootDirectory / project, "Category=VsfSlice1Real", file,
                    requireCases: string.Equals(name, "ViceSharp.VsfCompatibility.IntegrationTests", global::System.StringComparison.Ordinal));
            }
        RunCompatibilityStage2(results, trx, incomplete, c64Continuation, RecordNativeOutcome);
        RunCompatibilityStage3(results, trx, incomplete, c64Continuation, RecordNativeOutcome);
        if (NativeSnapshotThroughSlice == 4)
            RunVic20CompatibilityStage(results, RecordNativeOutcome);
            var summary = TrxOutcomes.Summarize(trx);
            foreach (var c in summary.Cases)
                Serilog.Log.Information("{Outcome,-11} {Project} {Case} {Message}", c.Outcome, c.Project, c.FullName, string.Equals(c.Outcome, "Blocked", global::System.StringComparison.Ordinal) ? c.Message : "");
            var (passing, reason) = TrxOutcomes.Evaluate(summary);
            Serilog.Log.Information("NativeSnapshotCompatibilityTest through slice {Slice}: total {Total}, passed {Passed}, failed {Failed}, BLOCKED {Blocked}, skipped {Skipped}, not executed {NotExecuted}; {Reason}",
                NativeSnapshotThroughSlice, summary.Total, summary.Passed, summary.Failed, summary.Blocked, summary.Skipped, summary.NotExecuted, reason);
            if (!passing || incomplete.Count != 0 || summary.Total != summary.Passed)
                throw new InvalidOperationException("NativeSnapshotCompatibilityTest is not passing: " +
                    string.Join(". ", incomplete.Prepend(reason)));

            void RecordNativeOutcome(string path, string? failure)
            {
                if (File.Exists(path))
                    trx.Add(path);
                if (failure is not null)
                    incomplete.Add(failure);
            }
        }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void FactoredRunCompatibilityGroup(AbsolutePath results, List<string> trx, List<string> incomplete, AbsolutePath project, string filter, AbsolutePath file, bool requireCases = true)
            {
                AssertNewTrx(file);
                int exitCode = 0;
                DotNetTest(s => s
                    .SetProjectFile(project).SetConfiguration(Configuration).SetNoRestore(true).SetNoBuild(true)
                    .SetFilter(filter).SetResultsDirectory(results)
                    .SetProcessEnvironmentVariable("VICESHARP_VSF_RESUME_OUTPUT", results / "native-resume-evidence")
                    .SetLoggers($"trx;LogFileName={Path.GetFileName(file)}")
                    .SetProcessExitHandler(process => exitCode = process.ExitCode));
                if (!File.Exists(file) || (requireCases && TrxOutcomes.Summarize([file]).Total == 0))
                    incomplete.Add($"no cases reported for {Path.GetFileName(project)} in {file}");
                else
                    trx.Add(file);
                if (exitCode != 0)
                    incomplete.Add($"{Path.GetFileName(project)} exited {exitCode}");
            }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void FactoredRunHarnessClasses(AbsolutePath results, List<string> trx, List<string> incomplete, string[] classes, string filename, bool ordinaryOnly = false)
            {
                var harness = RootDirectory / "tests" / "ViceSharp.TestHarness" / "ViceSharp.TestHarness.csproj";
                var file = results / filename;
                var filter = string.Join("|", classes.Select(name => $"FullyQualifiedName~{name}"));
                FactoredRunCompatibilityGroup(results, trx, incomplete, harness, ordinaryOnly ? $"({filter})&{OrdinaryTestFilter}" : filter, file);
                if (!File.Exists(file))
                    return;

                var outcomes = TrxOutcomes.Summarize([file]);
                foreach (var name in classes.Where(name => !outcomes.Cases.Any(c => c.FullName.Contains(name, StringComparison.Ordinal))))
                    incomplete.Add($"no cases reported for {name} in {filename}");
            }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    private void RunCompatibilityStage2(AbsolutePath results, List<string> trx, List<string> incomplete, bool c64Continuation, Action<string, string?> RecordNativeOutcome)
    {
            if (NativeSnapshotThroughSlice >= 2)
            {
                FactoredRunHarnessClasses(results, trx, incomplete, [
                    "C64ViceSnapshotStateBridgeTests", "NativeSnapshotRestoreTransactionTests", "ViceNativeFactoryTests",
                    "ViceVsfEnvelopeValidatorTests", "SnapshotClockRestoreTests", "SnapshotServiceHostTests"
                ], "ViceSharp.TestHarness.slice2-managed.trx", ordinaryOnly: true);
                var native = results / "slice2-public-ready";
                Directory.CreateDirectory(native);
                RunManagedSnapshotRuntimeBinding(native, publicReadyOnly: true,
                    c64Continuation: c64Continuation, record: RecordNativeOutcome);
            }
    }

    /// <summary>2026-12-12: Preserve the existing operation, ordered side effects, fixture data and requirement mappings.</summary>
    /// <remarks>2026-12-13: integration project ownership maintenance preserves existing requirement context, category filters, all real assertions and runtime/native-probe gates; no new product or build AC.</remarks>
    private void RunCompatibilityStage3(AbsolutePath results, List<string> trx, List<string> incomplete, bool c64Continuation, Action<string, string?> RecordNativeOutcome)
    {
            if (c64Continuation)
            {
                var manifestProject = RootDirectory / "tests" / "ViceSharp.VsfCompatibility.IntegrationTests" /
                    "ViceSharp.VsfCompatibility.IntegrationTests.csproj";
                FactoredRunCompatibilityGroup(results, trx, incomplete, manifestProject, "Category=VsfSlice3Real",
                    results / "ViceSharp.VsfCompatibility.IntegrationTests.slice3-manifest.trx");
                FactoredRunHarnessClasses(results, trx, incomplete, [
                    "C64NativeSavedOpcodeTests", "C64NativeVicRasterIrqTests", "C64NativeInputSnapshotTests",
                    "C64NativeGlueSnapshotTests", "C64NativeTapePortTests", "C64NativeDatasetteMotorStopTests",
                    "C64NativeMountedDatasetteStopTests",
                    "C64NativeCiaPortBSnapshotTests", "C64NativeVicCollisionSnapshotTests",
                    "C64NativeVicSpriteSnapshotTests", "C64NativeVicLightPenSnapshotTests",
                    "C64Public1541GcrRestoreTests",
                    "C64StagedSnapshotReplayTests", "C64NativeDriveRotationResumeTests"
                ], "ViceSharp.TestHarness.slice3-managed.trx", ordinaryOnly: true);

                var native = results / "slice3-c64-continuation";
                Directory.CreateDirectory(native);
                RunManagedSnapshotRuntimeBinding(native, c64Continuation: true, record: RecordNativeOutcome);
            }
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup1(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotPublicReadyOnly)
            {
                NativeBindingRunPublicReady(results, c64Continuation, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotPublicCliOnly)
            {
                NativeBindingRunPublicCli(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotRasterIrqOnly)
            {
                NativeBindingRunRasterIrq(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotVicCollisionOnly)
            {
                NativeBindingRunVicCollision(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup2(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotVicSpriteOnly)
            {
                NativeBindingRunVicSprite(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotVicLightPenOnly)
            {
                NativeBindingRunVicLightPen(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotVicDrawMockOnly)
            {
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeVicDrawSnapshotTests.Mock_draw_pipeline_rejects_wrong_state_or_missing_boundaries",
                    "native-snapshot-vic-draw-mock", 10, lineBufferStdout: true);
                return true;
            }
            if (NativeSnapshotVicDrawOnly)
            {
                NativeBindingRunVicDraw(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup3(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotFsDriveMockOnly)
            {
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeFsDriveSnapshotTests.Mock_filename_buffer_rejects_incomplete_or_early_serial_updates",
                    "native-snapshot-fsdrive-mock", 8, lineBufferStdout: true);
                return true;
            }
            if (NativeSnapshotFsDriveOnly)
            {
                NativeBindingRunFsDrive(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotFastIecOnly)
            {
                NativeBindingRunFastIec(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotCia1InputOnly)
            {
                NativeBindingRunCia1Input(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup4(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotGlueOnly)
            {
                NativeBindingRunGlue(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotTapeProjectionOnly)
            {
                NativeBindingRunTapeProjection(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotTapePortOnly)
            {
                NativeBindingRunTapePort(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotDatasetteStopOnly)
            {
                NativeBindingRunDatasetteStop(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup5(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotMountedTapeStopOnly)
            {
                NativeBindingRunMountedTapeStop(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotCiaPortBOnly)
            {
                NativeBindingRunCiaPortB(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotReuOnly)
            {
                NativeBindingRunReu(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotGcrOnly)
            {
                NativeBindingRunGcr(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup6(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotGcrPortBOnly)
            {
                NativeBindingRunGcrPortB(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotGcrPortAOnly)
            {
                NativeBindingRunGcrPortA(results, record, harness, isolated);
                NativeBindingRunEmptyMechanismPorts(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotGcrWriteOnly)
            {
                NativeBindingRunGcrWrite(results, record, harness, isolated);
                NativeBindingRunGcrPortA(results, record, harness, isolated);
                NativeBindingRunGcrPortB(results, record, harness, isolated);
                NativeBindingRunEmptyMechanismPorts(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotGcrSeekOnly)
            {
                NativeBindingRunGcrSeek(results, record, harness, isolated);
                NativeBindingRunGcrPortB(results, record, harness, isolated);
                return true;
            }
        return false;
    }

    /// <summary>2026-12-12: Preserve focused native-binding guard order and stop at the first selected operation.</summary>
    private bool NativeBindingFocusGroup7(AbsolutePath results, bool c64Continuation, Action<string, string?>? record, AbsolutePath harness, AbsolutePath isolated)
    {
            if (NativeSnapshotDriveBranchOnly)
            {
                NativeBindingRunDriveOverflowBranches(results, record, harness, isolated);
                NativeBindingRunTakenFirmwareBranch(results, record, harness, isolated);
                NativeBindingRunEmptyMechanismPorts(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotDriveStatusOnly)
            {
                NativeBindingRunDriveStackSequence(results, record, harness, isolated);
                NativeBindingRunDriveCompoundArithmetic(results, record, harness, isolated);
                NativeBindingRunDriveMappedArithmetic(results, record, harness, isolated);
                NativeBindingRunDriveImmediateOverflow(results, record, harness, isolated);
                NativeBindingRunDriveBitOverflow(results, record, harness, isolated);
                NativeBindingRunDriveOverflowStatus(results, record, harness, isolated);
                NativeBindingRunDriveOverflowBranches(results, record, harness, isolated);
                NativeBindingRunEmptyMechanismPorts(results, record, harness, isolated);
                return true;
            }
            if (NativeSnapshotDriveGuestVia2Only)
            {
                NativeBindingRunBinding(results, record, harness, isolated, "C64NativeDriveRotationResumeTests.Native_public_restore_replays_the_stock_guest_via2_trace",
                    "native-snapshot-1541-guest-via2", 1);
                return true;
            }
            if (NativeSnapshotMountedDriveOnly)
            {
                NativeBindingRunMountedDrive(results, record, harness, isolated);
                return true;
            }
        return false;
    }

}
