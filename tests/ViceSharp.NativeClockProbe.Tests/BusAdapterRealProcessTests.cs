using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>The same cases against the real process: observer, adapter, unmodified gate adapter and gate on real pipes.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class BusAdapterRealProcessTests
{
    private static readonly CompiledCFixture Real = new("bus-adapter-real",
        ["bus-real-driver.c", "native-bus-double.c", "clock-observer.c", "bus-observer.c", "bus-adapter.c", "obs-emitter.c", "obs-fields-double.c", "gate-observer.c", "clock-gate.c", "snapshot-checkpoint-stub.c"],
        "-Wl,--wrap=vic_cycle", "-Wl,--wrap=mem_initialize_memory", "-Wl,--wrap=mem_mmu_translate",
        "-Wl,--wrap=mem_toggle_watchpoints", "-Wl,--wrap=vice_sharp_observe_clock");

    private sealed class ProcessProbe : BusAdapterFixtures.IBusAdapterProbe
    {
        public BusAdapterFixtures.AdapterObservation Run(BusAdapterFixtures.AdapterCase c)
        {
            var start = new ProcessStartInfo(Real.ExecutablePath)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Real.EvidenceDirectory
            };
            if (c.Wait) start.ArgumentList.Add("wait");
            if (c.Resume) start.ArgumentList.Add("resume");
            start.Environment["VICESHARP_BUS_RAW"] = "1";
            using var process = Process.Start(start) ?? throw new InvalidOperationException("driver did not start");
            var stdout = process.StandardOutput.BaseStream.CopyToMemoryAsync();
            Task<byte[]>? stderr = null;
            if (c.CloseStderr) process.StandardError.Close(); else stderr = process.StandardError.BaseStream.CopyToMemoryAsync();
            var input = process.StandardInput.BaseStream;
            input.Write(c.Input.Select(ch => (byte)ch).ToArray());
            input.Flush();
            process.StandardInput.Close();
            if (!process.WaitForExit(30_000)) { process.Kill(true); throw new TimeoutException($"{c.Name} timed out; not a passing gate"); }
            var outBytes = stdout.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            var errBytes = stderr?.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            var observed = new BusAdapterFixtures.AdapterObservation(process.ExitCode,
                errBytes is null ? null : new string(errBytes.Select(b => (char)b).ToArray()),
                new string(outBytes.Select(b => (char)b).ToArray()));
            File.AppendAllText(Path.Combine(Real.EvidenceDirectory, "bus-adapter-observations.log"),
                $"{DateTimeOffset.Now:O} case={c.Name} exit={observed.ExitCode} stderrHex={(errBytes is null ? "closed" : Convert.ToHexString(errBytes))} stdoutHex={Convert.ToHexString(outBytes)}\n");
            return observed;
        }
    }

    [Theory]
    [MemberData(nameof(BusAdapterFixtures.Cases), MemberType = typeof(BusAdapterFixtures))]
    public void Real_adapter_on_real_pipes_matches_the_contract(string name) =>
        BusAdapterFixtures.AssertAdapter(new ProcessProbe(), name);
}
