using BenchmarkDotNet.Running;
using System.Globalization;

namespace ViceSharp.Benchmarks;

/// <summary>
/// BenchmarkDotNet harness entry point.
/// Run via: dotnet run -c Release --project tests/ViceSharp.Benchmarks
///
/// Special arg: --perf-probe runs the quick stopwatch perf probe instead of
/// BenchmarkDotNet (for Phase 1 PERF-TUNING-001 cycle-per-second snapshot).
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length > 0 && string.Equals(args[0], "--perf-probe", global::System.StringComparison.Ordinal))
        { return RunPerfProbe(args); }

        if (args.Length > 0 && string.Equals(args[0], "--runframe-probe", global::System.StringComparison.Ordinal))
        { return RunFrameProbe(args); }

        if (args.Length > 0 && string.Equals(args[0], "--native-probe", global::System.StringComparison.Ordinal))
        { return RunNativeProbe(args); }

        if (args.Length > 0 && string.Equals(args[0], "--pubsub-probe", global::System.StringComparison.Ordinal))
        { return RunPubSubProbe(args); }

        if (args.Length > 0 && string.Equals(args[0], "--perf-compare", global::System.StringComparison.Ordinal))
        { return RunPerfComparison(args); }

        var switcher = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly);
        switcher.Run(args);
        return 0;
    }

    /// <summary>2026-12-12: Preserve this benchmark command's parsing, execution order and output.</summary>
    private static int RunPerfProbe(string[] args) {
            long budget = args.Length > 1 && long.TryParse(args[1], global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.CurrentCulture, out var b)
                ? b
                : PerfProbe.DefaultBudgetCycles;
            var (cycles, elapsed, cps) = PerfProbe.Run(budget);
            var realtimePct = cps / PerfProbe.PalCyclesPerSecond * 100.0;
            Console.WriteLine($"PerfProbe: cycles={cycles:N0} elapsed={elapsed.TotalMilliseconds:F2}ms cycles/sec={cps:N0} pct-realtime={realtimePct:F2}%");
            return 0;
        }

    /// <summary>2026-12-12: Preserve this benchmark command's parsing, execution order and output.</summary>
    private static int RunFrameProbe(string[] args) {
            var warmupFrames = args.Length > 1 && int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var warmup)
                ? warmup
                : RunFramePerfProbe.DefaultWarmupFrames;
            var measuredFrames = args.Length > 2 && int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var measured)
                ? measured
                : RunFramePerfProbe.DefaultMeasuredFrames;
            var result = RunFramePerfProbe.Run(warmupFrames, measuredFrames);
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"RunFramePerfProbe: architecture={result.ArchitectureName} warmup={result.WarmupFrames} frames={result.MeasuredFrames} median={result.MedianMilliseconds:F3}ms p95={result.P95Milliseconds:F3}ms min={result.MinMilliseconds:F3}ms max={result.MaxMilliseconds:F3}ms allocated={result.AllocatedBytes:N0} bytes target-met={result.MeetsTarget}"));
            return 0;
        }

    /// <summary>2026-12-12: Preserve this benchmark command's parsing, execution order and output.</summary>
    private static int RunNativeProbe(string[] args) {
            long budget = args.Length > 1 && long.TryParse(args[1], global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.CurrentCulture, out var nb)
                ? nb
                : PerfProbe.DefaultBudgetCycles;
            string? model = args.Length > 2 ? args[2] : null;
            try
            {
                var (cycles, elapsed, cps) = NativeViceBaseline.Run(budget, model);
                var realtimePct = cps / PerfProbe.PalCyclesPerSecond * 100.0;
                Console.WriteLine($"NativeViceBaseline: model={model ?? "default"} cycles={cycles:N0} elapsed={elapsed.TotalMilliseconds:F2}ms cycles/sec={cps:N0} pct-realtime={realtimePct:F2}%");
                return 0;
            }
            catch (NotSupportedException ex)
            {
                Console.WriteLine($"NativeViceBaseline: SKIPPED - {ex.Message}");
                return 0;
            }
        }

    /// <summary>2026-12-12: Preserve this benchmark command's parsing, execution order and output.</summary>
    private static int RunPubSubProbe(string[] args) {
            var messageCount = args.Length > 1 && int.TryParse(args[1], global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.CurrentCulture, out var pc)
                ? pc
                : PubSubPerfProbe.DefaultMessageCount;
            var result = PubSubPerfProbe.Run(messageCount);
            Console.WriteLine($"PubSubPerfProbe: messages={result.MessageCount:N0} publish-one={result.PublishOneSubscriberNs:F2}ns publish-three={result.PublishThreeSubscribersNs:F2}ns publish-packed={result.PublishPackedPayloadNs:F2}ns pool-rent-return={result.MessagePoolRentReturnNs:F2}ns arena-alloc={result.PayloadArenaAllocateNs:F2}ns allocated={result.AllocatedBytes:N0} bytes");
            return 0;
        }

    /// <summary>2026-12-12: Preserve this benchmark command's parsing, execution order and output.</summary>
    private static int RunPerfComparison(string[] args) {
            long budget = args.Length > 1 && long.TryParse(args[1], global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.CurrentCulture, out var cb)
                ? cb
                : PerfProbe.DefaultBudgetCycles;
            var (_, mElapsed, mCps) = PerfProbe.Run(budget);
            var mPct = mCps / PerfProbe.PalCyclesPerSecond * 100.0;
            Console.WriteLine($"managed: cycles/sec={mCps:N0} pct-realtime={mPct:F2}% elapsed={mElapsed.TotalMilliseconds:F2}ms");
            try
            {
                var (_, nElapsed, nCps) = NativeViceBaseline.Run(budget);
                var nPct = nCps / PerfProbe.PalCyclesPerSecond * 100.0;
                Console.WriteLine($"native:  cycles/sec={nCps:N0} pct-realtime={nPct:F2}% elapsed={nElapsed.TotalMilliseconds:F2}ms");
                Console.WriteLine($"ratio managed/native: {mCps / nCps:F3}x");
            }
            catch (NotSupportedException ex)
            {
                Console.WriteLine($"native:  SKIPPED - {ex.Message}");
            }
            return 0;
        }
}
