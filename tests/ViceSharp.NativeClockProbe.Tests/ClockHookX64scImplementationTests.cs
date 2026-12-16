using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>The identical assertions against the compiled x64sc hook through the real linker's --wrap=vicii_cycle.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class ClockHookX64scImplementationTests
{
    private static readonly CompiledCFixture Fixture = new("clock-probe-x64sc",
        ["x64sc-clock-driver.c", "native-vicii-double.c", "clock-observer-x64sc.c"], "-Wl,--wrap=vicii_cycle");

    [Theory]
    [InlineData("empty")]
    [InlineData("zero")]
    [InlineData("ba-low")]
    [InlineData("ba-mixed")]
    [InlineData("bounds")]
    public void Compiled_wrapper_satisfies_identical_mock_proven_contract(string name) =>
        ClockHookX64scContractTests.AssertProbe(new CompiledProbe(), name);

    private sealed class CompiledProbe : ClockHookX64scContractTests.IX64scClockProbe
    {
        public ClockHookX64scContractTests.TraceResult Run(ClockHookX64scContractTests.CycleInput[] inputs)
        {
            var arguments = inputs.SelectMany(input => new[]
            {
                input.Before.ToString(CultureInfo.InvariantCulture),
                input.AfterReal.ToString(CultureInfo.InvariantCulture),
                input.BaFlags.ToString(CultureInfo.InvariantCulture)
            }).ToArray();
            var result = Fixture.Run(arguments);
            var events = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line =>
                {
                    var fields = line.TrimEnd('\r').Split(',');
                    if (fields.Length != 3 || fields[0] is not ("real" or "observe" or "end"))
                        throw new InvalidDataException("Unexpected C fixture output: " + line);
                    return new ClockHookX64scContractTests.TraceEvent(fields[0],
                        ulong.Parse(fields[1], CultureInfo.InvariantCulture), int.Parse(fields[2], CultureInfo.InvariantCulture));
                }).ToArray();
            if (!string.IsNullOrWhiteSpace(result.Error))
                throw new InvalidDataException("Unexpected C fixture stderr: " + result.Error);
            return new ClockHookX64scContractTests.TraceResult(result.ExitCode, events);
        }
    }
}
