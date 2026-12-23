using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tooling;

sealed partial class Build
{
    [Parameter("Path to appimagetool or its executable AppImage. Defaults to appimagetool on PATH.")]
    readonly string AppImageTool = null!;

    Target PackAppImage => _ => _
        .Description("Build a self-contained Linux desktop AppImage.")
        .Executes(() => CreateAppImage(string.IsNullOrWhiteSpace(PackageVersionOverride)
            ? HeadReleaseTagVersion() ?? MsiVersion
            : PackageVersionOverride));

    Target PublishAppImage => _ => _
        .Description("Build and upload the Linux AppImage to the GitHub release for the tag on HEAD.")
        .Executes(() =>
        {
            var version = RequireReleaseTag(nameof(PublishAppImage));
            var image = CreateAppImage(version);
            if (PublishDryRun)
            {
                Serilog.Log.Information("[dry-run] Would upload {Image} to v{Version} on {Repository}.",
                    image, version, GitHubRepo);
                return;
            }

            var gh = FindOnPath("gh")
                ?? throw new InvalidOperationException("PublishAppImage requires an authenticated GitHub CLI.");
            RunProcess(gh, $"release upload v{version} \"{image}\" --repo {GitHubRepo}", throwOnNonZero: true);
        });

    AbsolutePath CreateAppImage(string version)
    {
        if (!OperatingSystem.IsLinux())
            throw new InvalidOperationException("AppImage packaging requires Linux.");
        if (!Regex.IsMatch(version, @"\A[0-9]+\.[0-9]+\.[0-9]+\z", RegexOptions.NonBacktracking))
            throw new InvalidOperationException("AppImage packaging requires a numeric X.Y.Z version.");

        var tool = string.IsNullOrWhiteSpace(AppImageTool) ? FindOnPath("appimagetool") : Path.GetFullPath(AppImageTool);
        if (tool is null || !File.Exists(tool))
            throw new InvalidOperationException("Install appimagetool or use --app-image-tool to point to its executable.");

        var (architecture, runtime) = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => ("x86_64", "linux-x64"),
            Architecture.Arm64 => ("aarch64", "linux-arm64"),
            _ => throw new InvalidOperationException("AppImage packaging supports x86_64 and aarch64 hosts only.")
        };
        var output = ArtifactsDirectory / "appimage" / version / architecture;
        var staging = output / "staging" / Guid.NewGuid().ToString("N");
        var appDir = PrepareAppImageDirectory(staging, runtime, version);
        var name = $"ViceSharp-{version}-{architecture}.AppImage";
        var stagedImage = staging / name;
        var image = output / name;
        var environment = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ARCH"] = architecture,
            ["VERSION"] = version,
            ["APPIMAGE_EXTRACT_AND_RUN"] = "1"
        };
        ProcessTasks.StartProcess(tool, $"--no-appstream --mksquashfs-opt=-no-xattrs \"{appDir}\" \"{stagedImage}\"", RootDirectory,
            environmentVariables: environment).AssertZeroExitCode();
        File.Move(stagedImage, image, overwrite: true);
        Serilog.Log.Information("Linux AppImage: {Image}", image);
        return image;
    }

    AbsolutePath PrepareAppImageDirectory(AbsolutePath staging, string runtime, string version)
    {
        var appDir = staging / "ViceSharp.AppDir";
        var payload = appDir / "usr" / "lib" / "vicesharp";
        var bin = appDir / "usr" / "bin";
        payload.CreateDirectory();
        bin.CreateDirectory();
        PublishLinuxDesktopPayload(payload, runtime, version);

        var desktop = File.ReadLines(RootDirectory / "packaging" / "arch" / "vicesharp.desktop")
            .Where(line => !line.StartsWith("TryExec=", StringComparison.Ordinal));
        File.WriteAllLines(appDir / "vicesharp.desktop", desktop);
        File.Copy(RootDirectory / "src" / "ViceSharp.Avalonia" / "Assets" / "vicesharp-icon.png",
            appDir / "vicesharp.png");
        File.CreateSymbolicLink(appDir / ".DirIcon", "vicesharp.png");
        File.Copy(RootDirectory / "COPYING", payload / "COPYING");
        NormalizeAppImageExecutables(payload);
        File.Copy(RootDirectory / "THIRD_PARTY_NOTICES.md", payload / "THIRD_PARTY_NOTICES.md");
        File.CreateSymbolicLink(appDir / "AppRun", "usr/lib/vicesharp/ViceSharp.Avalonia");
        File.CreateSymbolicLink(bin / "vicesharp", "../lib/vicesharp/ViceSharp.Avalonia");
        return appDir;
    }

    /// <summary>Preserve executable payload files as executable for everyone who mounts the AppImage.</summary>
    private static void NormalizeAppImageExecutables(AbsolutePath payload)
    {
        if (!OperatingSystem.IsLinux())
            return;

        foreach (var file in Directory.EnumerateFiles(payload, "*", SearchOption.AllDirectories))
        {
            var mode = File.GetUnixFileMode(file);
            if ((mode & UnixFileMode.UserExecute) == UnixFileMode.UserExecute)
                File.SetUnixFileMode(file, mode | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        }
    }
}
