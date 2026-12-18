using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-CYCLE-001 ac-04, TEST-VICE-001 ac-04 and FR-MOS6510-PORT-001 ac-06.
/// The CPU store at the source clock precedes the VIC-II fetch at the closing gate.
/// </summary>
public sealed class C64VicPhaseOrderTests
{
    /// <summary>
    /// Use case: Closing gate contract detects a stale vic fetch after a cpu store.
    /// Acceptance:
    /// 2026-11-26, TR-CYCLE-001 ac-04. Verify per-clock assertions against the
    /// pinned C64/C64C read of physical $0003 at the source $0003 write.
    /// </summary>
    [Fact]
    public void Closing_gate_contract_detects_a_stale_vic_fetch_after_a_cpu_store()
    {
        Gate[] correct = [new(218, 0xff, 0xff), new(219, 0xff, 0xff), new(220, 0, 0), new(221, 0, 0)];
        AssertGraphicsOrder(correct);
        Assert.ThrowsAny<XunitException>(() => AssertGraphicsOrder([.. correct[..2], new(220, 0xff, 0), correct[3]]));
        Assert.ThrowsAny<XunitException>(() => AssertGraphicsOrder([correct[0], new(219, 0, 0), correct[2], correct[3]]));
        Assert.ThrowsAny<XunitException>(() => AssertGraphicsOrder(correct[1..]));
    }

    /// <summary>
    /// Use case: Port store contract detects using the next phi1 byte.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. The source clock 12 port
    /// write stores the prior $00 VIC byte, while closing gate 13 reports $E0.
    /// </summary>
    [Fact]
    public void Port_store_contract_detects_using_the_next_phi1_byte()
    {
        AssertPortOrder(new(13, 0xe0, 0));
        Assert.ThrowsAny<XunitException>(() => AssertPortOrder(new(13, 0xe0, 0xe0)));
        Assert.ThrowsAny<XunitException>(() => AssertPortOrder(new(13, 0, 0)));
        Assert.ThrowsAny<XunitException>(() => AssertPortOrder(new(14, 0xe0, 0)));
    }

