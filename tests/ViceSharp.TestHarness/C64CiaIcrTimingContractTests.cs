using System.Globalization;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04/ac-05 and TR-CYCLE-001 ac-04.
/// Clocked CIA1 ICR fixtures from the pinned VICE timer read programs.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-CIA-007/ac-01, FR-CIA-007/ac-02, FR-MOS6510-INTERRUPT-001/ac-06, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64CiaIcrTimingContractTests
{
    /// <remarks>2026-12-12, FR-CIA-007, FR-MOS6510-INTERRUPT-001, TR-CYCLE-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    private static readonly Dictionary<string, (string Reads, string Observations)> Reference = new(global::System.StringComparer.Ordinal)
    {
        ["cia-timer-irq-c64"] =
            ("101:81", "58:00/0 90:01/1 96:81/1 102:80/0 108:01/1 114:81/1"),
        ["cia-icr-ladder-c64-2"] =
            ("87:00 91:81", "58:00/0 90:01/1 92:80/0 96:01/1 102:81/1"),
        ["cia-icr-ladder-c64-3"] =
            ("88:00 92:81", "58:00/0 90:01/1 93:80/0 96:01/1 102:81/1"),
        ["cia-icr-ladder-c64-4"] =
            ("89:01 93:00", "58:00/0 96:01/1 102:81/1"),
        ["cia-icr-ladder-c64-5"] =
            ("90:81 94:00", "58:00/0 90:01/1 91:80/0 95:00/0 96:01/1 102:81/1"),
        ["cia-icr-ladder-c64-6"] =
            ("91:81 95:01", "58:00/0 90:01/1 92:80/0 96:00/0 102:01/1 108:81/1"),
        ["cia-icr-ladder-c64-7"] =
            ("92:81 96:81", "58:00/0 90:01/1 93:80/0 96:01/1 97:80/0 102:01/1 108:81/1"),
        ["cia-timer-irq-c64c"] =
            ("101:81", "58:00/0 90:81/1 102:81/0 108:81/1"),
        ["cia-icr-ladder-c64c-2"] =
            ("87:00 91:81", "58:00/0 90:81/1 92:81/0 96:81/1"),
        ["cia-icr-ladder-c64c-3"] =
            ("88:00 92:81", "58:00/0 90:01/1 93:81/0 96:81/1"),
        ["cia-icr-ladder-c64c-4"] =
            ("89:81 93:00", "58:00/0 90:81/0 94:00/0 96:81/1"),
        ["cia-icr-ladder-c64c-5"] =
            ("90:81 94:00", "58:00/0 90:81/1 91:81/0 95:00/0 96:01/1 102:81/1"),
        ["cia-icr-ladder-c64c-6"] =
            ("91:81 95:81", "58:00/0 90:81/1 92:81/0 102:81/1"),
        ["cia-icr-ladder-c64c-7"] =
            ("92:81 96:81", "58:00/0 90:81/1 93:81/0 96:81/1 97:81/0 102:81/1"),
        ["cia-timer-b-irq-verified-c64-3"] =
            ("88:00 92:80", "58:00/0 90:02/1 93:80/0 96:02/1 102:82/1"),
        ["cia-timer-b-irq-verified-c64-4"] =
            ("89:02 93:00", "58:00/0 96:02/1 102:82/1"),
        ["cia-timer-b-irq-verified-c64-16"] =
            ("101:82 105:00", "58:00/0 90:02/1 96:82/1 102:80/0 106:00/0 108:02/1 114:82/1"),
        ["cia-timer-b-irq-verified-c64c-3"] =
            ("88:00 92:82", "58:00/0 90:02/1 93:82/0 96:82/1"),
        ["cia-timer-b-irq-verified-c64c-4"] =
            ("89:82 93:00", "58:00/0 90:82/0 94:00/0 96:82/1"),
        ["cia-timer-b-irq-verified-c64c-16"] =
            ("101:82 105:00", "58:00/0 90:82/1 102:82/0 106:00/0 108:82/1")
    };

    /// <remarks>2026-12-12, FR-CIA-007, FR-MOS6510-INTERRUPT-001, TR-CYCLE-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    private static readonly Dictionary<string, string> IrqClockReference = new(global::System.StringComparer.Ordinal)
    {
        ["cia-icr-irq-clock-c64-3"] = "58:0/0 90:90/1 93:90/0 96:96/1",
        ["cia-icr-irq-clock-c64-4"] = "58:0/0 96:96/1",
        ["cia-icr-irq-clock-c64-5"] = "58:0/0 90:90/1 91:90/0 96:96/1",
        ["cia-icr-irq-clock-c64-16"] = "58:0/0 90:90/1 102:90/0 108:108/1",
        ["cia-icr-irq-clock-c64c-3"] = "58:0/0 90:90/1 93:90/0 96:95/1",
        ["cia-icr-irq-clock-c64c-4"] = "58:0/0 90:89/0 96:95/1",
        ["cia-icr-irq-clock-c64c-5"] = "58:0/0 90:89/1 91:89/0 96:96/1",
        ["cia-icr-irq-clock-c64c-16"] = "58:0/0 90:89/1 102:89/0 108:107/1"
    };

    private static readonly Dictionary<int, (ushort Address, byte Value)> TimerARegisterWrites =
        TimerRegisterProgram(0xDC04, 0xDC0E, 0x81);
    private static readonly Dictionary<int, (ushort Address, byte Value)> TimerBRegisterWrites =
        TimerRegisterProgram(0xDC06, 0xDC0F, 0x82);

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04/ac-06. Raw Timer A or B writes from the pin fixture.</summary>
    private static Dictionary<int, (ushort Address, byte Value)> TimerRegisterProgram(
        ushort latchLow, ushort control, byte mask) => new()
    {
        [35] = (0xDC0E, 0x00), [41] = (0xDC0D, 0x7F),
        [51] = (latchLow, 0x05), [57] = ((ushort)(latchLow + 1), 0x00),
        [63] = (0xDC0D, mask), [69] = (control, 0x10),
        [75] = (0xDC0C, 0x00), [81] = (control, 0x11)
    };

    /// <summary>2026-11-24, FR-CIA-007 ac-02/ac-04. One Timer A read program per fixture.</summary>
    public static IEnumerable<object[]> FixtureIds => Reference.Keys.Select(id => new object[] { id });

    /// <summary>2026-11-24, FR-CIA-007 ac-01/ac-02. Profiles and read fixtures with a stamped IRQ clock.</summary>
    public static IEnumerable<object[]> IrqClockFixtureIds => IrqClockReference.Keys.Select(id => new object[] { id });

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04 and TR-CYCLE-001 ac-04.
    /// Use case: Read CIA1 ICR before, on, and after a Timer A underflow.
    /// Acceptance: The assertion distinguishes the exact CPU read byte from the
    /// independently sampled ICR byte and pending IRQ at each gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(FixtureIds))]
    public void Icr_mocks_reject_wrong_read_data_and_observation_edges(string fixture)
    {
        var expected = Reference[fixture];
        var reads = expected.Reads.Split(' ');
        var observations = expected.Observations.Split(' ');
        AssertReference(fixture, reads, observations);
        Assert.ThrowsAny<XunitException>(() => AssertReference(fixture, reads[1..], observations));
        Assert.ThrowsAny<XunitException>(() => AssertReference(fixture, reads, observations[..^1]));
        reads[0] = reads[0].EndsWith("81", StringComparison.Ordinal)
            ? reads[0][..^2] + "01"
            : reads[0][..^2] + "81";
        Assert.ThrowsAny<XunitException>(() => AssertReference(fixture, reads, observations));
        reads[0] = expected.Reads.Split(' ')[0];
        var last = reads[^1];
        var changedData = int.Parse(last.AsSpan(last.Length - 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) ^ 0x02;
        reads[^1] = $"{last[..^2]}{changedData:X2}";
        Assert.ThrowsAny<XunitException>(() => AssertReference(fixture, reads, observations));
        reads[^1] = last;
        observations[0] = "59:00/0";
        Assert.ThrowsAny<XunitException>(() => AssertReference(fixture, reads, observations));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04. Source-clock CPU reads and
    /// transitions in non-destructive ICR and pending IRQ samples, in order.
    /// </summary>
    internal static void AssertReference(string fixture, string[] reads, string[] observations)
    {
        var expected = Reference[fixture];
        Assert.Equal(expected.Reads.Split(' '), reads);
        Assert.Equal(expected.Observations.Split(' '), observations);
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04 and TR-CYCLE-001 ac-04.
    /// Use case: The real CIA receives the pinned Timer A control writes and ICR reads.
    /// Acceptance: Each ICR read and each gate's pending IRQ and peek match VICE.
    /// </summary>
    [Theory]
    [MemberData(nameof(FixtureIds))]
    public void Cia_reads_and_samples_match_the_pinned_timer_alarm(string fixture)
    {
        var trace = ReplayTimer(fixture);
        AssertReference(fixture, trace.Reads, trace.Peeks);
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-01/ac-02/ac-04 and TR-CYCLE-001 ac-04.
    /// Use case: Observe the CPU IRQ clock and pending line separately.
    /// Acceptance: The fixture rejects a changed clock with the original line and gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(IrqClockFixtureIds))]
    public void Irq_clock_mocks_reject_stamping_the_observer_gate(string fixture)
    {
        var samples = IrqClockReference[fixture].Split(' ');
        AssertIrqClockReference(fixture, samples);
        var first = samples[1].Split(':', '/');
        samples[1] = $"{first[0]}:{int.Parse(first[1], CultureInfo.InvariantCulture) + 1}/{first[2]}";
        Assert.ThrowsAny<XunitException>(() => AssertIrqClockReference(fixture, samples));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Match the observed gate, the CPU's IRQ stamp and the pending flag ordered by gate.
    /// </summary>
    internal static void AssertIrqClockReference(string fixture, string[] samples) =>
        Assert.Equal(IrqClockReference[fixture].Split(' '), samples);

    /// <summary>
    /// 2026-11-24, FR-CIA-007 ac-01/ac-02/ac-04 and TR-CYCLE-001 ac-04.
    /// Use case: Run the real CIA1 interrupt path through the sampled read boundaries.
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06.
    /// Acceptance: The combined line preserves the captured CIA stamp and pending state.
    /// </summary>
    [Theory]
    [MemberData(nameof(IrqClockFixtureIds))]
    public void Cia_retains_the_pinned_irq_source_clock(string fixture) =>
        AssertIrqClockReference(fixture, ReplayTimer(fixture).Stamps);

    /// <summary>2026-11-24, FR-CIA-007 ac-01/ac-02/ac-03/ac-04/ac-06. Replays native timer register traffic.</summary>
    /// <param name="fixture">The original fixture test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-CIA-007/ac-01, FR-CIA-007/ac-02, FR-MOS6510-INTERRUPT-001/ac-06, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    private static (string[] Reads, string[] Peeks, string[] Stamps) ReplayTimer(string fixture)
    {
        const int startSourceClock = 6;
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(new BasicBus(), irq)
        {
            BaseAddress = 0xDC00,
            Revision = fixture.Contains("c64c", StringComparison.Ordinal)
                ? Mos6526.ChipRevision.Mos6526A
                : Mos6526.ChipRevision.Mos6526
        };
        cia.Reset();

        var singleRead = fixture.StartsWith("cia-timer-irq-", StringComparison.Ordinal);
        var registerWrites = fixture.StartsWith("cia-timer-b-", StringComparison.Ordinal)
            ? TimerBRegisterWrites
            : TimerARegisterWrites;
        var firstRead = singleRead ? 101 : 85 + int.Parse(fixture.AsSpan(fixture.LastIndexOf('-') + 1), CultureInfo.InvariantCulture);
        var reads = new List<string>();
        var peeks = new List<string>();
        var stamps = new List<string>();
        string? priorPeek = null;
        string? priorStamp = null;
        long lastLineIrqClock = 0;
        for (var clock = startSourceClock; clock < 310; clock++)
        {
            if (registerWrites.TryGetValue(clock, out var write))
                cia.Write(write.Address, write.Value);
            if (clock == firstRead || (!singleRead && clock == firstRead + 4))
                reads.Add($"{clock}:{cia.Read(0xDC0D):X2}");
            cia.Tick();
            if (irq.ConsumeRisingEdge(out var stampedClock))
                lastLineIrqClock = stampedClock ?? throw new InvalidOperationException("CIA raised an unstamped IRQ.");
            var gate = clock + 1;
            if (gate < 58)
                continue;

            var pending = irq.IsAsserted ? 1 : 0;
            var peek = $"{cia.Peek(0xDC0D):X2}/{pending}";
            Assert.Equal(cia.DebugInterruptRequestClock, lastLineIrqClock);
            var stamp = $"{(lastLineIrqClock == 0 ? 0 : lastLineIrqClock + startSourceClock)}/{pending}";
            if (!string.Equals(peek, priorPeek, global::System.StringComparison.Ordinal))
                peeks.Add($"{gate}:{peek}");
            if (!string.Equals(stamp, priorStamp, global::System.StringComparison.Ordinal))
                stamps.Add($"{gate}:{stamp}");
            priorPeek = peek;
            priorStamp = stamp;
        }
        return ([.. reads], [.. peeks], [.. stamps]);
    }
}
