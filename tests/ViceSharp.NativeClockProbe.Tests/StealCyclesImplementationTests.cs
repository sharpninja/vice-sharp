using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>The identical assertions against the compiled x64sc hook with --wrap=vicii_steal_cycles.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class StealCyclesImplementationTests
{
    private static readonly CompiledCFixture Fixture = new("steal-probe-x64sc",
        ["x64sc-steal-driver.c", "native-vicii-steal-double.c", "clock-observer-x64sc.c"],
        "-Wl,--wrap=vicii_cycle", "-Wl,--wrap=vicii_steal_cycles");

    [Theory]
    [InlineData("one")]
    [InlineData("three")]
    [InlineData("forty")]
    [InlineData("flags-mixed")]
    public void Compiled_wrapper_satisfies_identical_mock_proven_contract(string name) =>
        StealCyclesContractTests.AssertProbe(new CompiledProbe(), name);

    private sealed class CompiledProbe : StealCyclesContractTests.IStealProbe
    {
        public StealCyclesContractTests.TraceResult Run(StealCyclesContractTests.StealInput input)
        {
            string[] arguments = [input.StartClock.ToString(CultureInfo.InvariantCulture),
                .. input.BaSequence.Select(b => b.ToString(CultureInfo.InvariantCulture))];
            var result = Fixture.Run(arguments);
            var events = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line =>
                {
                    var f = line.TrimEnd('\r').Split(',');
                    if (f.Length != 4 || f[0] is not ("real" or "observe" or "end"))
                        throw new InvalidDataException("Unexpected C fixture output: " + line);
                    return new StealCyclesContractTests.TraceEvent(f[0], ulong.Parse(f[1], CultureInfo.InvariantCulture),
                        int.Parse(f[2], CultureInfo.InvariantCulture), int.Parse(f[3], CultureInfo.InvariantCulture));
                }).ToArray();
            if (!string.IsNullOrWhiteSpace(result.Error))
                throw new InvalidDataException("Unexpected C fixture stderr: " + result.Error);
            return new StealCyclesContractTests.TraceResult(result.ExitCode, events);
        }
    }
}