    /// <summary>
    /// Use case: Ba contract detects early and late cpu bus admission.
    /// Acceptance:
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Native C64GS clocks 3223 onward
    /// include two JMP bytes, 43 held reads, and the resumed high-byte read.
    /// </summary>
    [Fact]
    public void Ba_contract_detects_early_and_late_cpu_bus_admission()
    {
        var correct = ExpectedBaWindow();
        AssertBaWindow(correct);
        var startedLate = correct.ToArray();
        startedLate[2] = new(3225, true, 0x8102);
        Assert.ThrowsAny<XunitException>(() => AssertBaWindow(startedLate));
        var releasedEarly = correct.ToArray();
        releasedEarly[^2] = new(3267, false, 0x8102);
        Assert.ThrowsAny<XunitException>(() => AssertBaWindow(releasedEarly));
        var wrongBa = correct.ToArray();
        wrongBa[1] = wrongBa[1] with { BaLow = false };
        Assert.ThrowsAny<XunitException>(() => AssertBaWindow(wrongBa));
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-02/ac-04. Verify the complete observed hold window.</summary>
    private static void AssertBaWindow(BaGate[] actual) => Assert.Equal(ExpectedBaWindow(), actual);

    /// <summary>
    /// Use case: Raster irq contract rejects a deferred line or an early source stamp.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-06 and TEST-VICE-001
    /// ac-04. Prove the READY raster IRQ mask and source stamp separately.
    /// FR-VIC-001 ac-pal-raster-irq-source-gate covers this regression.
    /// </summary>
    [Fact]
    public void Raster_irq_contract_rejects_a_deferred_line_or_an_early_source_stamp()
    {
        var ready = ExpectedRasterIrqWindow();
        AssertRasterIrqWindow(ready);
        Assert.ThrowsAny<XunitException>(() => AssertRasterIrqWindow(
            [ready[0], ready[1] with { Line = false, Pending = false, Source = null }, ready[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertRasterIrqWindow(
            [ready[0], ready[1] with { Source = ready[1].Clock - 1 }, ready[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertRasterIrqWindow(
            [ready[0], ready[1] with { Flags = 0x01 }, ready[2]]));
    }

    /// <summary>
    /// Use case: Staged vic asserts the irq when the matching raster gate closes.
    /// Acceptance:
    /// 2026-11-26, TEST-VICE-001 ac-04 and FR-VIC-001 ac-pal-raster-irq-source-gate.
    /// Restore the raster immediately before the READY IRQ gate and verify assertion on both PAL variants.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Staged_vic_asserts_the_irq_when_the_matching_raster_gate_closes(string model)
    {
        var (clock, vic, _, cpu) = PrepareBoard(model, 109165579, 0x1000, [0x4c, 0x00, 0x10]);
        cpu.P = 0x24;
        var registers = new byte[64];
        registers[0x12] = 251;
        registers[0x1a] = 1;
        vic.InjectSnapshotState(registers, 250, 61, allowBadLines: false, idleState: true);
        var observed = new List<IrqGate>();
        for (var index = 0; index < 3; index++)
        {
            clock.Step();
            var irq = clock.CaptureStagedInterruptClocks();
            var output = vic.CaptureIrqPipeline();
            observed.Add(new(clock.TotalCycles, vic.CaptureSnapshotState().Registers[0x19],
                output.LineHeld, irq.IrqPending, irq.IrqAssertClock));
        }
        AssertRasterIrqWindow(observed.ToArray());
    }

    /// <summary>2026-11-26, TEST-VICE-001 ac-04. Require the exact raster notification and source stamp.</summary>
    private static void AssertRasterIrqWindow(IrqGate[] actual) => Assert.Equal(ExpectedRasterIrqWindow(), actual);

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. READY crosses line 251 at 109165581.
    /// Pinned vicii_irq_raster_trigger stamps maincpu_clk during the VIC tick.
    /// </summary>
    private static IrqGate[] ExpectedRasterIrqWindow() =>
    [
        new(109165580, 0, false, false, null),
        new(109165581, 0x81, true, true, 109165581),
        new(109165582, 0x81, true, true, 109165581)
    ];

    /// <summary>
    /// Use case: Raster read contract rejects stale lines and wrong raster bits.
    /// Acceptance:
    /// 2026-11-26, FR-VIC-001 ac-pal-raster-register-source-slot.
    /// Exercise the same windows with source-derived results and negative controls.
    /// </summary>
    [Fact]
    public void Raster_read_contract_rejects_stale_lines_and_wrong_raster_bits()
    {
        RasterRead[] normal = [new(109172699, 0xd012, 0x33), new(109172700, 0xd012, 0x34), new(109172701, 0xd012, 0x34)];
        RasterRead[] low = [new(109172699, 0xd012, 0xff), new(109172700, 0xd012, 0), new(109172701, 0xd012, 0)];
        RasterRead[] high = [new(109172699, 0xd011, 0x0b), new(109172700, 0xd011, 0x8b), new(109172701, 0xd011, 0x8b)];
        AssertRasterReadWindow(0xd012, 0x33, 0x34, slot => normal[slot + 1]);
        AssertRasterReadWindow(0xd012, 0xff, 0x00, slot => low[slot + 1]);
        AssertRasterReadWindow(0xd011, 0x0b, 0x8b, slot => high[slot + 1]);
        Assert.ThrowsAny<XunitException>(() =>
            AssertRasterReadWindow(0xd012, 0x33, 0x34, slot => slot == 0 ? normal[1] with { Data = 0x33 } : normal[slot + 1]));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRasterReadWindow(0xd012, 0x33, 0x34, slot => slot == 0 ? normal[1] with { Source = 109172701 } : normal[slot + 1]));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRasterReadWindow(0xd012, 0xff, 0x00, slot => slot == 0 ? low[1] with { Address = 0xd011 } : low[slot + 1]));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRasterReadWindow(0xd011, 0x0b, 0x8b, slot => slot == 0 ? high[1] with { Data = 0x0b } : high[slot + 1]));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRasterReadWindow(0xd011, 0x0b, 0x8b, slot => slot == 0 ? high[1] with { Data = 0x80 } : high[slot + 1]));
    }

    /// <summary>
    /// Use case: Staged cpu reads the live raster registers on both sides of the line boundary.
    /// Acceptance:
    /// 2026-11-26, FR-VIC-001 ac-pal-raster-register-source-slot.
    /// Read the mapped registers through a real staged LDA at each source slot.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Staged_cpu_reads_the_live_raster_registers_on_both_sides_of_the_line_boundary(string model)
    {
        AssertRasterReadWindow(0xd012, 0x33, 0x34, slot => ReadRasterAtSourceSlot(model, 51, 0xd012, slot));
        AssertRasterReadWindow(0xd012, 0xff, 0x00, slot => ReadRasterAtSourceSlot(model, 255, 0xd012, slot));
        AssertRasterReadWindow(0xd011, 0x0b, 0x8b, slot => ReadRasterAtSourceSlot(model, 255, 0xd011, slot));
    }

    /// <summary>
    /// 2026-11-26, FR-VIC-001 ac-pal-raster-register-source-slot.
    /// Load the register through the mapped bus at one source slot around cycle 0.
    /// </summary>
    private static RasterRead ReadRasterAtSourceSlot(string model, ushort oldLine, ushort address, int slot)
    {
        var (clock, vic, _, cpu) = PrepareBoard(model, 109172700 + slot - 3, 0x1000, [0xad, (byte)address, 0xd0]);
        var registers = new byte[64];
        registers[0x11] = 0x0b;
        vic.InjectSnapshotState(registers, oldLine, (byte)(60 + slot), allowBadLines: false, idleState: true);
        var reads = new List<RasterRead>();
        clock.Unregister(cpu.ActiveCycleExecution!);
        var execution = new Mos6502.CycleExecution(cpu, transfer =>
        {
            if (transfer.Address >= 0xd000)
                reads.Add(new((long)clock.CpuBusSourceClock, transfer.Address, transfer.Data));
        });
        clock.RegisterStagedCpu(execution);
        execution.RestartFromRestoredRegisters();
        clock.Step(4);
        return Assert.Single(reads);
    }

    /// <summary>
    /// 2026-11-26, FR-VIC-001 ac-pal-raster-register-source-slot.
    /// VICE reads the old line before the gate that advances it.
    /// </summary>
    private static void AssertRasterReadWindow(ushort address, byte oldValue, byte newValue, Func<int, RasterRead> observe)
    {
        for (int slot = -1; slot <= 1; slot++)
            Assert.Equal(new RasterRead(109172700 + slot, address, slot < 0 ? oldValue : newValue), observe(slot));
    }

    /// <summary>
    /// Use case: Indexed store is visible to the closing graphics fetch.
    /// Acceptance:
    /// 2026-11-26, TR-CYCLE-001 ac-04. Execute the actual indexed store and observe every VIC fetch.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Indexed_store_is_visible_to_the_closing_graphics_fetch(string model)
    {
        var (clock, vic, memory, cpu) = PrepareBoard(model, 215, 0x1000, [0x99, 0x02, 0x00, 0xea]);
        cpu.A = 0;
        cpu.Y = 1;
        memory.Span[3] = 0xff;
        vic.InjectSnapshotState(new byte[64], 3, 26, allowBadLines: false, idleState: false, rowCounter: 3);
        var observed = new List<Gate>();
        for (var closing = 216; closing <= 221; closing++)
        {
            clock.Step();
            if (closing >= 218)
                observed.Add(new(clock.TotalCycles, vic.LastReadPhi1, memory.Span[3]));
        }
        AssertGraphicsOrder(observed.ToArray());
    }

    /// <summary>
    /// Use case: Port store latches the vic byte from the source clock.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. The actual guest port write sees the preceding VIC latch.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Port_store_latches_the_vic_byte_from_the_source_clock(string model)
    {
        var (clock, vic, memory, cpu) = PrepareBoard(model, 10, 0x1000, [0x85, 0x00]);
        cpu.A = 0x2f;
        vic.Phi1MemoryReader = _ => clock.TotalCycles == 13 ? (byte)0xe0 : (byte)0;
        clock.Step(3);
        AssertPortOrder(new(clock.TotalCycles, vic.LastReadPhi1, memory.Span[0]));
    }

    /// <summary>
    /// Use case: C64 Gs read waits for the preceding gate to release ba.
    /// Acceptance:
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Exercise the real CPU through the native C64GS BA window.
    /// </summary>
    [Fact]
    public void C64Gs_read_waits_for_the_preceding_gate_to_release_ba()
    {
        var (clock, vic, _, cpu) = PrepareBoard("c64gs", 3222, 0x8100, [0x4c, 0x00, 0x81]);
        var registers = new byte[64];
        registers[0x11] = 0x13;
        vic.InjectSnapshotState(registers, 51, 9, allowBadLines: true, idleState: false);
        var reads = new List<ushort>();
        clock.Unregister(cpu.ActiveCycleExecution!);
        var execution = new Mos6502.CycleExecution(cpu, access => reads.Add(access.Address));
        clock.RegisterStagedCpu(execution);
        execution.RestartFromRestoredRegisters();
        var actual = new List<BaGate>();
        while (clock.TotalCycles < 3268)
        {
            reads.Clear();
            clock.Step();
            actual.Add(new(clock.TotalCycles, vic.NativeBaLow, reads.Count == 0 ? null : Assert.Single(reads)));
        }
        AssertBaWindow(actual.ToArray());
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Bind a controlled program to the production staged C64.</summary>
    private static (SystemClock Clock, Mos6569 Vic, C64MemoryMap Memory, Mos6502 Cpu) PrepareBoard(
        string model, long startClock, ushort start, byte[] code)
    {
        var machine = C64ViceStartupTests.CreateMachine(model, 1);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var vic = Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        code.CopyTo(memory.Span[start..]);
        cpu.PC = start;
        Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).RestartFromRestoredRegisters();
        clock.AdoptElapsedCycles(startClock);
        return (clock, vic, memory, cpu);
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-02/ac-04. Source BA and bus transfer at each closing clock.</summary>
    private static BaGate[] ExpectedBaWindow() =>
    [
        new(3223, false, 0x8100),
        new(3224, true, 0x8101),
        .. Enumerable.Range(3225, 42).Select(clock => new BaGate(clock, true, null)),
        new(3267, false, null),
        new(3268, false, 0x8102)
    ];

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. All four observations are required.
    /// The native graphics fetches use character 0, row 3, bank 0.
    /// </summary>
    private static void AssertGraphicsOrder(Gate[] actual)
    {
        Gate[] expected = [new(218, 0xff, 0xff), new(219, 0xff, 0xff), new(220, 0, 0), new(221, 0, 0)];
        Assert.Equal(expected, actual);
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Check the saved RAM and the new VIC byte independently.</summary>
    private static void AssertPortOrder(Gate actual) => Assert.Equal(new Gate(13, 0xe0, 0), actual);

    // 2026-11-26, TR-CYCLE-001 ac-04. Keep the observed VIC bus and RAM distinct.
    private sealed record Gate(long Clock, byte Phi1, byte Ram);
    private sealed record BaGate(long Clock, bool BaLow, ushort? Address);
    private sealed record IrqGate(long Clock, byte Flags, bool Line, bool Pending, long? Source);
    private sealed record RasterRead(long Source, ushort Address, byte Data);
}
