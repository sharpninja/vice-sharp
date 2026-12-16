using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-BUS-001 ac-cpu-grant/ac-vic-grant.
/// Clock decisions from mainc64cpu.c:112-128 and reu.c:816-850,1288-1375.
/// </summary>
public sealed class C64Reu1764ArbitrationTests
{
    /// <summary>Input clock boundaries for a request, retained DMA, or completion.</summary>
    private sealed record Boundary(bool CpuRead, bool VicBa, bool ReuBa, bool Request,
        bool Transfer, bool Completion, char Executed);

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-cpu-grant. A pending request waits for both a CPU read and release of existing VIC BA.</summary>
    [Fact]
    public void Request_gate_assertions_reject_mandatory_hold_during_cpu_writes()
    {
        AssertScript(RequestBoundaries(), "PPSTF", "PPSTF", 0, 'H');
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. The REU skips a new sprite-0 BA for its own post-read check.</summary>
    [Fact]
    public void Read_gate_assertions_reject_using_cpu_ba_for_the_late_sprite_check()
    {
        AssertScript(ReadBoundaries(), "STHHTF", "STHHTF", 1, 'H');
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. Two consecutive post-write BA returns cause a stall and final extra clock.</summary>
    [Fact]
    public void Terminal_write_gate_assertions_reject_missing_extra_clock_or_early_finish()
    {
        AssertScript(WriteBoundaries(terminal: true), "STHHHHF", "STHHHHF", 3, 'F');
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. A nonterminal write resumes after the video grant with no extra terminal idle.</summary>
    [Fact]
    public void Nonterminal_write_gate_assertions_reject_extra_clock_after_vic_releases()
    {
        AssertScript(WriteBoundaries(terminal: false), "STHHTTF", "STHHTTF", 4, 'H');
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-cpu-grant and ac-vic-grant. Bind all proven ownership boundaries.</summary>
    [Theory]
    [InlineData("PPSTF")]
    [InlineData("STHHTF")]
    [InlineData("STHHHHF")]
    [InlineData("STHHTTF")]
    public void Arbitration_matches_mock_proven_clock_boundaries(string expected)
    {
        var boundaries = expected switch
        {
            "PPSTF" => RequestBoundaries(),
            "STHHTF" => ReadBoundaries(),
            "STHHHHF" => WriteBoundaries(terminal: true),
            _ => WriteBoundaries(terminal: false)
        };
        var arbiter = new Reu1764BusArbiter();
        List<char> actual = [];
        foreach (var boundary in boundaries)
        {
            var decision = arbiter.Select(boundary.CpuRead, boundary.VicBa, boundary.ReuBa,
                boundary.Request, boundary.Transfer, boundary.Completion);
            actual.Add(decision.ToString()[0]);
            if (decision is Reu1764BusAction.Start or Reu1764BusAction.Transfer)
                arbiter.RecordTransfer(boundary.Executed == 'R' ? Reu1764DmaPhase.Read : Reu1764DmaPhase.Write);
        }
        Assert.Equal(expected, new string(actual.ToArray()));
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-cpu-grant. Test pending CPU writes and the VIC's initial priority separately.</summary>
    private static Boundary[] RequestBoundaries() =>
    [
        new(false, false, false, true, false, false, '-'),
        new(true, true, true, true, false, false, '-'),
        new(true, false, false, true, false, false, 'R'),
        new(true, false, false, false, true, false, 'R'),
        new(true, false, false, false, false, true, '-')
    ];

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. Test the distinct late REU BA sample followed by ordinary BA.</summary>
    private static Boundary[] ReadBoundaries() =>
    [
        new(true, false, false, true, false, false, 'R'),
        new(true, true, false, false, true, false, 'R'),
        new(true, true, true, false, true, false, '-'),
        new(true, true, true, false, true, false, '-'),
        new(true, false, false, false, true, false, 'R'),
        new(true, false, false, false, false, true, '-')
    ];

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. The second true write check follows the second byte's grant.</summary>
    private static Boundary[] WriteBoundaries(bool terminal) =>
    [
        new(true, false, false, true, false, false, 'W'),
        new(true, true, true, false, true, false, 'W'),
        new(true, true, true, false, !terminal, terminal, '-'),
        new(true, true, true, false, !terminal, terminal, '-'),
        new(true, false, false, false, !terminal, terminal, terminal ? '-' : 'W'),
        new(true, terminal, terminal, false, !terminal, terminal, terminal ? '-' : 'W'),
        new(true, false, false, false, false, true, '-')
    ];

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-vic-grant. The mock emits a decision on every input boundary.</summary>
    private static void AssertScript(Boundary[] inputs, string expected, string script, int corruptIndex, char wrongAction)
    {
        string Execute(Boundary[] rows, string observations)
        {
            var scriptedInputs = new Queue<(Boundary Boundary, char Decision)>(inputs.Zip(observations));
            List<char> decisions = [];
            foreach (var request in rows)
            {
                var expectedRequest = scriptedInputs.Dequeue();
                Assert.Equal(expectedRequest.Boundary, request);
                decisions.Add(expectedRequest.Decision);
            }
            Assert.Empty(scriptedInputs);
            return new string([.. decisions]);
        }

        Assert.Equal(expected, Execute(inputs, script));
        var wrong = script.ToCharArray();
        wrong[corruptIndex] = wrongAction;
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, Execute(inputs, new string(wrong))));
        var wrongRequest = inputs.ToArray();
        wrongRequest[corruptIndex] = inputs[corruptIndex] with { ReuBa = !inputs[corruptIndex].ReuBa };
        Assert.ThrowsAny<XunitException>(() => Execute(wrongRequest, script));
    }
}
