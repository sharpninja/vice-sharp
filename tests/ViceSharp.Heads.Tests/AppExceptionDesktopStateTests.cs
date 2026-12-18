using ViceSharp.Avalonia;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.Heads.Tests;

/// <summary>Qualifies isolated settings and local state for the shipped desktop runtime check.</summary>
public sealed class AppExceptionDesktopStateTests
{
    [Theory]
    [InlineData("expected")]
    [InlineData("settings-leak")]
    [InlineData("local-data-leak")]
    [InlineData("merged-folders")]
    public void State_isolation_assertions_reject_shared_paths(string scenario)
    {
        var root = Path.Join(Path.GetTempPath(), "sample-desktop-root");
        var settings = scenario is "settings-leak" ? Path.GetTempPath() : Path.Join(root, "settings");
        var data = scenario is "local-data-leak" ? Path.GetTempPath()
            : Path.Join(root, scenario is "merged-folders" ? "settings" : "data");
        void Verify() => AssertIsolated(root, settings, data);

        if (scenario is "expected")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    private static void AssertIsolated(string root, string settings, string data)
    {
        Assert.Equal(Path.Join(root, "settings"), settings);
        Assert.Equal(Path.Join(root, "data"), data);
    }

    [Fact]
    public void Resolved_settings_and_local_data_use_the_process_root()
    {
        var root = Path.Join(Path.GetTempPath(), "desktop-state-root");
        var resolved = DesktopStatePaths.Resolve(root, "default-settings", "default-data");
        AssertIsolated(root, resolved.SettingsDirectory, resolved.LocalDataDirectory);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Absent_override_preserves_the_existing_profile_paths(string? root)
    {
        var resolved = DesktopStatePaths.Resolve(root, "default-settings", "default-data");
        Assert.Equal("default-settings", resolved.SettingsDirectory);
        Assert.Equal("default-data", resolved.LocalDataDirectory);
    }

    [Fact]
    public void Relative_root_fails_before_constructing_desktop_owners()
    {
        var fault = Assert.Throws<ArgumentException>(() =>
            DesktopStatePaths.Resolve("relative-state", "default-settings", "default-data"));
        Assert.Contains(DesktopStatePaths.OverrideVariable, fault.Message, StringComparison.Ordinal);
    }
}
