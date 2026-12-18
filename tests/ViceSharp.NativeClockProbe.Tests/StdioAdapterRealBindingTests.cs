using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Phase C step 2: the 19 StdioAdapterFixtures cases bound to the real, unmodified adapter
/// (tools/immutable-vice/gate-observer.c and clock-gate.c), compiled with a force-included recording seam
/// (Fixtures/stdio-probe-io.h) whose results the fixture scripts. Same inputs, literal expectations and
/// assertion as StdioAdapterContractTests; nothing is weakened. FR-VICE-001 AC2/AC4; TR-VICE-ORACLE-001
/// AC2/AC3/AC5; TEST-VICE-001 AC2/AC4. See STDIO-ADAPTER-SLICE.md.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class StdioAdapterRealBindingTests
{
    static readonly CompiledCFixture Scripted = new("stdio-adapter-scripted",
        ["stdio-probe-driver.c", "gate-observer.c", "clock-gate.c"],
        "-include", Path.Combine(AppContext.BaseDirectory, "Fixtures", "stdio-probe-io.h"));

    /// <summary>Runs the real adapter once per input and parses the recorded trace.</summary>
    sealed class ScriptedProbe : StdioAdapterFixtures.IStdioAdapterProbe
    {
        public StdioAdapterFixtures.AdapterObservation Run(StdioAdapterFixtures.AdapterInput input)
        {
            var (exit, output, error) = Scripted.Run([input.Clock.ToString(), input.PublishResult.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
                input.FlushResult.ToString(global::System.Globalization.CultureInfo.CurrentCulture), input.ReadResult.ToString(global::System.Globalization.CultureInfo.CurrentCulture), input.ErrorFlag.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
                input.StopWriteResult.ToString(global::System.Globalization.CultureInfo.CurrentCulture), input.StopFlushResult.ToString(global::System.Globalization.CultureInfo.CurrentCulture)]);
            Assert.True(exit == 0, $"driver exit {exit}: {error}");
            var events = new List<StdioAdapterFixtures.StdioEvent>();
            bool? returned = null;
            int? status = null;
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')))
            {
                var parts = line.Split(' ');
                if (string.Equals(parts[0], "EV", global::System.StringComparison.Ordinal))
                    events.Add(new(parts[1], parts[2], string.Equals(parts[3], "-", global::System.StringComparison.Ordinal) ? "" :
                        new string(Convert.FromHexString(parts[3]).Select(b => (char)b).ToArray())));
                else if (string.Equals(parts[0], "END", global::System.StringComparison.Ordinal) && string.Equals(parts[1], "returned", global::System.StringComparison.Ordinal)) returned = true;
                else if (string.Equals(parts[0], "END", global::System.StringComparison.Ordinal) && string.Equals(parts[1], "exit", global::System.StringComparison.Ordinal)) { returned = false; status = int.Parse(parts[2], global::System.Globalization.CultureInfo.CurrentCulture); }
                else throw new InvalidOperationException($"unexpected driver line: {line}");
            }
            Assert.NotNull(returned);
            return new(returned.Value, status, [.. events]);
        }
    }

    [Theory]
    [MemberData(nameof(StdioAdapterFixtures.Cases), MemberType = typeof(StdioAdapterFixtures))]
    public void Real_adapter_matches_the_mock_contract_case(string name) =>
        StdioAdapterFixtures.AssertAdapter(new ScriptedProbe(), name);
}
