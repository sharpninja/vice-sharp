using System.Reflection;
using Avalonia.Headless.XUnit;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using Xunit;
using Xunit.Sdk;
using DesktopWindow = ViceSharp.Avalonia.MainWindow;
using HelperWindow = ViceSharp.AdhocHelper.MainWindow;

namespace ViceSharp.Heads.Tests;

/// <summary>TEST-UI-001/desktop-title-semver qualifies the desktop title version and verifies the actual windows use their build stamps.</summary>
public sealed class DesktopTitleVersionTests
{
    [Theory]
    [InlineData("ViceSharp 2.4.0-rc.1+ci.12", true)]
    [InlineData("ViceSharp 2.4.0", false)]
    [InlineData("ViceSharp 2.4.0-rc.1", false)]
    [InlineData("ViceSharp 2.4.0-rc.1+ci.12.sdkhash", false)]
    [InlineData("ViceSharp 1.0.0", false)]
    public void Title_assertions_reject_wrong_or_incomplete_package_versions(string title, bool expected)
    {
        void Verify() => AssertTitle("ViceSharp", "2.4.0-rc.1+ci.12", title);
        if (expected)
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    [AvaloniaFact]
    public void Both_windows_show_the_exact_application_version_stamp()
    {
        var scratch = Path.Combine(Path.GetTempPath(), $"vice-title-{Guid.NewGuid():N}");
        var desktop = new DesktopWindow(new SessionPersistence(scratch), new DisconnectedHostProtocolClient());
        var helper = new HelperWindow();
        try
        {
            AssertTitle("ViceSharp", ReadVersionStamp(typeof(DesktopWindow).Assembly), desktop.Title);
            AssertTitle("ViceSharp Ad-hoc Machine Helper", ReadVersionStamp(typeof(HelperWindow).Assembly), helper.Title);
        }
        finally
        {
            helper.Close();
            desktop.Close();
        }
    }

    private static string ReadVersionStamp(Assembly assembly) => Assert.IsType<string>(Assert.Single(
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>(), attribute =>
            string.Equals(attribute.Key, "ViceSharp.SemVer", StringComparison.Ordinal)).Value);

    private static void AssertTitle(string application, string version, string? title) =>
        Assert.Equal($"{application} {version}", title);
}
