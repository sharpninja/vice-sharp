namespace ViceSharp.Avalonia;

/// <summary>
/// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel isolates settings
/// and desktop-owned host state for native entry and lifetime validation.
/// </summary>
/// <remarks>2026-12-18: FR-CFG-001/desktop-host-config-root resolves the per-user settings directory even before it exists.</remarks>
internal readonly record struct DesktopStatePaths(string SettingsDirectory, string LocalDataDirectory)
{
    internal const string OverrideVariable = "VICESHARP_DESKTOP_STATE_DIR";

    internal static DesktopStatePaths Current => Resolve(
        Environment.GetEnvironmentVariable(OverrideVariable),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "vice"),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    internal static DesktopStatePaths Resolve(string? stateRoot, string defaultSettings, string defaultLocalData)
    {
        if (string.IsNullOrWhiteSpace(stateRoot))
            return new(defaultSettings, defaultLocalData);

        if (!Path.IsPathFullyQualified(stateRoot))
            throw new ArgumentException($"{OverrideVariable} must be an absolute directory path.", nameof(stateRoot));

        var root = Path.GetFullPath(stateRoot);
        return new(Path.Join(root, "settings"), Path.Join(root, "data"));
    }
}
