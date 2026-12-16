using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-002 ac-02/ac-03/ac-tod-pinned-hours-and-digit-carry/ac-tod-alarm-on-changed-value.
/// The inputs and guest-visible responses follow pinned VICE ciacore.c:236,854–912,1258–1274,1908–2002.
/// </summary>
/// <remarks>2026-12-12, FR-CIA-002 ac-02. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class CiaTodPinnedContractTests
{
    private const int PulseCycles = 8;
    private const ushort Tenths = 0xdc08;
    private const ushort Seconds = 0xdc09;
    private const ushort Minutes = 0xdc0a;
    private const ushort Hours = 0xdc0b;
    private const ushort Icr = 0xdc0d;
    private const ushort Cra = 0xdc0e;
    private const ushort Crb = 0xdc0f;

    private enum Operation { Write, Read, SourceClocks, OneTenth }
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Step(Operation Operation, ushort Address = 0, byte Value = 0, int Clocks = 0);

    /// <summary>
    /// FR-CIA-002.
    /// Use case: Tod mock gate rejects incorrect register responses.Reject each incorrect guest read and a provider that omits the last registered observation.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("five-pulse")]
    [InlineData("six-pulse")]
    [InlineData("change-divider")]
    [InlineData("stop-and-restart")]
    [InlineData("hour-and-digit-carry")]
    [InlineData("changed-write-alarm")]
    public void Tod_mock_gate_rejects_incorrect_register_responses(string scenario)
    {
        var script = CreateScenario(scenario);
        var responses = script.Where(step => step.Operation == Operation.Read).Select(step => step.Value).ToArray();
        Assert.NotEmpty(responses);
        Verify(script, new Queue<byte>(responses));
        for (var index = 0; index < responses.Length; index++)
        {
            var wrong = responses.ToArray();
            wrong[index] ^= 1;
            Assert.Throws<EqualException>(() => Verify(script, new Queue<byte>(wrong)));
        }
        Assert.Throws<InvalidOperationException>(() => Verify(script, new Queue<byte>(responses[..^1])));

        static void Verify(Step[] tape, Queue<byte> reads)
        {
            Run(tape, (_, _) => { }, _ => reads.Dequeue(), _ => { }, () => { });
            Assert.Empty(reads);
        }
    }

    /// <summary>
    /// FR-CIA-002.
    /// Use case: Tod matches the pinned power and register contract.Bind the same clocks, register writes, reads, and negative checks to both CIA revisions.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("five-pulse", false)]
    [InlineData("six-pulse", false)]
    [InlineData("change-divider", false)]
    [InlineData("stop-and-restart", false)]
    [InlineData("hour-and-digit-carry", false)]
    [InlineData("changed-write-alarm", false)]
    [InlineData("five-pulse", true)]
    [InlineData("six-pulse", true)]
    [InlineData("change-divider", true)]
    [InlineData("stop-and-restart", true)]
    [InlineData("hour-and-digit-carry", true)]
    [InlineData("changed-write-alarm", true)]
    public void Tod_matches_the_pinned_power_and_register_contract(string scenario, bool newer)
    {
        var cia = new Mos6526(new BasicBus(), new InterruptLine(InterruptType.Irq))
        {
            BaseAddress = 0xdc00,
            Revision = newer ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526,
            TodCyclesPer50HzTick = PulseCycles,
            TodCyclesPer60HzTick = 5
        };
        cia.Reset();
        Run(CreateScenario(scenario), cia.Write, cia.Read, StepClocks, cia.ClockTod);

        void StepClocks(int clocks)
        {
            for (var index = 0; index < clocks; index++)
                cia.Tick();
        }
    }

    /// <summary>Compare each read through the same test path for independent responses and the clocked chip.</summary>
    private static void Run(Step[] steps, Action<ushort, byte> write, Func<ushort, byte> read,
        Action<int> clock, Action oneTenth)
    {
        foreach (var step in steps)
        {
            switch (step.Operation)
            {
                case Operation.Write: write(step.Address, step.Value); break;
                case Operation.Read: Assert.Equal(step.Value, read(step.Address)); break;
                case Operation.SourceClocks: clock(step.Clocks); break;
                case Operation.OneTenth: oneTenth(); break;
            }
        }
    }

    /// <summary>Source-derived TOD sequences. VICE masks writes before checking equality or carry.</summary>
    private static Step[] CreateScenario(string scenario) => scenario switch
    {
        "five-pulse" => [W(Cra, 0x80), W(Tenths, 5), P(1), R(Tenths, 5), P(3), R(Tenths, 5), P(1), R(Tenths, 6), P(1), R(Tenths, 6)],
        "six-pulse" => [W(Tenths, 5), P(1), R(Tenths, 5), P(4), R(Tenths, 5), P(1), R(Tenths, 6)],
        "change-divider" => [W(Tenths, 5), P(5), W(Cra, 0x80), P(1), R(Tenths, 5), P(4), R(Tenths, 5), P(1), R(Tenths, 6)],
        "stop-and-restart" => [
            R(Hours, 1), R(Tenths, 0), P(12), R(Tenths, 0),
            W(Cra, 0x80), W(Tenths, 5), P(4), W(Hours, 3),
            W(Crb, 0x80), W(Hours, 2), W(Tenths, 7), P(7), R(Hours, 3), R(Tenths, 5),
            W(Crb, 0), W(Tenths, 5), P(4), R(Tenths, 5), P(1), R(Tenths, 6)],
        "hour-and-digit-carry" => [
            W(Hours, 0xff), W(Minutes, 0xff), W(Seconds, 0xff), W(Tenths, 0xff),
            R(Hours, 0x9f), R(Minutes, 0x7f), R(Seconds, 0x7f), R(Tenths, 0x0f),
            T(), R(Seconds, 0x7f), R(Tenths, 0),
            W(Hours, 0x11), W(Minutes, 0x59), W(Seconds, 0x59), W(Tenths, 9),
            T(), R(Hours, 0x92), R(Tenths, 0),
            W(Minutes, 0x59), W(Seconds, 0x59), W(Tenths, 9), T(), R(Hours, 0x81), R(Tenths, 0),
            W(Hours, 0x12), R(Hours, 0x92), R(Tenths, 0), W(Hours, 0x92), R(Hours, 0x12), R(Tenths, 0),
            W(Crb, 0x80), W(Hours, 0x12), W(Crb, 0), W(Hours, 0x92), R(Icr, 4)],
        "changed-write-alarm" => [
            W(Hours, 3), W(Tenths, 5), W(Crb, 0x80), W(Hours, 3), R(Icr, 0),
            W(Tenths, 5), R(Icr, 4), P(1), W(Tenths, 5), R(Icr, 0),
            W(Crb, 0), W(Tenths, 4), R(Icr, 0), W(Tenths, 5), R(Icr, 4)],
        _ => throw new ArgumentException("Unknown TOD scenario.", nameof(scenario))
    };

    private static Step W(ushort address, byte value) => new(Operation.Write, address, value);
    private static Step R(ushort address, byte value) => new(Operation.Read, address, value);
    private static Step P(int pulses) => new(Operation.SourceClocks, Clocks: PulseCycles * pulses);
    private static Step T() => new(Operation.OneTenth);
}

