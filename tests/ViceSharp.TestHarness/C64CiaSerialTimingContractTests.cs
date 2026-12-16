using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-CIA-005 ac-01, ac-03, ac-04 and ac-06, TR-CYCLE-001 ac-04.
/// Verifies the clocks of one CIA1 serial byte after the captured CRA start write.
/// </summary>
/// <remarks>2026-12-12: FR-CIA-005 (ac-01, ac-03, ac-04, ac-06); TR-CYCLE-001 (ac-01, ac-03, ac-04, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64CiaSerialTimingContractTests
{
    private static readonly string[] Output =
    [
        "9,fall,1", "15,rise", "21,fall,0", "27,rise",
        "33,fall,1", "39,rise", "45,fall,0", "51,rise",
        "57,fall,0", "63,rise", "69,fall,1", "75,rise",
        "81,fall,0", "87,rise", "93,fall,1", "95,sdr", "95,irq", "99,rise"
    ];

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01, ac-03, ac-04 and ac-06, TR-CYCLE-001 ac-04.
    /// Use case: Prove the CIA serial timing assertions before binding to pinned VICE.
    /// Acceptance: Reject early edges, wrong bits, early completion and repeated bytes.
    /// </summary>
    [Theory]
    [InlineData(0, "7,fall,1")]
    [InlineData(2, "21,fall,1")]
    [InlineData(14, "93,fall,0")]
    [InlineData(15, "93,sdr")]
    [InlineData(16, "94,irq")]
    public void Output_mock_rejects_an_incorrect_observation(int index, string wrong)
    {
        string[] correct = [.. Output];
        AssertReference(outputMode: true, correct);
        correct[index] = wrong;
        Assert.ThrowsAny<XunitException>(() => AssertReference(outputMode: true, correct));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01, ac-02 and ac-04, TR-CYCLE-001 ac-04.
    /// Use case: Distinguish timer output from an input-mode control with no external edges.
    /// Acceptance: Reject an extra output edge after completion or any edge in the control.
    /// </summary>
    [Fact]
    public void Input_and_idle_mocks_reject_extra_output()
    {
        AssertReference(outputMode: false, []);
        AssertReference(outputMode: true, [.. Output]);
        Assert.ThrowsAny<XunitException>(() => AssertReference(outputMode: false, ["9,fall,1"]));
        Assert.ThrowsAny<XunitException>(() => AssertReference(outputMode: true, [.. Output, "105,fall,1"]));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01/ac-03/ac-04/ac-06 and TR-CYCLE-001 ac-04.
    /// Use case: Test buffered, very rapid, delayed and aborted serial transmissions.
    /// Acceptance: Each VICE-derived event sequence rejects an omitted or retimed event.
    /// </summary>
    [Theory]
    [InlineData("queue", false)]
    [InlineData("queue", true)]
    [InlineData("flip", false)]
    [InlineData("zero", false)]
    [InlineData("late", false)]
    public void Pipeline_mocks_reject_missing_and_retimed_events(string scenario, bool newerCia)
    {
        string[] correct = [.. Pipeline(scenario, newerCia)];
        AssertPipelineReference(scenario, newerCia, correct);
        Assert.ThrowsAny<XunitException>(() => AssertPipelineReference(scenario, newerCia, correct[..^1]));
        correct[0] = "84,fall,1";
        Assert.ThrowsAny<XunitException>(() => AssertPipelineReference(scenario, newerCia, correct));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-03 and TR-CYCLE-001 ac-04.
    /// Use case: Timer A and SDR completion arrive on the same native clock.
    /// Acceptance: Both CIA revisions latch SDR at gate 132 and assert IRQ at gate 133.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Short_latch_mock_rejects_IRQ_before_the_native_gate(bool newerCia)
    {
        string[] correct = [.. Pipeline("short", newerCia)];
        AssertPipelineReference("short", newerCia, correct);
        correct[^2] = "132,irq";
        correct[^1] = "133,rise";
        Assert.ThrowsAny<XunitException>(() => AssertPipelineReference("short", newerCia, correct));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01/ac-03/ac-04/ac-06 and TR-CYCLE-001 ac-04.
    /// Use case: Replay the raw CIA1 register transfers from the pinned VICE programs.
    /// Acceptance: Both revisions match every observed edge, bit, flag and IRQ, plus
    /// the ICR data returned to the CPU in the queued-byte program.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="newerCia">The existing newerCia input.</param>
    /// <remarks>2026-12-12: FR-CIA-005 (ac-01, ac-03, ac-04, ac-06); TR-CYCLE-001 (ac-01, ac-03, ac-04, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("queue", false)]
    [InlineData("queue", true)]
    [InlineData("flip", false)]
    [InlineData("flip", true)]
    [InlineData("zero", false)]
    [InlineData("zero", true)]
    [InlineData("late", false)]
    [InlineData("late", true)]
    [InlineData("short", false)]
    [InlineData("short", true)]
    public void Cia_replays_the_pinned_serial_pipeline(string scenario, bool newerCia)
    {
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(new BasicBus(), irq)
        {
            BaseAddress = 0xDC00,
            Revision = newerCia ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526
        };
        cia.Reset();

        var writes = PipelineWrites(scenario);
        var events = new List<string>();
        var previousCnt = true;
        var previousSdr = false;
        var previousIrq = false;
        for (var sourceClock = 6; sourceClock < 310; sourceClock++)
        {
            if (writes.TryGetValue(sourceClock, out var write))
                cia.Write(write.Address, write.Value);
            if (sourceClock == 187 && string.Equals(scenario, "queue", global::System.StringComparison.Ordinal))
                Assert.Equal(0x89, cia.Read(0xDC0D));

            cia.Tick();
            var gate = sourceClock + 1;
            var cnt = (cia.Peek(0xDC0E) & 0x40) == 0 || cia.SerialClockPin;
            var sdr = (cia.DebugInterruptFlags & 8) != 0;
            if (cnt != previousCnt)
                events.Add(cnt ? $"{gate},rise" : $"{gate},fall,{(cia.SerialPortPin ? 1 : 0)}");
            if (sdr != previousSdr)
                events.Add(sdr ? $"{gate},sdr" : $"{gate},sdr-clear");
            if (irq.IsAsserted != previousIrq)
                events.Add(irq.IsAsserted ? $"{gate},irq" : $"{gate},irq-clear");

            previousCnt = cnt;
            previousSdr = sdr;
            previousIrq = irq.IsAsserted;
        }

        AssertPipelineReference(scenario, newerCia, [.. events]);
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-01/ac-03/ac-04/ac-06. Raw x64sc CIA1 write clocks and data.</summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-CIA-005 (ac-01, ac-03, ac-04, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static Dictionary<int, (ushort Address, byte Value)> PipelineWrites(string scenario)
    {
        var latch = scenario switch { "zero" => (byte)0, "short" => (byte)2, _ => (byte)5 };
        var writes = new Dictionary<int, (ushort Address, byte Value)>
        {
            [35] = (0xDC0E, 0x00), [41] = (0xDC0D, 0x7F),
            [51] = (0xDC04, latch), [57] = (0xDC05, 0x00),
            [63] = (0xDC0D, 0x88), [69] = (0xDC0E, 0x50),
            [75] = (0xDC0C, 0xA5), [81] = (0xDC0E, 0x51)
        };
        if (string.Equals(scenario, "late", global::System.StringComparison.Ordinal))
            (writes[75], writes[81]) = (writes[81], writes[75]);
        if (string.Equals(scenario, "queue", global::System.StringComparison.Ordinal))
            writes.Add(103, (0xDC0C, 0x5A));
        if (string.Equals(scenario, "flip", global::System.StringComparison.Ordinal))
        {
            writes.Add(109, (0xDC0E, 0x01));
            writes.Add(131, (0xDC0E, 0x41));
        }

        return writes;
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-02/ac-03/ac-05 and TR-CYCLE-001 ac-04.
    /// Use case: Receive one byte over the external SP and CNT pins.
    /// Acceptance: The gate assertion rejects early SDR, a wrong byte, and an incorrectly timed IRQ.
    /// </summary>
    [Fact]
    public void Input_pin_mocks_reject_incorrect_register_and_irq_gates()
    {
        AssertInputGate(174, 0x7E, false, false);
        AssertInputGate(175, 0xA5, true, false);
        AssertInputGate(176, 0xA5, true, false);
        AssertInputGate(177, 0xA5, true, true);
        Assert.ThrowsAny<XunitException>(() => AssertInputGate(174, 0xA5, true, false));
        Assert.ThrowsAny<XunitException>(() => AssertInputGate(175, 0xA4, true, false));
        Assert.ThrowsAny<XunitException>(() => AssertInputGate(175, 0xA5, false, false));
        Assert.ThrowsAny<XunitException>(() => AssertInputGate(176, 0xA5, true, true));
        Assert.ThrowsAny<XunitException>(() => AssertInputGate(177, 0xA5, true, false));
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-02/ac-03/ac-05 and TR-CYCLE-001 ac-04.
    /// Use case: Replay eight external CNT edges and their SP levels against both CIA revisions.
    /// Acceptance: The eighth rising edge commits SDR and the serial flag at gate 175.
    /// Enabled IRQ appears at gate 177.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cia_captures_external_input_at_the_pinned_gates(bool newerCia)
    {
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(new BasicBus(), irq)
        {
            BaseAddress = 0xDC00,
            Revision = newerCia ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526
        };
        cia.Reset();
        cia.Write(0xDC0D, 0x88);
        cia.Write(0xDC0C, 0x7E);

        for (var gate = 82; gate <= 180; gate++)
        {
            cia.Tick();
            if (gate is >= 100 and <= 175)
            {
                var pulse = (gate - 100) / 10;
                if (gate % 10 == 0)
                    cia.SerialDataIn = (0xA5 & (0x80 >> pulse)) != 0;
                if (gate % 10 == 5)
                    cia.TriggerCntEdge();
            }

            AssertInputGate(gate, cia.Peek(0xDC0C), (cia.DebugInterruptFlags & 8) != 0, irq.IsAsserted);
        }
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-05. Match pinned x64sc after each external SP/CNT sample.</summary>
    internal static void AssertInputGate(int gate, int sdr, bool serialFlag, bool irq)
    {
        Assert.Equal(gate < 175 ? 0x7E : 0xA5, sdr);
        Assert.Equal(gate >= 175, serialFlag);
        Assert.Equal(gate >= 177, irq);
    }

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01/ac-03/ac-04/ac-06 and TR-CYCLE-001 ac-04.
    /// Verify the full pinned serial event sequence for the selected register-write fixture.
    /// </summary>
    internal static void AssertPipelineReference(string scenario, bool newerCia, string[] observed) =>
        Assert.Equal(Pipeline(scenario, newerCia), observed);

    private static string[] Pipeline(string scenario, bool newerCia) => scenario switch
    {
        "queue" =>
        [
            "91,fall,1", "97,rise", "103,fall,0", "109,rise", "115,fall,1", "121,rise", "127,fall,0", "133,rise",
            "139,fall,0", "145,rise", "151,fall,1", "157,rise", "163,fall,0", "169,rise", "175,fall,1",
            "177,sdr", "177,irq", "181,rise", "187,fall,0", .. QueueAcknowledgement(newerCia),
            "193,rise", "199,fall,1", "205,rise", "211,fall,0", "217,rise", "223,fall,1", "229,rise",
            "235,fall,1", "241,rise", "247,fall,0", "253,rise", "259,fall,1", "265,rise", "271,fall,0",
            "273,sdr", "273,irq", "277,rise"
        ],
        "flip" => ["91,fall,1", "97,rise", "103,fall,0", "109,rise", "112,sdr", "112,irq"],
        "zero" => ["85,fall,1"],
        "short" =>
        [
            "88,fall,1", "91,rise", "94,fall,0", "97,rise", "100,fall,1", "103,rise", "106,fall,0", "109,rise",
            "112,fall,0", "115,rise", "118,fall,1", "121,rise", "124,fall,0", "127,rise", "130,fall,1",
            "132,sdr", "133,rise", "133,irq"
        ],
        "late" =>
        [
            "85,fall,1", "91,rise", "97,fall,0", "103,rise", "109,fall,1", "115,rise", "121,fall,0", "127,rise",
            "133,fall,0", "139,rise", "145,fall,1", "151,rise", "157,fall,0", "163,rise", "169,fall,1",
            "171,sdr", "171,irq", "175,rise"
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(scenario))
    };

    private static string[] QueueAcknowledgement(bool newerCia) => newerCia
        ? ["188,irq-clear", "190,sdr-clear"]
        : ["188,sdr-clear", "188,irq-clear"];

    /// <summary>
    /// 2026-11-24, FR-CIA-005 ac-01, ac-03, ac-04 and ac-06, TR-CYCLE-001 ac-04.
    /// Assert the native CNT transitions, shifted bits, SDR flag and enabled IRQ.
    /// </summary>
    internal static void AssertReference(bool outputMode, string[] observed)
    {
        if (outputMode)
            Assert.Equal(Output, observed);
        else
            Assert.Empty(observed);
    }
}
