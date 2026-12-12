using System.Diagnostics;
using Xunit;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>Runs the standalone console distribution through its shipped entry point.</summary>
[Trait("Category", "Integration")]
public sealed class ConsoleProcessSmokeTests
{
    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel preserves the debug-cart exit code in the standalone process.
    /// Exercises the full harness contract via the now-wired launcher entry (Program) with
    /// debugcart device + PRG load dispatch + bounded run + $D7FF exit code return.
    /// This is the "process" invocation path (Console.exe + flags + prg).
    ///
    /// Selected case: minimal PRG payload loaded at $C000 writes known value to $D7FF after
    /// launcher dispatch sets the CPU PC to the PRG load address.
    /// </summary>
    [Fact]
    public async Task ProcessSmoke_ViceTestbenchStyle_DebugCart_Prg_ExitCode()
    {
        var prgPath = Path.Combine(Path.GetTempPath(), $"vicesharp-debugcart-{Guid.NewGuid():N}.prg");
        try
        {
            File.WriteAllBytes(
                prgPath,
                [
                    0x00, 0xC0,
                    0xA9, 0x2A,
                    0x8D, 0xFF, 0xD7,
                    0x4C, 0x07, 0xC0
                ]);

            var psi = CreateConsoleStartInfo("-debugcart", "-limitcycles", "100000", prgPath);
            var result = await RunConsoleProcessAsync(psi, TimeSpan.FromSeconds(20));

            Assert.Equal(0x2A, result.ExitCode);
            Assert.Contains("DebugCart", result.StandardOutput);
            Assert.Contains("PRG dispatch PC set", result.StandardOutput);
            AssertNoApplicationFault(result);
        }
        finally
        {
            try { if (File.Exists(prgPath)) File.Delete(prgPath); } catch { /* best effort */ }
        }
    }

    /// <summary>
    /// 2026-11-28: TEST-APP-EXCEPTION-001/success-and-cancel verifies a bounded clean console run.
    /// Use case: Launch ViceSharp.Console.exe with -debugcart -limitcycles 100
    /// and no ROM/PRG. Should exit 0 (ROM-less C64, 100 cycles, no $D7FF write).
    /// </summary>
    [Fact]
    public async Task ProcessSmoke_RomLess_DebugCart_LimitCycles_ExitsZero()
    {
        var psi = CreateConsoleStartInfo("-debugcart", "-limitcycles", "100");
        var result = await RunConsoleProcessAsync(psi, TimeSpan.FromSeconds(20));

        Assert.Equal(0, result.ExitCode);
        AssertNoApplicationFault(result);
    }

    private static void AssertNoApplicationFault(ConsoleProcessResult result)
    {
        foreach (var output in new[] { result.StandardOutput, result.StandardError })
        {
            Assert.DoesNotContain("[Error 101]", output, StringComparison.Ordinal);
            Assert.DoesNotContain("[Critical 101]", output, StringComparison.Ordinal);
        }
    }

    private static async Task<ConsoleProcessResult> RunConsoleProcessAsync(
        ProcessStartInfo startInfo,
        TimeSpan timeout)
    {
        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {startInfo.FileName}.");

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        if (!await WaitForExitWithinAsync(process, timeout).ConfigureAwait(true))
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // The process may have exited between HasExited and Kill.
            }

            _ = await WaitForExitWithinAsync(process, TimeSpan.FromSeconds(5)).ConfigureAwait(true);

            var stdout = await ReadProcessOutputAsync(stdoutTask).ConfigureAwait(true);
            var stderr = await ReadProcessOutputAsync(stderrTask).ConfigureAwait(true);
            throw new TimeoutException(
                $"Console process did not exit within {timeout.TotalSeconds:F0}s. stdout={stdout} stderr={stderr}");
        }

        return new ConsoleProcessResult(
            process.ExitCode,
            await ReadProcessOutputAsync(stdoutTask).ConfigureAwait(true),
            await ReadProcessOutputAsync(stderrTask).ConfigureAwait(true));
    }

    private static async Task<bool> WaitForExitWithinAsync(Process process, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await process.WaitForExitAsync(cts.Token).ConfigureAwait(true);
            return true;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return false;
        }
    }

    private static async Task<string> ReadProcessOutputAsync(Task<string> outputTask)
    {
        var completed = await Task.WhenAny(outputTask, Task.Delay(TimeSpan.FromSeconds(5))).ConfigureAwait(true);
        if (!ReferenceEquals(completed, outputTask))
            return "<stream read timed out>";

        try
        {
            return await outputTask.ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            return $"<stream read failed: {ex.GetType().Name}: {ex.Message}>";
        }
    }

    private readonly record struct ConsoleProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError);

    private static ProcessStartInfo CreateConsoleStartInfo(params string[] arguments)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "fixtures", "console");
        var executable = OperatingSystem.IsWindows() ? "ViceSharp.Console.exe" : "ViceSharp.Console";
        var path = Path.Combine(directory, executable);
        if (!File.Exists(path))
            throw new FileNotFoundException("The standalone console fixture was not staged.", path);

        var startInfo = new ProcessStartInfo(path)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        return startInfo;
    }
}
