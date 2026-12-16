using System;
using System.Diagnostics;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Core;

namespace ViceSharp.TestHarness;

/// <summary>
/// Measures wall-clock time for a fixed number of emulated cycles.
/// Runs multiple iterations and reports average host cycles per emulated cycle.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Diagnostic/test benchmark infrastructure, not a performance acceptance test. Preserve the existing calculations and display behavior; no new product AC or performance conclusion is created. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public class PerformanceBenchmark
{
    public record BenchmarkResult(
        long TotalEmulatedCycles,
        long TotalHostTicks,
        double HostCyclesPerEmulatedCycle,
        double EmulatedCyclesPerSecond,
        TimeSpan WallClockTime,
        int Iterations
    );

    private readonly IMachine _machine;
    private readonly int _iterations;
    private readonly long _cyclesPerIteration;

    /// <summary>Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating.</summary>
    /// <param name="machine">The existing machine input to PerformanceBenchmark; values, defaults and evaluation order are preserved.</param>
    /// <param name="iterations">The existing iterations input to PerformanceBenchmark; values, defaults and evaluation order are preserved.</param>
    /// <param name="cyclesPerIteration">The existing cyclesPerIteration input to PerformanceBenchmark; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Diagnostic/test benchmark infrastructure, not a performance acceptance test. Preserve the existing calculations and display behavior; no new product AC or performance conclusion is created. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    public PerformanceBenchmark(IMachine machine, int iterations = 10, long cyclesPerIteration = 100000)
    {
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        _iterations = iterations;
        _cyclesPerIteration = cyclesPerIteration;
    }

    /// <summary>Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating.</summary>
    /// <returns>The original query, fixture, trait or diagnostic result without a new acceptance claim.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Diagnostic/test benchmark infrastructure, not a performance acceptance test. Preserve the existing calculations and display behavior; no new product AC or performance conclusion is created. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    public BenchmarkResult Run()
    {
        var totalHostTicks = 0L;
        var frequency = Stopwatch.Frequency;

        // Warm-up run (discarded)
        _machine.Reset();
        _machine.Clock.Step(_cyclesPerIteration);

        // Actual benchmark runs
        for (int i = 0; i < _iterations; i++)
        {
            _machine.Reset();

            var sw = Stopwatch.StartNew();
            _machine.Clock.Step(_cyclesPerIteration);
            sw.Stop();

            totalHostTicks += sw.ElapsedTicks;
        }

        var totalEmulatedCycles = _cyclesPerIteration * _iterations;
        var hostCyclesPerSecond = frequency; // Assuming 1 tick = 1 cycle for simplicity
        var hostCyclesPerEmulatedCycle = (double)totalHostTicks / totalEmulatedCycles;
        var emulatedCyclesPerSecond = totalEmulatedCycles / ((double)totalHostTicks / frequency);

        return new BenchmarkResult(
            TotalEmulatedCycles: totalEmulatedCycles,
            TotalHostTicks: totalHostTicks,
            HostCyclesPerEmulatedCycle: hostCyclesPerEmulatedCycle,
            EmulatedCyclesPerSecond: emulatedCyclesPerSecond,
            WallClockTime: TimeSpan.FromTicks(totalHostTicks),
            Iterations: _iterations
        );
    }

    /// <summary>Preserves the original GenerateReport test or fixture sequence.</summary>
    /// <param name="result">The original result test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Measure configured emulated-cycle iterations and format benchmark counters, CurrentCulture numbers and the existing diagnostic rating. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Diagnostic/test benchmark infrastructure, not a performance acceptance test. Preserve the existing calculations and display behavior; no new product AC or performance conclusion is created. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    public string GenerateReport(BenchmarkResult result)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine("=== VICE-Sharp Performance Benchmark ===");
        sb.AppendLine();
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Total emulated cycles: {result.TotalEmulatedCycles:N0}");
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Iterations:            {result.Iterations}");
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Cycles per iteration:  {result.TotalEmulatedCycles / result.Iterations:N0}");
        sb.AppendLine();
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Wall-clock time:       {result.WallClockTime.TotalSeconds:F3}s");
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Host cycles/emulated:  {result.HostCyclesPerEmulatedCycle:F2}");
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"Emulated cycles/sec:   {result.EmulatedCyclesPerSecond:N0}");
        sb.AppendLine();

        // Performance rating
        var rating = result.EmulatedCyclesPerSecond switch
        {
            >= 10_000_000 => "Excellent (>10 MHz)",
            >= 5_000_000 => "Good (>5 MHz)",
            >= 1_000_000 => "Acceptable (>1 MHz)",
            >= 500_000 => "Slow (>500 kHz)",
            _ => "Very slow (<500 kHz)"
        };

        sb.AppendLine($"Performance rating: {rating}");

        return sb.ToString();
    }
}