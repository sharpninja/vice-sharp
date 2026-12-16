namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// 2026-12-16, FR-VIC-010/ac-02 and ac-07, TR-CYCLE-001/ac-04.
/// Keep the PHI2 close and next PHI1 index aligned with the pinned VICE
/// raster cycle wrap on PAL and NTSC VIC-II models.
/// </summary>
public sealed class VicRasterCycleIndexTests
{
    /// <summary>
    /// Compare both phases across an entire line and its next wrap, including
    /// the last PHI2 index followed by PHI1 index zero.
    /// </summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-02 and ac-07. Derived from viciisc/vicii-cycle.c:244-253, 374-402.</remarks>
    private static (ClockPhase Phase, byte Cycle)[] ExpectedLine(byte width)
    {
        var expected = new List<(ClockPhase Phase, byte Cycle)>();
        for (var current = 0; current < width; current++)
        {
            byte previous = current == 0 ? (byte)(width - 1) : (byte)(current - 1);
            expected.Add((ClockPhase.Phi2, previous));
            expected.Add((ClockPhase.Phi1, (byte)current));
        }

        expected.Add((ClockPhase.Phi2, (byte)(width - 1)));
        expected.Add((ClockPhase.Phi1, 0));
        return expected.ToArray();
    }

    /// <summary>Prove the comparison rejects premature wrapping, a missing PHI2 close, and swapped phase order.</summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-02 and ac-07, TR-CYCLE-001/ac-04.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-010/ac-02 and ac-07; TR-CYCLE-001/ac-04.
    /// Use case: Observe raster wrap and phase ordering through a scripted reference.
    /// Acceptance: Reject premature wrap, missing PHI2 close and swapped phases.
    /// </remarks>
    [Theory]
    [InlineData((byte)63)]
    [InlineData((byte)64)]
    [InlineData((byte)65)]
    public void Raster_cycle_index_mock_rejects_wrong_wrap_and_phase_order(byte width)
    {
        var scripted = ExpectedLine(width);
        AssertLine(width, scripted);
        var wrong = scripted.ToArray();
        wrong[0] = (ClockPhase.Phi2, 0);
        Assert.NotNull(Record.Exception(() => AssertLine(width, wrong)));
        Assert.NotNull(Record.Exception(() => AssertLine(width, scripted[1..])));
        (wrong[0], wrong[1]) = (scripted[1], scripted[0]);
        Assert.NotNull(Record.Exception(() => AssertLine(width, wrong)));
    }

    /// <summary>Bind the same ordered comparison to all PAL and NTSC VIC-II model widths.</summary>
    /// <remarks>2026-12-16, FR-VIC-010/ac-02 and ac-07, TR-CYCLE-001/ac-04.</remarks>
    /// <remarks>
    /// 2026-12-16, FR-VIC-010/ac-02 and ac-07; TR-CYCLE-001/ac-04.
    /// Use case: Clock each supported PAL and NTSC line width through raster wrap.
    /// Acceptance: Observe the departing PHI2 before the incoming PHI1.
    /// </remarks>
    [Theory]
    [InlineData("6569", (byte)63)]
    [InlineData("8565", (byte)63)]
    [InlineData("6567", (byte)65)]
    [InlineData("8562", (byte)65)]
    [InlineData("6567R56A", (byte)64)]
    public void Raster_cycle_index_keeps_the_departing_PHI2_and_incoming_PHI1(string model, byte width)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = model switch
        {
            "6569" => new Mos6569(bus, irq),
            "8565" => new Mos8565(bus, irq),
            "6567" => new Mos6567(bus, irq),
            "8562" => new Mos8562(bus, irq),
            "6567R56A" => new Mos6567R56A(bus, irq),
            _ => throw new ArgumentOutOfRangeException(nameof(model)),
        };
        Assert.Equal(width, vic.CyclesPerLine);

        for (var coordinate = 0; coordinate <= byte.MaxValue; coordinate++)
        {
            vic.RasterX = (byte)coordinate;
            Assert.Equal((byte)(coordinate % width), vic.CurrentCycle);
        }

        vic.RasterX = (byte)(width - 2);
        vic.Tick();
        var actual = new List<(ClockPhase Phase, byte Cycle)>();
        vic.CompletePhi2Memory = cycle => actual.Add((ClockPhase.Phi2, cycle));
        vic.Phi1MemoryReader = cycle =>
        {
            actual.Add((ClockPhase.Phi1, cycle));
            return 0;
        };
        for (var tick = 0; tick <= width; tick++)
            vic.Tick();

        AssertLine(width, actual);
    }

    /// <summary>2026-12-16, FR-VIC-010/ac-02 and ac-07. Compare both phase callbacks without reordering.</summary>
    private static void AssertLine(byte width, IEnumerable<(ClockPhase Phase, byte Cycle)> actual) =>
        Assert.Equal(ExpectedLine(width), actual);
}
