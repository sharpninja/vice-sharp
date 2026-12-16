using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>The identical assertions against the compiled emitter through a scripted driver.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class ObsEmitterImplementationTests
{
    private static readonly CompiledCFixture Fixture = new("obs-emitter", ["obs-emitter-driver.c", "obs-emitter.c"]);

    [Theory]
    [InlineData("empty")]
    [InlineData("single-read")]
    [InlineData("write-then-dummy")]
    [InlineData("ba-low-four")]
    [InlineData("resumed-prefetch")]
    [InlineData("stolen-idle")]
    [InlineData("mask-and-bounds")]
    [InlineData("xvic-rules")]
    public void Compiled_emitter_satisfies_identical_mock_proven_contract(string name) =>
        ObsEmitterContractTests.AssertProbe(new CompiledProbe(), name);

    private sealed class CompiledProbe : ObsEmitterContractTests.IObsEmitterProbe
    {
        public ObsEmitterContractTests.TraceResult Run(ObsEmitterContractTests.Rules rules, ObsEmitterContractTests.CycleInput[] inputs)
        {
            var ic = CultureInfo.InvariantCulture;
            string[] arguments = [rules.AecPhi1Low ? "1" : "0", rules.AecFromViciiPrefetch ? "1" : "0",
                .. inputs.Select(i => string.Join(':', i.Clock.ToString(ic), i.Kind ?? "-", i.Address.ToString(ic), i.Data.ToString(ic),
                    i.Mask.ToString(ic), i.BaHigh ? "1" : "0", i.Stolen ? "1" : "0", i.Phi1Data?.ToString(ic) ?? "-",
                    i.ViciiPrefetchCycles.ToString(ic)))];
            var result = Fixture.Run(arguments);
            if (!string.IsNullOrWhiteSpace(result.Error))
                throw new InvalidDataException("Unexpected C fixture stderr: " + result.Error);
            var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')).ToArray();
            return new ObsEmitterContractTests.TraceResult(result.ExitCode, lines);
        }
    }
}
