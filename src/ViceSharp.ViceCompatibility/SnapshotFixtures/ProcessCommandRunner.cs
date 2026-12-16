using System.Diagnostics;

namespace ViceSharp.ViceCompatibility.SnapshotFixtures;

/// <summary>
/// The production <see cref="ICommandRunner"/>: starts the observer with redirected streams, writes every stderr
/// line to the request's stderr file, keeps the <c>VICE_SNAP</c> records, drains stdout, and stops the process
/// when the wall-clock budget expires.
/// 2026-11-23, PLAN-NATIVERESTORE-001 D5b/R17. Reserves the per-run VICE log before launch and accepts the
/// pinned cycle-limit message from that file when the Windows observer leaves stdout empty.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-VSFLOCKSTEP-RESUME-001 tr-vsflockstep-resume-001-ac-1. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class ProcessCommandRunner : ICommandRunner
{
    private const string CycleLimitMessage = "cycle limit reached.";

    /// <inheritdoc />
    public CommandResult Run(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var start = CreateStartInfo(request);
        var snapshotLines = new List<string>();
        Directory.CreateDirectory(Path.GetDirectoryName(request.StderrPath)!);
        if (request.ViceLogPath is { } logPath)
        {
            using var log = File.Open(logPath, FileMode.CreateNew, FileAccess.Write);
        }
        using var stderrWriter = new StreamWriter(request.StderrPath, append: false);
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start '{request.FileName}'.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = Task.Run(() =>
        {
            while (process.StandardError.ReadLine() is { } line)
            {
                stderrWriter.WriteLine(line);
                if (line.StartsWith("VICE_SNAP,", StringComparison.Ordinal))
                    snapshotLines.Add(line);
            }
        });

        WritePermits(process, request);
        var timedOut = false;
        if (!process.WaitForExit(request.TimeoutMilliseconds))
        {
            timedOut = true;
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            process.WaitForExit();
        }
        stderrTask.Wait();
        stdoutTask.Wait();
        stderrWriter.Flush();
        var stdout = stdoutTask.Result;
        File.WriteAllText(request.StderrPath + ".stdout", stdout);
        var limitReached = stdout.Contains(CycleLimitMessage, StringComparison.Ordinal) ||
            (request.ViceLogPath is { } viceLogPath &&
                File.ReadLines(viceLogPath).Any(line => line.Contains(CycleLimitMessage, StringComparison.Ordinal)));
        return new CommandResult(timedOut ? -1 : process.ExitCode, timedOut, snapshotLines, limitReached);
    }

    /// <summary>2026-12-12: factor the existing observer launch setup without changing configuration order.</summary>
    private static ProcessStartInfo CreateStartInfo(CommandRequest request)
    {
        var start = new ProcessStartInfo(request.FileName)
        {
            WorkingDirectory = request.WorkingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in request.Arguments)
            start.ArgumentList.Add(argument);
        foreach (var (key, value) in request.Environment)
            start.Environment[key] = value;
        return start;
    }

    /// <summary>2026-12-12: preserve permit writes, tolerated pipe closure and final stdin closure.</summary>
    private static void WritePermits(Process process, CommandRequest request)
    {
        // One permit byte per cycle plus slack (the same shape Invoke-ObserverEquivalence.ps1 uses); the process stops
        // reading at its cycle limit and may exit before the slack is written, which is expected.
        if (request.PermitCycles > 0)
        {
            var permits = new byte[checked((int)Math.Min(request.PermitCycles * 2 + 4096, int.MaxValue))];
            Array.Fill(permits, (byte)'c');
            try
            {
                process.StandardInput.BaseStream.Write(permits, 0, permits.Length);
                process.StandardInput.BaseStream.Flush();
            }
            catch (IOException) { }
        }
        try { process.StandardInput.Close(); } catch (IOException) { }
    }
}
