namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// FR/TR: FR-VIC-001 / FR-VIC-006 / FR-VIC-008 / FR-VIC-009 /
/// TR-VIC-EDGE-005 / TEST-VIC-001 / BACKFILL-VIDEO-001.
/// VICE viciisc matrix and idle fetch behavior: bad-line prefetch slots
/// fill vbuf with $ff and cbuf from the CPU-visible RAM low nibble,
/// matrix slots latch screen bytes plus color RAM low nibbles, and idle
/// graphics fetches read $39ff only when ECM is active.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-VIC-002/ac-pal-matrix-cursor-retains-exhausted-column, TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class VicIIMatrixIdleFetchTests
{
    private const ushort ScreenControl1 = 0xD011;
    private const ushort MemoryPointers = 0xD018;

    private static Mos6569 BuildVic()
    {
        var irq = new InterruptLine(InterruptType.Irq);
        return new Mos6569(new BasicBus(), irq);
    }

    /// <summary>
    /// FR-VIC-001 / TR-VIC-EDGE-005.
    /// Use case: VICE bad-line prefetch slots do not fetch screen
    /// matrix bytes; they seed vbuf with $ff and cbuf from the CPU
    /// RAM value's low nibble.
    /// Acceptance: Prefetching with CPU RAM value $ab stores matrix
    /// byte $ff and color nibble $0b in the selected matrix slot.
    /// </summary>
    [Fact]
    public void MatrixPrefetch_LatchesFfAndCpuRamLowNibble()
    {
        var vic = BuildVic();

        vic.LatchVideoMatrixPrefetch(0, 0xAB);

        Assert.Equal(0xFF, vic.PeekVideoMatrixLatch(0));
        Assert.Equal(0x0B, vic.PeekColorMatrixLatch(0));
    }

    /// <summary>
    /// FR-VIC-001 / TR-VIC-EDGE-005.
    /// Use case: VICE matrix fetch slots latch the screen matrix byte
    /// and the low nibble of color RAM for the same VC counter.
    /// Acceptance: Latching matrix byte $42 with color RAM byte $9e
    /// stores matrix $42 and color nibble $0e.
    /// </summary>
    [Fact]
    public void MatrixFetch_LatchesScreenByteAndColorLowNibble()
    {
        var vic = BuildVic();

        vic.LatchVideoMatrixFetch(7, 0x42, 0x9E);

        Assert.Equal(0x42, vic.PeekVideoMatrixLatch(7));
        Assert.Equal(0x0E, vic.PeekColorMatrixLatch(7));
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06 and TEST-VIC-001.
    /// Enumerates both PAL models, both bad-line scenarios and two D018 selections.
    /// </summary>
    /// <returns>Eight primitive, independently named fixture argument rows.</returns>
    public static TheoryData<bool, bool, byte> PrefetchCases() => new()
    {
        { false, false, (byte)0x18 },
        { false, false, (byte)0x3A },
        { false, true, (byte)0x18 },
        { false, true, (byte)0x3A },
        { true, false, (byte)0x18 },
        { true, false, (byte)0x3A },
        { true, true, (byte)0x18 },
        { true, true, (byte)0x3A },
    };

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06 and TEST-VIC-001.
    /// Use case: Check the shared prefetch assertions against independent literal observations.
    /// Acceptance: Every applicable single-error control fails those same assertions.
    /// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075:
    /// viciisc/vicii-cycle.c:572-602 and vicii-fetch.c:158-201,234-272.
    /// This mock-only gate does not bind a new real provider or establish acceptance.
    /// </summary>
    /// <param name="mos8565">Whether the literal observation header names MOS8565.</param>
    /// <param name="lateBadLine">Whether D011 changes after zero-based raster cycle 19.</param>
    /// <param name="d018">The independent screen and character base fixture selector.</param>
    [Theory]
    [MemberData(nameof(PrefetchCases))]
    public void PrefetchMockRejectsWrongCounterSourceAndClock(bool mos8565, bool lateBadLine, byte d018)
    {
        var actual = ScriptedPrefetchWindow(mos8565, lateBadLine, d018);
        AssertPrefetchWindow(mos8565, lateBadLine, d018, actual);

        int rejected = 0;
        foreach (var control in Enum.GetValues<PrefetchControl>())
        {
            if (!IsApplicablePrefetchControl(control, lateBadLine))
                continue;

            var wrong = MutatePrefetchWindow(control, mos8565, lateBadLine, d018, actual);
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertPrefetchWindow(mos8565, lateBadLine, d018, wrong));
            rejected++;
        }
        Assert.Equal(lateBadLine ? 22 : 18, rejected);
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06 and TEST-VIC-001.
    /// Use case: bind the green mock gate's eight PAL model/scenario/D018 rows to
    /// real clocked chips and an isolated in-memory C64 memory map.
    /// Acceptance: the identical shared assertions accept every actual counter,
    /// source-selected byte, color, validity flag and ordered closing-clock sample.
    /// The independent expected data and scripted controls remain unchanged.
    /// </summary>
    /// <param name="mos8565">Whether the real fixture constructs MOS8565 instead of MOS6569.</param>
    /// <param name="lateBadLine">Whether the independent input script changes D011 after cycle 19.</param>
    /// <param name="d018">The same screen/font selector used by the passing mock row.</param>
    [Theory]
    [MemberData(nameof(PrefetchCases))]
    public void PrefetchClockedObservationsMatchPinnedSource(bool mos8565, bool lateBadLine, byte d018)
    {
        var actual = CaptureRealPrefetchWindow(mos8565, lateBadLine, d018);
        AssertPrefetchWindow(mos8565, lateBadLine, d018, actual);
    }

    /// <summary>
    /// FR-VIC-001 / TR-VIC-EDGE-005.
    /// Use case: Standard text graphics fetches consume the latched
    /// vbuf character byte, not the screen matrix address directly.
    /// Acceptance: With character base $0800 and latched character $23,
    /// the next graphics fetch address is $0800 + ($23 * 8).
    /// </summary>
    [Fact]
    public void StandardTextGraphicsFetch_UsesLatchedMatrixByte()
    {
        var vic = BuildVic();

        vic.Write(MemoryPointers, 0x02);
        vic.LatchVideoMatrixFetch(0, 0x23, 0x05);

        Assert.Equal((ushort)0x0918, vic.ConsumeGraphicsFetchAddress());
    }

    /// <summary>
    /// FR-VIC-001 / TR-VIC-EDGE-005.
    /// Use case: VICE idle graphics fetches use a fixed gap address,
    /// but ECM changes that address from $3fff to $39ff.
    /// Acceptance: ECM clear reports $3fff; ECM set reports $39ff;
    /// clearing ECM returns the address to $3fff.
    /// </summary>
    [Fact]
    public void IdleGraphicsFetchAddress_Uses39ffOnlyForEcm()
    {
        var vic = BuildVic();

        Assert.Equal(0x3FFF, vic.IdleGraphicsFetchAddress);

        vic.Write(ScreenControl1, 0x40);
        Assert.Equal(0x39FF, vic.IdleGraphicsFetchAddress);

        vic.Write(ScreenControl1, 0x00);
        Assert.Equal(0x3FFF, vic.IdleGraphicsFetchAddress);
    }

    /// <summary>
    /// FR-VIC-001 / TR-VIC-EDGE-005.
    /// Use case: The VIC-II matrix latch is exactly 40 columns wide.
    /// Acceptance: Slots 0 and 39 are valid; slot 40 is rejected.
    /// </summary>
    [Fact]
    public void MatrixLatch_RejectsSlotsOutsideFortyColumnBuffer()
    {
        var vic = BuildVic();

        vic.LatchVideoMatrixFetch(0, 0x11, 0x01);
        vic.LatchVideoMatrixFetch(39, 0x22, 0x02);

        Assert.Throws<ArgumentOutOfRangeException>(() => vic.LatchVideoMatrixFetch(40, 0x33, 0x03));
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-002 and TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column.
    /// Use case: Validate a PAL text fetch window with a scripted provider.
    /// Acceptance: Reject each incorrect cursor or video-counter transition.
    /// </summary>
    [Fact]
    public void MatrixCursorMockRejectsEarlyWrapMissedResetAndEarlyVideoCounterReload()
    {
        MatrixGate[] expected = ExpectedMatrixWindow();
        AssertMatrixWindow(expected);

        AssertRejected(1, gate => gate with { Cursor = 0 });
        AssertRejected(10, gate => gate with { Cursor = 0 });
        AssertRejected(expected.Length - 2, gate => gate with { VideoCounter = 840 });
        AssertRejected(expected.Length - 1, gate => gate with { Cursor = 40 });
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertMatrixWindow(expected[..^1]));

        void AssertRejected(int index, Func<MatrixGate, MatrixGate> change)
        {
            MatrixGate[] wrong = ExpectedMatrixWindow();
            wrong[index] = change(wrong[index]);
            Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertMatrixWindow(wrong));
        }
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-002 and TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column.
    /// Use case: Execute the last text graphics fetch on each PAL chip.
    /// Acceptance: Hold cursor 40 until the VC reload at cycle 13 of the next line.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PalMatrixCursorHoldsFortyUntilTheNextVideoCounterUpdate(bool mos8565)
    {
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = mos8565 ? new Mos8565(new BasicBus(), irq) : new Mos6569(new BasicBus(), irq);
        var registers = new byte[64];
        registers[0x11] = 0x1b;
        vic.InjectSnapshotState(registers, rasterLine: 225, inLineCycle: 53,
            allowBadLines: true, idleState: false, videoCounter: 879, videoCounterBase: 840,
            rowCounter: 5, videoMatrixLineIndex: 39);
        var actual = new MatrixGate[24];
        actual[0] = CaptureMatrixGate(vic);
        for (int index = 1; index < actual.Length; index++)
        {
            vic.Tick();
            if (index == 1)
                vic.ConsumeGraphicsFetchAddress();
            actual[index] = CaptureMatrixGate(vic);
        }
        AssertMatrixWindow(actual);
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-002/ac-pal-matrix-cursor-retains-exhausted-column.
    /// The shared PAL raster table schedules the 40th fetch at cycle 54 and the next VC update at cycle 13.
    /// Select a nonfinal character row so VCBASE differs from VC until the reload.
    /// </summary>
    private static MatrixGate[] ExpectedMatrixWindow()
    {
        return [
            new(225, 53, 39, 879),
            .. Enumerable.Range(54, 9).Select(cycle => new MatrixGate(225, (byte)cycle, 40, 880)),
            .. Enumerable.Range(0, 13).Select(cycle => new MatrixGate(226, (byte)cycle, 40, 880)),
            new(226, 13, 0, 840)
        ];
    }

    /// <summary>2026-11-28, TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column. Compare every clock in order.</summary>
    private static void AssertMatrixWindow(MatrixGate[] actual) => Assert.Equal(ExpectedMatrixWindow(), actual);

    /// <summary>2026-11-28, TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column. Read the same chip state used by resume.</summary>
    private static MatrixGate CaptureMatrixGate(Mos6569 vic)
    {
        var state = vic.CaptureSnapshotState();
        return new(state.RasterLine, state.InLineCycle, state.VideoMatrixLineIndex, state.VideoCounter);
    }

    /// <summary>2026-11-28, TEST-VIC-001/ac-pal-matrix-cursor-retains-exhausted-column. A closing PAL clock sample.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct MatrixGate(ushort Line, byte Cycle, byte Cursor, ushort VideoCounter);
    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Compares all closing-clock observations in order.</summary>
    /// <param name="mos8565">The required concrete PAL model identity.</param>
    /// <param name="lateBadLine">The independently selected bad-line scenario.</param>
    /// <param name="d018">The screen and character base selector.</param>
    /// <param name="actual">Only provider-supplied observations, never oracle-derived responses.</param>
    private static void AssertPrefetchWindow(bool mos8565, bool lateBadLine, byte d018, PrefetchObservationSet actual)
    {
        var expected = ExpectedPrefetchWindow(mos8565, lateBadLine, d018);
        Assert.Equal(expected.Model, actual.Model);
        Assert.Equal(expected.CyclesPerLine, actual.CyclesPerLine);
        Assert.Equal(expected.Samples.Length, actual.Samples.Length);
        for (int index = 0; index < expected.Samples.Length; index++)
            Assert.Equal(expected.Samples[index], actual.Samples[index]);
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Computes a separate oracle from
    /// pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, viciisc/vicii-chip-model.c:111-268,
    /// vicii-cycle.c:523-602 and vicii-fetch.c:158-201,234-272. No scripted or product observation is read.
    /// All clocks are zero-based; normal BA falls at 11 and the first c-access is at 14.
    /// </summary>
    /// <param name="mos8565">The expected PAL model header; both models share this timing table.</param>
    /// <param name="lateBadLine">Whether the bad-line match begins at cycle 20.</param>
    /// <param name="d018">The controlled RAM screen/font base selection.</param>
    /// <returns>Fresh scalar records for all 46 normal or 15 late closing clocks.</returns>
    private static PrefetchObservationSet ExpectedPrefetchWindow(bool mos8565, bool lateBadLine, byte d018)
    {
        var matrix = Enumerable.Range(0, 40).Select(slot => 0x70 + slot).ToArray();
        var colors = Enumerable.Repeat(0x0F, 40).ToArray();
        var valid = Enumerable.Repeat(true, 40).ToArray();
        int last = lateBadLine ? 24 : 55;
        var samples = new PrefetchObservation[last - 9];
        int vc = 40, vmli = 0, rowCounter = lateBadLine ? 1 : 0, prefetch = 0, refresh = 0xFF;
        for (int cycle = 10; cycle <= last; cycle++)
        {
            bool badLine = !lateBadLine || cycle >= 20;
            if (cycle == 13)
            {
                vc = 40;
                vmli = 0;
                if (badLine)
                    rowCounter = 0;
            }
            bool baLow = badLine && cycle >= 11 && cycle < 54;
            prefetch = baLow ? Math.Max(prefetch - 1, 0) : 4;
            int phi1 = ExpectedPrefetchPhi1(cycle, d018, matrix, rowCounter, ref vc, ref vmli, ref refresh);
            if (badLine && cycle >= 14 && cycle <= 53)
                ApplyExpectedPrefetchMatrix(cycle, d018, vc, vmli, prefetch, matrix, colors, valid);
            int probe = Math.Min(vmli, 39);
            samples[cycle - 10] = new(lateBadLine ? 0x31 : 0x30, cycle, prefetch, baLow, badLine,
                vc, vmli, rowCounter, probe, matrix[probe], colors[probe], valid[probe], phi1);
        }
        return new(mos8565 ? "Mos8565" : "Mos6569", 63, samples);
    }

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Models refresh, text g-access and idle read bytes independently.</summary>
    /// <param name="cycle">The closing zero-based PAL cycle.</param>
    /// <param name="d018">The independently seeded font plane selector.</param>
    /// <param name="matrix">The oracle's earlier c-access latches.</param>
    /// <param name="rowCounter">The fixed character row for this window.</param>
    /// <param name="vc">The oracle's video counter, advanced by g-access only.</param>
    /// <param name="vmli">The oracle's matrix cursor, advanced by g-access only.</param>
    /// <param name="refresh">The seeded refresh counter, consumed before its decrement.</param>
    /// <returns>The independently seeded PHI1 byte.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The D018 fixture is unsupported.</exception>
    private static int ExpectedPrefetchPhi1(int cycle, byte d018, int[] matrix, int rowCounter, ref int vc, ref int vmli, ref int refresh)
    {
        if (cycle <= 14)
            return refresh-- ^ 0x3C;
        if (cycle <= 54)
        {
            int mask = d018 switch
            {
                0x18 => 0xA5,
                0x3A => 0x5A,
                _ => throw new ArgumentOutOfRangeException(nameof(d018), d018, "Unknown font fixture."),
            };
            int value = mask ^ matrix[vmli] ^ rowCounter;
            vmli++;
            vc = (vc + 1) & 0x3FF;
            return value;
        }
        return 0xC3;
    }

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Applies pinned nonzero-counter garbage or real screen/color selection.</summary>
    /// <param name="cycle">The current zero-based c-access cycle.</param>
    /// <param name="d018">The independent screen-plane fixture selector.</param>
    /// <param name="vc">The already advanced video counter.</param>
    /// <param name="vmli">The c-access latch slot.</param>
    /// <param name="prefetch">The counter after this clock's BA decrement.</param>
    /// <param name="matrix">The oracle's screen-code latches.</param>
    /// <param name="colors">The oracle's color latches.</param>
    /// <param name="valid">The oracle's display-facing validity flags.</param>
    /// <exception cref="ArgumentOutOfRangeException">The screen fixture is unsupported.</exception>
    private static void ApplyExpectedPrefetchMatrix(int cycle, byte d018, int vc, int vmli, int prefetch, int[] matrix, int[] colors, bool[] valid)
    {
        if (prefetch != 0)
        {
            matrix[vmli] = 0xFF;
            colors[vmli] = ExpectedPrefetchCpuRam(cycle) & 0x0F;
            valid[vmli] = false;
            return;
        }
        int seed = d018 switch
        {
            0x18 => 0x21,
            0x3A => 0x41,
            _ => throw new ArgumentOutOfRangeException(nameof(d018), d018, "Unknown screen fixture."),
        };
        matrix[vmli] = seed + vc - 40;
        colors[vmli] = (3 + vc - 40) & 0x0F;
        valid[vmli] = true;
    }

    /// <summary>2026-12-13, FR-VIC-002/ac-06; TEST-VIC-001. Supplies contract-scripted raw RAM at PC 0x0200, not product output.</summary>
    /// <param name="cycle">The zero-based clock before which the raw byte is staged.</param>
    /// <returns>The independent raw byte whose low nibble supplies prefetch color.</returns>
    private static int ExpectedPrefetchCpuRam(int cycle) => cycle switch
    {
        21 => 0xCD,
        22 => 0xE6,
        >= 23 => 0xF2,
        _ => 0xAB,
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Selects eight literal provider headers and independent PAL observation vectors.</summary>
    /// <param name="mos8565">The provider header row, independent of the oracle's model header.</param>
    /// <param name="lateBadLine">The literal scenario row.</param>
    /// <param name="d018">The literal screen/font vector row.</param>
    /// <returns>A fresh scripted response; never an oracle response or a product capture.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The fixture selector is unsupported.</exception>
    private static PrefetchObservationSet ScriptedPrefetchWindow(bool mos8565, bool lateBadLine, byte d018) => (mos8565, lateBadLine, d018) switch
    {
        (false, false, 0x18) => new("Mos6569", 63, ScriptedNormalD01818()),
        (false, false, 0x3A) => new("Mos6569", 63, ScriptedNormalD0183A()),
        (false, true, 0x18) => new("Mos6569", 63, ScriptedLateD01818()),
        (false, true, 0x3A) => new("Mos6569", 63, ScriptedLateD0183A()),
        (true, false, 0x18) => new("Mos8565", 63, ScriptedNormalD01818()),
        (true, false, 0x3A) => new("Mos8565", 63, ScriptedNormalD0183A()),
        (true, true, 0x18) => new("Mos8565", 63, ScriptedLateD01818()),
        (true, true, 0x3A) => new("Mos8565", 63, ScriptedLateD0183A()),
        _ => throw new ArgumentOutOfRangeException(nameof(d018), d018, "Unknown scripted fixture."),
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Independent literal PAL normal observations, D018 0x18.</summary>
    /// <returns>Fresh literal observations pinned before the C# oracle is evaluated; no product or oracle calls.</returns>
    private static PrefetchObservation[] ScriptedNormalD01818() =>
    [
        new(48, 10, 4, false, true, 40, 0, 0, 0, 112, 15, true, 195),
        new(48, 11, 3, true, true, 40, 0, 0, 0, 112, 15, true, 194),
        new(48, 12, 2, true, true, 40, 0, 0, 0, 112, 15, true, 193),
        new(48, 13, 1, true, true, 40, 0, 0, 0, 112, 15, true, 192),
        new(48, 14, 0, true, true, 40, 0, 0, 0, 33, 3, true, 199),
        new(48, 15, 0, true, true, 41, 1, 0, 1, 34, 4, true, 132),
        new(48, 16, 0, true, true, 42, 2, 0, 2, 35, 5, true, 135),
        new(48, 17, 0, true, true, 43, 3, 0, 3, 36, 6, true, 134),
        new(48, 18, 0, true, true, 44, 4, 0, 4, 37, 7, true, 129),
        new(48, 19, 0, true, true, 45, 5, 0, 5, 38, 8, true, 128),
        new(48, 20, 0, true, true, 46, 6, 0, 6, 39, 9, true, 131),
        new(48, 21, 0, true, true, 47, 7, 0, 7, 40, 10, true, 130),
        new(48, 22, 0, true, true, 48, 8, 0, 8, 41, 11, true, 141),
        new(48, 23, 0, true, true, 49, 9, 0, 9, 42, 12, true, 140),
        new(48, 24, 0, true, true, 50, 10, 0, 10, 43, 13, true, 143),
        new(48, 25, 0, true, true, 51, 11, 0, 11, 44, 14, true, 142),
        new(48, 26, 0, true, true, 52, 12, 0, 12, 45, 15, true, 137),
        new(48, 27, 0, true, true, 53, 13, 0, 13, 46, 0, true, 136),
        new(48, 28, 0, true, true, 54, 14, 0, 14, 47, 1, true, 139),
        new(48, 29, 0, true, true, 55, 15, 0, 15, 48, 2, true, 138),
        new(48, 30, 0, true, true, 56, 16, 0, 16, 49, 3, true, 149),
        new(48, 31, 0, true, true, 57, 17, 0, 17, 50, 4, true, 148),
        new(48, 32, 0, true, true, 58, 18, 0, 18, 51, 5, true, 151),
        new(48, 33, 0, true, true, 59, 19, 0, 19, 52, 6, true, 150),
        new(48, 34, 0, true, true, 60, 20, 0, 20, 53, 7, true, 145),
        new(48, 35, 0, true, true, 61, 21, 0, 21, 54, 8, true, 144),
        new(48, 36, 0, true, true, 62, 22, 0, 22, 55, 9, true, 147),
        new(48, 37, 0, true, true, 63, 23, 0, 23, 56, 10, true, 146),
        new(48, 38, 0, true, true, 64, 24, 0, 24, 57, 11, true, 157),
        new(48, 39, 0, true, true, 65, 25, 0, 25, 58, 12, true, 156),
        new(48, 40, 0, true, true, 66, 26, 0, 26, 59, 13, true, 159),
        new(48, 41, 0, true, true, 67, 27, 0, 27, 60, 14, true, 158),
        new(48, 42, 0, true, true, 68, 28, 0, 28, 61, 15, true, 153),
        new(48, 43, 0, true, true, 69, 29, 0, 29, 62, 0, true, 152),
        new(48, 44, 0, true, true, 70, 30, 0, 30, 63, 1, true, 155),
        new(48, 45, 0, true, true, 71, 31, 0, 31, 64, 2, true, 154),
        new(48, 46, 0, true, true, 72, 32, 0, 32, 65, 3, true, 229),
        new(48, 47, 0, true, true, 73, 33, 0, 33, 66, 4, true, 228),
        new(48, 48, 0, true, true, 74, 34, 0, 34, 67, 5, true, 231),
        new(48, 49, 0, true, true, 75, 35, 0, 35, 68, 6, true, 230),
        new(48, 50, 0, true, true, 76, 36, 0, 36, 69, 7, true, 225),
        new(48, 51, 0, true, true, 77, 37, 0, 37, 70, 8, true, 224),
        new(48, 52, 0, true, true, 78, 38, 0, 38, 71, 9, true, 227),
        new(48, 53, 0, true, true, 79, 39, 0, 39, 72, 10, true, 226),
        new(48, 54, 4, false, true, 80, 40, 0, 39, 72, 10, true, 237),
        new(48, 55, 4, false, true, 80, 40, 0, 39, 72, 10, true, 195),
    ];

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Independent literal PAL normal observations, D018 0x3A.</summary>
    /// <returns>Fresh literal observations pinned before the C# oracle is evaluated; no product or oracle calls.</returns>
    private static PrefetchObservation[] ScriptedNormalD0183A() =>
    [
        new(48, 10, 4, false, true, 40, 0, 0, 0, 112, 15, true, 195),
        new(48, 11, 3, true, true, 40, 0, 0, 0, 112, 15, true, 194),
        new(48, 12, 2, true, true, 40, 0, 0, 0, 112, 15, true, 193),
        new(48, 13, 1, true, true, 40, 0, 0, 0, 112, 15, true, 192),
        new(48, 14, 0, true, true, 40, 0, 0, 0, 65, 3, true, 199),
        new(48, 15, 0, true, true, 41, 1, 0, 1, 66, 4, true, 27),
        new(48, 16, 0, true, true, 42, 2, 0, 2, 67, 5, true, 24),
        new(48, 17, 0, true, true, 43, 3, 0, 3, 68, 6, true, 25),
        new(48, 18, 0, true, true, 44, 4, 0, 4, 69, 7, true, 30),
        new(48, 19, 0, true, true, 45, 5, 0, 5, 70, 8, true, 31),
        new(48, 20, 0, true, true, 46, 6, 0, 6, 71, 9, true, 28),
        new(48, 21, 0, true, true, 47, 7, 0, 7, 72, 10, true, 29),
        new(48, 22, 0, true, true, 48, 8, 0, 8, 73, 11, true, 18),
        new(48, 23, 0, true, true, 49, 9, 0, 9, 74, 12, true, 19),
        new(48, 24, 0, true, true, 50, 10, 0, 10, 75, 13, true, 16),
        new(48, 25, 0, true, true, 51, 11, 0, 11, 76, 14, true, 17),
        new(48, 26, 0, true, true, 52, 12, 0, 12, 77, 15, true, 22),
        new(48, 27, 0, true, true, 53, 13, 0, 13, 78, 0, true, 23),
        new(48, 28, 0, true, true, 54, 14, 0, 14, 79, 1, true, 20),
        new(48, 29, 0, true, true, 55, 15, 0, 15, 80, 2, true, 21),
        new(48, 30, 0, true, true, 56, 16, 0, 16, 81, 3, true, 10),
        new(48, 31, 0, true, true, 57, 17, 0, 17, 82, 4, true, 11),
        new(48, 32, 0, true, true, 58, 18, 0, 18, 83, 5, true, 8),
        new(48, 33, 0, true, true, 59, 19, 0, 19, 84, 6, true, 9),
        new(48, 34, 0, true, true, 60, 20, 0, 20, 85, 7, true, 14),
        new(48, 35, 0, true, true, 61, 21, 0, 21, 86, 8, true, 15),
        new(48, 36, 0, true, true, 62, 22, 0, 22, 87, 9, true, 12),
        new(48, 37, 0, true, true, 63, 23, 0, 23, 88, 10, true, 13),
        new(48, 38, 0, true, true, 64, 24, 0, 24, 89, 11, true, 2),
        new(48, 39, 0, true, true, 65, 25, 0, 25, 90, 12, true, 3),
        new(48, 40, 0, true, true, 66, 26, 0, 26, 91, 13, true, 0),
        new(48, 41, 0, true, true, 67, 27, 0, 27, 92, 14, true, 1),
        new(48, 42, 0, true, true, 68, 28, 0, 28, 93, 15, true, 6),
        new(48, 43, 0, true, true, 69, 29, 0, 29, 94, 0, true, 7),
        new(48, 44, 0, true, true, 70, 30, 0, 30, 95, 1, true, 4),
        new(48, 45, 0, true, true, 71, 31, 0, 31, 96, 2, true, 5),
        new(48, 46, 0, true, true, 72, 32, 0, 32, 97, 3, true, 58),
        new(48, 47, 0, true, true, 73, 33, 0, 33, 98, 4, true, 59),
        new(48, 48, 0, true, true, 74, 34, 0, 34, 99, 5, true, 56),
        new(48, 49, 0, true, true, 75, 35, 0, 35, 100, 6, true, 57),
        new(48, 50, 0, true, true, 76, 36, 0, 36, 101, 7, true, 62),
        new(48, 51, 0, true, true, 77, 37, 0, 37, 102, 8, true, 63),
        new(48, 52, 0, true, true, 78, 38, 0, 38, 103, 9, true, 60),
        new(48, 53, 0, true, true, 79, 39, 0, 39, 104, 10, true, 61),
        new(48, 54, 4, false, true, 80, 40, 0, 39, 104, 10, true, 50),
        new(48, 55, 4, false, true, 80, 40, 0, 39, 104, 10, true, 195),
    ];

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Independent literal PAL late observations, D018 0x18.</summary>
    /// <returns>Fresh literal observations pinned before the C# oracle is evaluated; no product or oracle calls.</returns>
    private static PrefetchObservation[] ScriptedLateD01818() =>
    [
        new(49, 10, 4, false, false, 40, 0, 1, 0, 112, 15, true, 195),
        new(49, 11, 4, false, false, 40, 0, 1, 0, 112, 15, true, 194),
        new(49, 12, 4, false, false, 40, 0, 1, 0, 112, 15, true, 193),
        new(49, 13, 4, false, false, 40, 0, 1, 0, 112, 15, true, 192),
        new(49, 14, 4, false, false, 40, 0, 1, 0, 112, 15, true, 199),
        new(49, 15, 4, false, false, 41, 1, 1, 1, 113, 15, true, 212),
        new(49, 16, 4, false, false, 42, 2, 1, 2, 114, 15, true, 213),
        new(49, 17, 4, false, false, 43, 3, 1, 3, 115, 15, true, 214),
        new(49, 18, 4, false, false, 44, 4, 1, 4, 116, 15, true, 215),
        new(49, 19, 4, false, false, 45, 5, 1, 5, 117, 15, true, 208),
        new(49, 20, 3, true, true, 46, 6, 1, 6, 255, 11, false, 209),
        new(49, 21, 2, true, true, 47, 7, 1, 7, 255, 13, false, 91),
        new(49, 22, 1, true, true, 48, 8, 1, 8, 255, 6, false, 91),
        new(49, 23, 0, true, true, 49, 9, 1, 9, 42, 12, true, 91),
        new(49, 24, 0, true, true, 50, 10, 1, 10, 43, 13, true, 142),
    ];

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Independent literal PAL late observations, D018 0x3A.</summary>
    /// <returns>Fresh literal observations pinned before the C# oracle is evaluated; no product or oracle calls.</returns>
    private static PrefetchObservation[] ScriptedLateD0183A() =>
    [
        new(49, 10, 4, false, false, 40, 0, 1, 0, 112, 15, true, 195),
        new(49, 11, 4, false, false, 40, 0, 1, 0, 112, 15, true, 194),
        new(49, 12, 4, false, false, 40, 0, 1, 0, 112, 15, true, 193),
        new(49, 13, 4, false, false, 40, 0, 1, 0, 112, 15, true, 192),
        new(49, 14, 4, false, false, 40, 0, 1, 0, 112, 15, true, 199),
        new(49, 15, 4, false, false, 41, 1, 1, 1, 113, 15, true, 43),
        new(49, 16, 4, false, false, 42, 2, 1, 2, 114, 15, true, 42),
        new(49, 17, 4, false, false, 43, 3, 1, 3, 115, 15, true, 41),
        new(49, 18, 4, false, false, 44, 4, 1, 4, 116, 15, true, 40),
        new(49, 19, 4, false, false, 45, 5, 1, 5, 117, 15, true, 47),
        new(49, 20, 3, true, true, 46, 6, 1, 6, 255, 11, false, 46),
        new(49, 21, 2, true, true, 47, 7, 1, 7, 255, 13, false, 164),
        new(49, 22, 1, true, true, 48, 8, 1, 8, 255, 6, false, 164),
        new(49, 23, 0, true, true, 49, 9, 1, 9, 74, 12, true, 164),
        new(49, 24, 0, true, true, 50, 10, 1, 10, 75, 13, true, 17),
    ];

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Limits each control to its independently specified scenario.</summary>
    /// <param name="control">The named single-error control.</param>
    /// <param name="lateBadLine">The selected fixture scenario.</param>
    /// <returns>True exactly for one of the 18 normal or 22 late controls.</returns>
    private static bool IsApplicablePrefetchControl(PrefetchControl control, bool lateBadLine) => control switch
    {
        PrefetchControl.MissingHighBaRearm or PrefetchControl.FixedFirstSlotsGarbage => !lateBadLine,
        PrefetchControl.RealDataDuringPrefetch or PrefetchControl.GarbageAfterCounterZero or
        PrefetchControl.ColorRamDuringPrefetch or PrefetchControl.CpuHighNibble or
        PrefetchControl.StaleCpuNibble or PrefetchControl.PrefetchMarkedValid => lateBadLine,
        _ => true,
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Changes a literal response without invoking the oracle or product.</summary>
    /// <param name="control">The independently named defect.</param>
    /// <param name="mos8565">The fixture header used for the wrong-model control.</param>
    /// <param name="lateBadLine">The fixture scenario selecting a clock boundary.</param>
    /// <param name="d018">The fixture selector used for wrong source-plane values.</param>
    /// <param name="actual">The original, immutable literal response.</param>
    /// <returns>A separately owned response with the specified defect only.</returns>
    private static PrefetchObservationSet MutatePrefetchWindow(PrefetchControl control, bool mos8565, bool lateBadLine, byte d018, PrefetchObservationSet actual)
    {
        if (control == PrefetchControl.WrongModel)
            return actual with { Model = mos8565 ? "Mos6569" : "Mos8565" };
        if (control == PrefetchControl.NonPalTiming)
            return actual with { CyclesPerLine = 65 };
        var samples = actual.Samples.ToArray();
        if (control == PrefetchControl.MissingSample)
            samples = samples[..^1];
        else if (control == PrefetchControl.ExtraSample)
            samples = [.. samples, samples[^1]];
        else if (control == PrefetchControl.ReorderedSamples)
            (samples[2], samples[3]) = (samples[3], samples[2]);
        else
        {
            int index = PrefetchControlSampleIndex(control, lateBadLine);
            samples[index] = ChangePrefetchObservation(control, lateBadLine, d018, samples[index]);
        }
        return actual with { Samples = samples };
    }

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Chooses the specified scalar mutation clock.</summary>
    /// <param name="control">The named scalar control.</param>
    /// <param name="lateBadLine">Whether the late fixture is selected.</param>
    /// <returns>The row index in the literal window beginning at cycle 10.</returns>
    private static int PrefetchControlSampleIndex(PrefetchControl control, bool lateBadLine) => control switch
    {
        PrefetchControl.WrongBaEdge => lateBadLine ? 10 : 1,
        PrefetchControl.MissingHighBaRearm => 44,
        PrefetchControl.StaleCpuNibble => 11,
        PrefetchControl.WrongFontPlane or PrefetchControl.GAccessUsesNextCharacter => 5,
        PrefetchControl.GarbageAfterCounterZero or PrefetchControl.WrongScreenPlane or
        PrefetchControl.RealLatchInvalid or PrefetchControl.MissingCAccess when lateBadLine => 13,
        _ => lateBadLine ? 10 : 4,
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Mutates one scalar while preserving all other literal observations.</summary>
    /// <param name="control">The named scalar defect.</param>
    /// <param name="lateBadLine">The independently selected scenario.</param>
    /// <param name="d018">The source-plane selector.</param>
    /// <param name="sample">The unmodified literal observation.</param>
    /// <returns>A new record containing exactly the requested wrong observation.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The control is not a supported scalar defect.</exception>
    private static PrefetchObservation ChangePrefetchObservation(PrefetchControl control, bool lateBadLine, byte d018, PrefetchObservation sample) => control switch
    {
        PrefetchControl.ShiftedClock => sample with { Cycle = sample.Cycle + 1 },
        PrefetchControl.MissingBadLine => sample with { BadLine = false },
        PrefetchControl.WrongBaEdge => sample with { BaLow = false },
        PrefetchControl.WrongCounterBoundary => sample with { Prefetch = lateBadLine ? 0 : 1 },
        PrefetchControl.MissingHighBaRearm => sample with { Prefetch = 0 },
        PrefetchControl.WrongMatrixIndex => sample with { MatrixIndex = lateBadLine ? 5 : 1 },
        PrefetchControl.WrongVideoCounter => sample with { VideoCounter = sample.VideoCounter + 1 },
        PrefetchControl.FixedFirstSlotsGarbage => sample with { MatrixByte = 0xFF },
        PrefetchControl.RealDataDuringPrefetch => sample with { MatrixByte = d018 == 0x18 ? 0x27 : 0x47 },
        PrefetchControl.GarbageAfterCounterZero => sample with { MatrixByte = 0xFF },
        PrefetchControl.ColorRamDuringPrefetch => sample with { ColorNibble = 0x09 },
        PrefetchControl.CpuHighNibble => sample with { ColorNibble = 0x0A },
        PrefetchControl.StaleCpuNibble => sample with { ColorNibble = 0x0B },
        PrefetchControl.WrongScreenPlane => sample with { MatrixByte = (d018 == 0x18 ? 0x41 : 0x21) + (lateBadLine ? 9 : 0) },
        PrefetchControl.WrongFontPlane => sample with { LastReadPhi1 = WrongPrefetchFontByte(lateBadLine, d018) },
        PrefetchControl.PrefetchMarkedValid => sample with { DisplayValid = true },
        PrefetchControl.RealLatchInvalid => sample with { DisplayValid = false },
        PrefetchControl.GAccessUsesNextCharacter => sample with { LastReadPhi1 = WrongPrefetchNextCharacterByte(lateBadLine, d018) },
        PrefetchControl.MissingCAccess => sample with { MatrixByte = lateBadLine ? 0x79 : 0x70 },
        _ => throw new ArgumentOutOfRangeException(nameof(control), control, "Not a scalar prefetch control."),
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05; TEST-VIC-001. Supplies independently calculated wrong-font-plane bytes for cycle 15.</summary>
    /// <param name="lateBadLine">Whether the old primed matrix character remains active.</param>
    /// <param name="d018">The correct font plane whose opposite is supplied.</param>
    /// <returns>A wrong PHI1 byte unequal to the correct scripted observation.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The fixture selector is unsupported.</exception>
    private static int WrongPrefetchFontByte(bool lateBadLine, byte d018) => (lateBadLine, d018) switch
    {
        (false, 0x18) => 0x7B,
        (false, 0x3A) => 0xE4,
        (true, 0x18) => 0x2B,
        (true, 0x3A) => 0xD4,
        _ => throw new ArgumentOutOfRangeException(nameof(d018), d018, "Unknown font control fixture."),
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-06; TEST-VIC-001. Supplies independently scripted next-character bytes to reject g/c reordering.</summary>
    /// <param name="lateBadLine">Whether the old primed matrix character remains active.</param>
    /// <param name="d018">The selected font plane.</param>
    /// <returns>The incorrect PHI1 byte for the following character at cycle 15.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The fixture selector is unsupported.</exception>
    private static int WrongPrefetchNextCharacterByte(bool lateBadLine, byte d018) => (lateBadLine, d018) switch
    {
        (false, 0x18) => 0x87,
        (false, 0x3A) => 0x18,
        (true, 0x18) => 0xD5,
        (true, 0x3A) => 0x2A,
        _ => throw new ArgumentOutOfRangeException(nameof(d018), d018, "Unknown character control fixture."),
    };

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. An immutable provider response, independent of any product object.</summary>
    /// <param name="Model">The observed concrete model name.</param>
    /// <param name="CyclesPerLine">The observed PAL line length.</param>
    /// <param name="Samples">Separately owned, ordered immutable closing-clock records.</param>
    private sealed record PrefetchObservationSet(string Model, int CyclesPerLine, PrefetchObservation[] Samples);

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. Scalar closing-clock observations compared by value.</summary>
    /// <param name="Line">The raster line.</param>
    /// <param name="Cycle">The zero-based raster cycle.</param>
    /// <param name="Prefetch">The post-BA-decrement prefetch counter.</param>
    /// <param name="BaLow">The current native-table BA predicate.</param>
    /// <param name="BadLine">The live bad-line predicate.</param>
    /// <param name="VideoCounter">The video counter after this cycle's g-access.</param>
    /// <param name="MatrixIndex">The raw matrix cursor, including exhausted value 40.</param>
    /// <param name="RowCounter">The character row.</param>
    /// <param name="ProbeSlot">The observed matrix slot, clamped to 39 at exhaustion.</param>
    /// <param name="MatrixByte">The raw matrix byte at that slot.</param>
    /// <param name="ColorNibble">The raw low color nibble at that slot.</param>
    /// <param name="DisplayValid">Whether the slot contains a display-facing real fetch.</param>
    /// <param name="LastReadPhi1">The observed PHI1 byte.</param>
    private sealed record PrefetchObservation(int Line, int Cycle, int Prefetch, bool BaLow, bool BadLine,
        int VideoCounter, int MatrixIndex, int RowCounter, int ProbeSlot, int MatrixByte,
        int ColorNibble, bool DisplayValid, int LastReadPhi1);

    /// <summary>2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001. N01-N24 preserve the reviewed single-error control identities.</summary>
    private enum PrefetchControl
    {
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N01 removes a clock.</summary>
        MissingSample = 1,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N02 appends a clock.</summary>
        ExtraSample = 2,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N03 swaps clock order.</summary>
        ReorderedSamples = 3,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N04 shifts a clock number.</summary>
        ShiftedClock = 4,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N05 omits the bad-line match.</summary>
        MissingBadLine = 5,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N06 omits the BA falling edge.</summary>
        WrongBaEdge = 6,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N07 changes the counter boundary.</summary>
        WrongCounterBoundary = 7,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N08 misses high-BA rearm.</summary>
        MissingHighBaRearm = 8,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N09 changes the c-access cursor.</summary>
        WrongMatrixIndex = 9,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N10 changes VC progression.</summary>
        WrongVideoCounter = 10,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N11 restores the fixed-slot heuristic.</summary>
        FixedFirstSlotsGarbage = 11,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N12 fetches screen data during prefetch.</summary>
        RealDataDuringPrefetch = 12,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N13 extends garbage past counter zero.</summary>
        GarbageAfterCounterZero = 13,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N14 uses color RAM during prefetch.</summary>
        ColorRamDuringPrefetch = 14,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N15 selects the CPU high nibble.</summary>
        CpuHighNibble = 15,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N16 uses the preceding CPU byte.</summary>
        StaleCpuNibble = 16,
        /// <summary>2026-12-13, FR-VIC-002/ac-05: N17 ignores the screen base.</summary>
        WrongScreenPlane = 17,
        /// <summary>2026-12-13, FR-VIC-002/ac-05: N18 ignores the character base.</summary>
        WrongFontPlane = 18,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N19 exposes garbage as a valid display latch.</summary>
        PrefetchMarkedValid = 19,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N20 hides a real display latch.</summary>
        RealLatchInvalid = 20,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N21 consumes the next character early.</summary>
        GAccessUsesNextCharacter = 21,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N22 omits a c-access latch write.</summary>
        MissingCAccess = 22,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N23 ignores the model case argument.</summary>
        WrongModel = 23,
        /// <summary>2026-12-13, FR-VIC-002/ac-06: N24 supplies a non-PAL line length.</summary>
        NonPalTiming = 24,
    }


    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001.
    /// Use case: observe the actual devices after each independently scheduled input clock.
    /// Acceptance: return only device observations, with the model and line length read from the device.
    /// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075,
    /// viciisc/vicii-cycle.c:523-602 and vicii-fetch.c:192-201,234-272.
    /// </summary>
    /// <param name="mos8565">The concrete device to construct.</param>
    /// <param name="lateBadLine">The independent D011 input schedule.</param>
    /// <param name="d018">The initial screen/font register value.</param>
    /// <returns>Actual metadata and 46 normal or 15 late closing-clock observations.</returns>
    private static PrefetchObservationSet CaptureRealPrefetchWindow(bool mos8565, bool lateBadLine, byte d018)
    {
        var (vic, memory) = BuildRealPrefetchRig(mos8565, lateBadLine, d018);
        int count = lateBadLine ? 15 : 46;
        var samples = new PrefetchObservation[count];
        for (int index = 0; index < count; index++)
        {
            int inputClock = 10 + index;
            StageRealPrefetchCpuRam(memory, inputClock);
            vic.Tick();
            samples[index] = CaptureRealPrefetchObservation(vic);
            if (lateBadLine && inputClock == 19)
                vic.Write(ScreenControl1, 0x11);
        }
        return new(vic.GetType().Name, vic.CyclesPerLine, samples);
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001.
    /// Use case: wire the production memory fetch and raw CPU-PC seams without a ROM provider or host.
    /// Acceptance: the selected concrete PAL chip reads only controlled in-memory fixtures.
    /// </summary>
    /// <param name="mos8565">Whether to construct the HMOS PAL chip.</param>
    /// <param name="lateBadLine">Which independently staged raster state to inject.</param>
    /// <param name="d018">The initial memory pointers value.</param>
    /// <returns>The wired real chip and its owned in-memory map.</returns>
    private static (Mos6569 Vic, C64MemoryMap Memory) BuildRealPrefetchRig(bool mos8565, bool lateBadLine, byte d018)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 vic = mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var memory = new C64MemoryMap(vic, new ViceSharp.Chips.Audio.Sid6581(bus),
            new ViceSharp.Chips.Cia.Mos6526(bus, irq), null,
            new ViceSharp.Chips.Pla.Mos906114(bus) { InputPullUp = 0x17 },
            cia2Connected: false, cpuPcReader: static () => 0x0200);
        bus.RegisterDevice(memory);
        SeedRealPrefetchMemory(memory);
        InjectRealPrefetchState(vic, lateBadLine, d018);
        for (int slot = 0; slot < 40; slot++)
            vic.LatchVideoMatrixFetch(slot, (byte)(0x70 + slot), 0x0F);
        return (vic, memory);
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001.
    /// Use case: independently seed distinct screen, font, color, refresh and CPU RAM inputs.
    /// Acceptance: each wrong source plane or nibble produces distinguishable actual bytes.
    /// These are contract-defined inputs, never expected-output records.
    /// </summary>
    /// <param name="memory">The exclusively owned RAM and color-RAM fixture.</param>
    private static void SeedRealPrefetchMemory(C64MemoryMap memory)
    {
        memory.Span.Clear();
        for (int slot = 0; slot < 40; slot++)
        {
            memory.Span[0x0400 + 40 + slot] = (byte)(0x21 + slot);
            memory.Span[0x0C00 + 40 + slot] = (byte)(0x41 + slot);
            memory.Write((ushort)(0xD800 + 40 + slot), (byte)((3 + slot) & 0x0F));
        }
        for (int character = 0; character < 256; character++)
        {
            for (int row = 0; row < 8; row++)
            {
                memory.Span[0x2000 + (character * 8) + row] = (byte)(0xA5 ^ character ^ row);
                memory.Span[0x2800 + (character * 8) + row] = (byte)(0x5A ^ character ^ row);
            }
        }
        for (int offset = 0; offset < 256; offset++)
            memory.Span[0x3F00 + offset] = (byte)(offset ^ 0x3C);
        memory.Span[0x0200] = 0xAB;
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001.
    /// Use case: stage the approved controlled window through the existing chip injection seam.
    /// Acceptance: inputs begin at cycle 9 with known VC, cursor, row and refresh state and no sprite DMA.
    /// This fixture does not assert snapshot serialization or reset behavior.
    /// </summary>
    /// <param name="vic">The selected real PAL device.</param>
    /// <param name="lateBadLine">Whether line 0x31 initially has no YSCROLL match.</param>
    /// <param name="d018">The independently selected register input.</param>
    private static void InjectRealPrefetchState(Mos6569 vic, bool lateBadLine, byte d018)
    {
        var registers = new byte[64];
        registers[0x11] = 0x10;
        registers[0x18] = d018;
        vic.InjectSnapshotState(registers, rasterLine: (ushort)(lateBadLine ? 0x31 : 0x30),
            inLineCycle: 9, allowBadLines: true, idleState: false, videoCounter: 40,
            videoCounterBase: 40, rowCounter: (byte)(lateBadLine ? 1 : 0),
            videoMatrixLineIndex: 0, refreshCounter: 0xFF, spriteDmaActiveMask: 0);
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-06; TEST-VIC-001.
    /// Use case: change the actual raw RAM byte at the fixed CPU-PC seam before its scheduled clock.
    /// Acceptance: late prefetch sees 0xAB, 0xCD and 0xE6 at clocks 20, 21 and 22.
    /// </summary>
    /// <param name="memory">The owned RAM fixture, independent of the assertion oracle.</param>
    /// <param name="inputClock">The external input schedule, not a fabricated observed cycle.</param>
    private static void StageRealPrefetchCpuRam(C64MemoryMap memory, int inputClock)
    {
        memory.Span[0x0200] = (byte)(inputClock switch
        {
            21 => 0xCD,
            22 => 0xE6,
            >= 23 => 0xF2,
            _ => 0xAB,
        });
    }

    /// <summary>
    /// 2026-12-13, FR-VIC-002/ac-05/ac-06; TEST-VIC-001.
    /// Use case: capture real closing state without consuming another graphics fetch or consulting expected data.
    /// Acceptance: every scalar in the shared observation record comes from the real device and its raw latch.
    /// </summary>
    /// <param name="vic">The real device after exactly one scheduled Tick.</param>
    /// <returns>One actual scalar observation, including raw matrix/color values even when display validity is false.</returns>
    private static PrefetchObservation CaptureRealPrefetchObservation(Mos6569 vic)
    {
        var state = vic.CaptureSnapshotState();
        int probe = Math.Min((int)state.VideoMatrixLineIndex, 39);
        bool valid = vic.TryReadVideoMatrixLatch(probe, out var matrixByte, out var colorNibble);
        return new(state.RasterLine, state.InLineCycle, vic.PrefetchCycles, vic.NativeBaLow,
            vic.IsBadLine, state.VideoCounter, state.VideoMatrixLineIndex, state.RowCounter,
            probe, matrixByte, colorNibble, valid, vic.LastReadPhi1);
    }


}
