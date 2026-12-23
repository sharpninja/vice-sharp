using Avalonia;
using System;
using ViceSharp.Abstractions;

namespace ViceSharp.Avalonia;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    /// <summary>2026-11-26: FR-APP-EXCEPTION-001 boundary-coverage and TR-APP-EXCEPTION-001 registration-lifecycle.</summary>
    /// <remarks>2026-12-18: FR-APP-EXCEPTION-001/desktop-state-config rejects invalid state configuration with exit code 2 before initializing Avalonia.</remarks>
    [STAThread]
    public static int Main(string[] args)
    {
        AppExceptionBoundary.Process.InstallProcessObservers();
        return AppExceptionBoundary.Process.Run("desktop-entry", () => RunDesktop(args));
    }

    /// <summary>Configures the environment and runs the Avalonia lifetime under the entry boundary.</summary>
    private static int RunDesktop(string[] args)
    {
        try
        {
            _ = DesktopStatePaths.Current;
        }
        catch (ArgumentException fault)
        {
            AppExceptionBoundary.Process.ReportTerminal("desktop-entry", fault);
            return 2;
        }

        // Enable live SID audio for the in-process emulator host by default.
        // Respect an explicit override (VICESHARP_AUDIO=0 disables it); test and
        // headless hosts leave it unset and run silently.
        if (Environment.GetEnvironmentVariable("VICESHARP_AUDIO") is null)
            Environment.SetEnvironmentVariable("VICESHARP_AUDIO", "1");

        // BUG-THROTTLE-001 (temporary): log the emulation worker's per-second
        // wall-time breakdown to %TEMP%/vicesharp-pump.log to locate the GUI
        // under-run. Respect an explicit override.
        if (Environment.GetEnvironmentVariable("VICESHARP_PUMP_DIAG") is null)
            Environment.SetEnvironmentVariable("VICESHARP_PUMP_DIAG", "1");

        return StartDesktopLifetime(BuildAvaloniaApp(), args);
    }

    /// <summary>2026-12-18: FR-APP-EXCEPTION-001/terminal-disposition reports failure after native desktop shutdown returns.</summary>
    internal static int StartDesktopLifetime(AppBuilder builder, string[] args)
    {
        builder.AfterSetup(static configured =>
        {
            if (configured.Instance is App application)
                application.EnableManagedDesktopShutdownStatus();
        });

        var exitCode = builder.StartWithClassicDesktopLifetime(args);
        return exitCode == 0 && builder.Instance is App { DesktopShutdownFault: not null } ? 1 : exitCode;
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
