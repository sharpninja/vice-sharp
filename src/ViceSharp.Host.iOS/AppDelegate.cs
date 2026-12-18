#if IOS
using global::Avalonia;
using global::Avalonia.iOS;
using global::Foundation;
using global::UIKit;
using ViceSharp.Abstractions;
using SharedApp = global::ViceSharp.Avalonia.App;

namespace ViceSharp.Host.iOSHost;

/// <summary>
/// iOS entry-point delegate for the ViceSharp Avalonia host. Reuses the shared
/// <see cref="SharedApp"/> from <c>ViceSharp.Avalonia</c> so the mobile shell
/// does not duplicate UI code. PLATFORM-CROSS-001.
/// </summary>
[Register("AppDelegate")]
public sealed class AppDelegate : AvaloniaAppDelegate<SharedApp>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
}

internal static class EntryPoint
{
    /// <summary>2026-11-26: FR-APP-EXCEPTION-001 boundary-coverage for UIKit bootstrap.</summary>
    public static void Main(string[] args)
    {
        AppExceptionBoundary.Process.InstallProcessObservers();
        AppExceptionBoundary.Process.Run("ios-entry", () => UIApplication.Main(args, null, typeof(AppDelegate)));
    }
}
#endif
