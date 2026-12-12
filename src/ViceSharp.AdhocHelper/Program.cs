using Avalonia;
using System;
using ViceSharp.Abstractions;

namespace ViceSharp.AdhocHelper;

/// <summary>
/// Entry point for the ad-hoc machine YAML helper desktop app.
/// </summary>
internal static class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things
    // aren't initialized yet and stuff might break.
    /// <summary>2026-11-26: FR-APP-EXCEPTION-001 boundary-coverage for the helper's independent lifetime.</summary>
    [STAThread]
    public static void Main(string[] args)
    {
        AppExceptionBoundary.Process.InstallProcessObservers();
        AppExceptionBoundary.Process.Run("helper-entry", () => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args));
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
