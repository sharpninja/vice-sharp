using Nuke.Common;
using Nuke.Common.Tools.DotNet;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0047:Declare types in namespaces", Justification = "Retain the existing global Nuke Build entry-point identity across every partial declaration; introducing a namespace would change the bootstrap type contract during analyzer-only maintenance.")]
partial class Build
{
    [Parameter("Force a full rebuild (skip incremental caches)")]
    readonly bool ForceRebuild;

    Target CiGitHub => _ => _
        .Description("Full GitHub Actions CI pipeline")
        .DependsOn(Clean, Restore, Compile, Test, DeterminismTest)
        .Executes(() =>
        {
            Serilog.Log.Information("GitHub Actions CI pipeline complete");
        });

    Target CiAzure => _ => _
        .Description("Full Azure DevOps CI pipeline")
        .DependsOn(Clean, Restore, Compile, Test, DeterminismTest)
        .Executes(() =>
        {
            Serilog.Log.Information("Azure DevOps CI pipeline complete");
        });

    Target Commit => _ => _
        .Description("Stage changes and create a git commit")
        .Requires(() => CommitMessage)
        .Executes(() =>
        {
            Git($"add -A");
            Git($"commit -m \"{CommitMessage}\"");
        });

    [Parameter("Commit message for the Commit target")]
    readonly string? CommitMessage;

    Target SyncAzure => _ => _
        .Description("Retired: Azure DevOps is not used. Do not push azure.")
        .Executes(() =>
        {
            Git($"push azure");
        });

    Target SyncGithub => _ => _
        .Description("Push current branch to origin (GitHub; primary for CI/release)")
        .Executes(() =>
        {
            Git($"push origin");
        });

    Target RebuildAzure => _ => _
        .Description("Trigger a full rebuild on Azure DevOps pipeline (no commit)")
        .Executes(() =>
        {
            Serilog.Log.Information("RebuildAzure — trigger not yet configured");
        });

    Target RebuildGithub => _ => _
        .Description("Trigger a full rebuild on GitHub Actions (no commit)")
        .Executes(() =>
        {
            Serilog.Log.Information("RebuildGithub — trigger not yet configured");
        });

    static void Git(string arguments)
    {
        Nuke.Common.Tools.Git.GitTasks.Git(arguments);
    }
}
