#if ANDROID
using global::Android.App;
using global::Android.Content.PM;
using global::Android.OS;
using global::Avalonia;
using global::Avalonia.Android;
using ViceSharp.Abstractions;
using SharedApp = global::ViceSharp.Avalonia.App;

namespace ViceSharp.Host.AndroidHost;

/// <summary>
/// Android entry-point activity for the ViceSharp Avalonia host. Reuses the
/// shared <see cref="SharedApp"/> from <c>ViceSharp.Avalonia</c> so the
/// mobile shell does not duplicate UI code. PLATFORM-CROSS-001.
/// </summary>
[Activity(
    Label = "ViceSharp",
    Theme = "@style/Theme.AppCompat.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public sealed class MainActivity : AvaloniaMainActivity
{
    /// <summary>2026-11-26: FR-APP-EXCEPTION-001 boundary-coverage for Android activity startup.</summary>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        AppExceptionBoundary.Process.InstallProcessObservers();
        AppExceptionBoundary.Process.Run("android-entry", () => base.OnCreate(savedInstanceState));
    }
}

/// <summary>
/// Android application object that wires the Avalonia AppBuilder to the
/// shared ViceSharp <see cref="SharedApp"/>.
/// </summary>
// BRANDING-ICON-001: android:icon / android:roundIcon point at the generated
// launcher mipmaps (adaptive icon under API 26+, legacy square/round below).
[Application(
    Label = "ViceSharp",
    Icon = "@mipmap/ic_launcher",
    RoundIcon = "@mipmap/ic_launcher_round")]
public sealed class MainApplication : AvaloniaAndroidApplication<SharedApp>
{
    public MainApplication(nint javaReference, global::Android.Runtime.JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    /// <summary>2026-11-26: TR-APP-EXCEPTION-001 registration-lifecycle for Android application bootstrap.</summary>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        AppExceptionBoundary.Process.InstallProcessObservers();
        return AppExceptionBoundary.Process.Run("android-entry",
            () => base.CustomizeAppBuilder(builder).WithInterFont());
    }
}
#endif
