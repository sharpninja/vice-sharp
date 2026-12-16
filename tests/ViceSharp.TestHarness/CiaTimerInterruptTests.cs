namespace ViceSharp.TestHarness;

using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;

public sealed class CiaTimerInterruptTests
{
    private static Mos6526 CreateCia1(IBus bus, IInterruptLine irq) => new(bus, irq) { BaseAddress = 0xDC00 };

    /// <summary>
    /// FR: FR-CIA-001, FR: FR-CIA-007, TR: TR-CYCLE-001.
    /// Use case: Configure continuous CIA Timer A, enable underflow IRQ
    /// in the ICR mask, and verify the IRQ line is asserted on underflow
    /// and cleared when the ICR is read.
    /// Acceptance: After IRQ becomes pending, reading $DC0D returns the
    /// underflow flag plus the IR bit ($81) and releases IRQ.
    /// 2026-11-24, FR-CIA-007 ac-02/ac-04. Pinned x64sc latch-2 capture
    /// reports the source flag and pending IRQ on the same observed gate.
    /// </summary>
    [Fact]
    public void TimerA_AssertsIrqWhenEnabledAndClearsOnIcrRead()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);

        cia.Write(0xDC04, 0x02);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC0D, 0x81);
        cia.Write(0xDC0E, 0x11);

        for (var cycle = 0; cycle < 32 && (cia.DebugInterruptFlags & 0x01) == 0; cycle++)
            cia.Tick();

        Assert.Equal(0x01, cia.DebugInterruptFlags & 0x01);
        Assert.True(irq.IsAsserted);
        Assert.Equal(0x81, cia.Read(0xDC0D));
        Assert.False(irq.IsAsserted);
    }

    /// <summary>
    /// FR: FR-CIA-001, TR: TR-CYCLE-001.
    /// Use case: Wolf64 2093250. Track Timer A rollover, pending IRQ and
    /// the CPU-facing source clock separately.
    /// Acceptance: The latch-2 rollover is at clock 86 in pinned x64sc.
    /// Both variants report IRQ at gate 87. The older CIA stamps 87 and
    /// the newer CIA stamps 86. An ICR read at the next source clock returns $81.
    /// 2026-11-24, FR-CIA-007 ac-01/ac-02/ac-04 and TR-CYCLE-001 ac-04.
    /// </summary>
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void TimerA_Underflow_ReportsIrqOnTheFollowingGate(bool newer, int stampOffset)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(bus, irq)
        {
            BaseAddress = 0xDC00,
            Revision = newer ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526
        };

        cia.Write(0xDC04, 0x02);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC0D, 0x81);
        cia.Write(0xDC0E, 0x11);

        var sourceClock = 0;
        for (; sourceClock < 32 && cia.Peek(0xDC04) != 1; sourceClock++)
            cia.Tick();
        Assert.Equal(1, cia.Peek(0xDC04));
        cia.Tick();
        sourceClock++;

        Assert.Equal(2, cia.Peek(0xDC04));
        Assert.Equal(0x00, cia.Peek(0xDC0D));
        Assert.False(irq.IsAsserted);
        cia.Tick();
        Assert.True(irq.IsAsserted);
        Assert.Equal(sourceClock + stampOffset, cia.DebugInterruptRequestClock);
        Assert.Equal(0x81, cia.Read(0xDC0D));
        Assert.False(irq.IsAsserted);
    }

    /// <summary>
    /// FR: FR-CIA-007, TR: TR-CYCLE-001.
    /// Use case: IAddressSpace.Peek must not ack ICR. Lockstep dumps and
    ///   the monitor Peek $DC0D; VICE peek leaves irqflags and the IRQ line
    ///   unchanged (ciacore.c read_icr is the CPU read path only).
    /// Acceptance: On the first pending gate, Peek $DC0D returns $01 on
    ///   model 0 and $81 on model 1. The flag and IRQ stay latched.
    /// 2026-11-24, FR-CIA-007 ac-02/ac-03/ac-04. Pinned latch-2 captures at gate 87.
    /// </summary>
    [Theory]
    [InlineData(false, 0x01)]
    [InlineData(true, 0x81)]
    public void PeekIcr_DoesNotAckOrDropIrqLine(bool newer, int expectedPeek)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(bus, irq)
        {
            BaseAddress = 0xDC00,
            Revision = newer ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526
        };

        cia.Write(0xDC04, 0x02);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC0D, 0x81);
        cia.Write(0xDC0E, 0x11);

        for (var cycle = 0; cycle < 32 && !irq.IsAsserted; cycle++)
            cia.Tick();

        Assert.True(irq.IsAsserted);
        irq.ConsumeRisingEdge();

        Assert.Equal(expectedPeek, cia.Peek(0xDC0D));
        Assert.Equal(0x01, cia.DebugInterruptFlags & 0x01);
        Assert.True(irq.IsAsserted);
        Assert.False(irq.ConsumeRisingEdge());
    }

    /// <summary>
    /// FR: FR-CIA-007, TR: TR-CYCLE-001 / TR-LOCKSTEP-VSF-001.
    /// Use case: Wolf64 2208208. VICE ICR read calls my_set_int(false) so the
    ///   CPU IRQ line drops even while flags drain on ACK1. The next Timer A
    ///   RAISE0 is nirq 0 to 1 (interrupt_set_irq updates irq_clk). Managed
    ///   Peek=Read acked dumps, or ICR read left the line high, so irq_clk
    ///   stayed stale (nIrqClk=2208210 vs IRQ at STA FETCH).
    /// Acceptance: Continuous Timer A, ICR read drops the line; the next
    ///   underflow RAISE0 asserts again and ConsumeRisingEdge is true.
    /// </summary>
    [Fact]
    public void IcrAck_DropsIrqLine_NextRaise0_IsNirqRisingEdge()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);

        cia.Write(0xDC04, 0x04);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC0D, 0x81);
        cia.Write(0xDC0E, 0x01); // continuous

        for (var cycle = 0; cycle < 32 && !irq.IsAsserted; cycle++)
            cia.Tick();

        Assert.True(irq.IsAsserted);
        irq.ConsumeRisingEdge();

        Assert.Equal(0x81, cia.Read(0xDC0D));
        Assert.False(irq.IsAsserted);
        Assert.Equal(0x00, cia.DebugInterruptFlags);

        for (var cycle = 0; cycle < 16 && !irq.IsAsserted; cycle++)
            cia.Tick();

        Assert.True(irq.IsAsserted);
        Assert.True(irq.ConsumeRisingEdge());
    }

    /// <summary>
    /// FR: FR-CIA-001, TR: TR-CYCLE-001.
    /// Use case: Without enabling the Timer A IRQ mask in the ICR, the
    /// timer underflow flag must still latch but no IRQ line should
    /// assert.
    /// Acceptance: Reading $DC0D returns the underflow bit ($01) without
    /// the IR (master) bit set, and the IRQ line remains deasserted
    /// throughout.
    /// </summary>
    [Fact]
    public void TimerA_UnmaskedUnderflowSetsFlagWithoutAssertingIrq()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);

        cia.Write(0xDC04, 0x01);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC0E, 0x11);

        for (var cycle = 0; cycle < 32 && (cia.DebugInterruptFlags & 0x01) == 0; cycle++)
            cia.Tick();

        Assert.False(irq.IsAsserted);
        Assert.Equal(0x01, cia.Read(0xDC0D));
        Assert.False(irq.IsAsserted);
    }

    /// <summary>
    /// FR: FR-CIA-001, TR: TR-CYCLE-001, TEST: TEST-X64SC-LOCKSTEP-001.
    /// Use case: Wolf64 menu VSF resumes CIA1 with Timer A continuous and
    ///   Timer B configured one-shot (CRB=$09) at its reload-latch value.
    ///   Native leaves Timer B stopped after its prior underflow even though
    ///   the readable CRB start bit remains set.
    /// Acceptance: after snapshot injection, Timer A decrements while Timer B
    ///   remains at its latch across subsequent phi2 ticks.
    /// </summary>
    [Fact]
    public void InjectSnapshotState_CompletedOneShotTimerB_RemainsStoppedAtLatch()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);
        cia.InjectSnapshotState(
            portA: 0,
            portB: 0,
            ddrA: 0,
            ddrB: 0,
            timerACounter: 0x3A65,
            timerALatch: 0x4FFF,
            timerBCounter: 0x04FF,
            timerBLatch: 0x04FF,
            cra: 0x01,
            crb: 0x09,
            interruptFlags: 0,
            irqMask: 0);

        cia.Tick();

        Assert.Equal(0x3A64, cia.Peek(0xDC04) | (cia.Peek(0xDC05) << 8));
        Assert.Equal(0x04FF, cia.Peek(0xDC06) | (cia.Peek(0xDC07) << 8));

        for (var cycle = 0; cycle < 128; cycle++)
            cia.Tick();

        Assert.Equal(0x04FF, cia.Peek(0xDC06) | (cia.Peek(0xDC07) << 8));
        Assert.Equal(0x00, cia.DebugInterruptFlags & 0x02);
    }

    /// <summary>
    /// FR: FR-CIA-001, TR: TR-CYCLE-001.
    /// Use case: Configure Timer B to count Timer A underflows (CRB
    /// INMODE=10) so the two timers cascade as a 32-bit counter; verify
    /// Timer B does not advance on phi2 alone but does count Timer A
    /// underflow events.
    /// Acceptance: Timer B remains idle across 16 phi2 cycles without
    /// Timer A running, then asserts an IRQ on the cycle that Timer A
    /// underflows and the IRQ line drops to ICR value $83.
    /// </summary>
    [Fact]
    public void TimerB_CanCountTimerAUnderflowsInsteadOfPhi2()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);

        cia.Write(0xDC04, 0x01);
        cia.Write(0xDC05, 0x00);
        cia.Write(0xDC06, 0x01);
        cia.Write(0xDC07, 0x00);
        cia.Write(0xDC0D, 0x82);
        cia.Write(0xDC0F, 0x51);

        for (var cycle = 0; cycle < 16; cycle++)
            cia.Tick();

        Assert.False(irq.IsAsserted);
        Assert.Equal(0x00, cia.Read(0xDC0D));

        cia.Write(0xDC0E, 0x11);

        for (var cycle = 0; cycle < 64 && !irq.IsAsserted; cycle++)
            cia.Tick();

        Assert.True(irq.IsAsserted);
        Assert.Equal(0x83, cia.Read(0xDC0D));
    }

    /// <summary>
    /// FR: FR-CIA-002, FR: FR-CIA-TOD, TR: TR-CYCLE-001.
    /// Use case: With CRB ALARM=0, writes to $DC08-$DC0B target the TOD
    /// clock latch; with CRB ALARM=1 (bit 7) those writes update the alarm
    /// latch instead. On TOD == alarm the CIA must raise the ALARM IRQ.
    /// Real 6526 HOUR is 12-hour BCD (1..12) with AM/PM in bit 7; the
    /// 12 PM -> 1 AM rollover toggles bit 7.
    /// Acceptance: After loading the clock with $12:59:59:09 PM and the
    /// alarm with $01:00:00:00 AM, the next TOD alarm latches bit 2.
    /// 2026-11-24, FR-CIA-007 ac-02/ac-04. With the TOD event in its own
    /// clock, pinned c64 reports IRQ pending and peeks $04. A CPU ICR read
    /// on the next clock returns $84 and releases the line.
    /// </summary>
    [Fact]
    public void TodWritesTargetClockByDefaultAndAlarmWhenCrbAlarmBitIsSet()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = CreateCia1(bus, irq);

        // CRB.7 = 0 by default -> writes target live TOD clock.
        // 2026-11-26, FR-CIA-002 ac-03/ac-tod-pinned-hours-and-digit-carry.
        // The live HOUR write flips 0x92 to 12 AM, and TENTHS restarts it.
        cia.Write(0xDC0B, 0x92);
        cia.Write(0xDC09, 0x59);
        cia.Write(0xDC0A, 0x59);
        cia.Write(0xDC08, 0x09);

        // CRB.7 = 1 -> writes target ALARM. Load ALARM = 01:00:00.00 AM.
        cia.Write(0xDC0F, 0x80);
        cia.Write(0xDC08, 0x00);
        cia.Write(0xDC09, 0x00);
        cia.Write(0xDC0A, 0x00);
        cia.Write(0xDC0B, 0x01);
        cia.Write(0xDC0D, 0x84);

        cia.Tick();
        cia.ClockTod();
        Assert.Equal(0x04, cia.Peek(0xDC0D));
        Assert.True(irq.IsAsserted);
        cia.Tick();

        Assert.Equal(0x00, cia.Read(0xDC08));
        Assert.Equal(0x00, cia.Read(0xDC09));
        Assert.Equal(0x00, cia.Read(0xDC0A));
        Assert.Equal(0x01, cia.Read(0xDC0B));
        Assert.True(irq.IsAsserted);
        Assert.Equal(0x84, cia.Read(0xDC0D));
        Assert.False(irq.IsAsserted);
    }

    /// <summary>
    /// FR: FR-CIA-006, TR: TR-CYCLE-001.
    /// Use case: A CIA2 timer underflow on the C64 routes to the CPU's
    /// NMI line (not IRQ); the SystemClock must dispatch the NMI on the
    /// underflow cycle and the CPU must execute the standard NMI sequence.
    /// Acceptance: After 4 cycles of clock stepping, the CPU's PC equals
    /// the NMI vector target ($0800), I is set, and PCL/PCH are on stack.
    /// </summary>
    [Fact]
    public void SystemClock_DispatchesCia2TimerUnderflowAsNmi()
    {
        var bus = new MockBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var cpu = new Mos6502(bus)
        {
            PC = 0x0400,
            S = 0xFF
        };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var clock = new SystemClock(985_248, cpu, irq, nmi);
        clock.Register(cia2);

        bus.SetMemory(0xFFFA, 0x00);
        bus.SetMemory(0xFFFB, 0x08);
        cia2.Write(0xDD04, 0x01);
        cia2.Write(0xDD05, 0x00);
        cia2.Write(0xDD0D, 0x81);
        cia2.Write(0xDD0E, 0x11);

        for (var i = 0; i < 16 && cpu.PC == 0x0400; i++)
            clock.Step();

        Assert.Equal(0x0800, cpu.PC);
        Assert.Equal(0x04, cpu.P & 0x04);
        Assert.Equal(0x00, bus.Read(0x01FE));
        Assert.Equal(0x04, bus.Read(0x01FF));
    }

    /// <summary>
    /// FR: FR-CIA-006, TR: TR-CYCLE-001.
    /// Use case: NMI is edge-triggered: while the CIA2 NMI line stays
    /// asserted (because the ICR was not read to clear it), the CPU must
    /// not re-enter the NMI sequence on later cycles.
    /// Acceptance: After 4 cycles the CPU executes NMI once; running an
    /// additional 4 cycles must leave the stack pointer unchanged and PC
    /// still inside the handler ($0800).
    /// </summary>
    [Fact]
    public void SystemClock_DoesNotRetriggerNmiWhileLineRemainsAsserted()
    {
        var bus = new MockBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var cpu = new Mos6502(bus)
        {
            PC = 0x0400,
            S = 0xFF
        };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var clock = new SystemClock(985_248, cpu, irq, nmi);
        clock.Register(cia2);

        bus.SetMemory(0xFFFA, 0x00);
        bus.SetMemory(0xFFFB, 0x08);
        cia2.Write(0xDD04, 0x01);
        cia2.Write(0xDD05, 0x00);
        cia2.Write(0xDD0D, 0x81);
        cia2.Write(0xDD0E, 0x11);

        for (var i = 0; i < 16 && cpu.PC == 0x0400; i++)
            clock.Step();

        var stackAfterFirstNmi = cpu.S;

        clock.Step(4);

        Assert.True(nmi.IsAsserted);
        Assert.Equal(0x0800, cpu.PC);
        Assert.Equal(stackAfterFirstNmi, cpu.S);
    }

    private sealed class MockBus : IBus
    {
        private readonly byte[] _memory = new byte[65536];

        public void SetMemory(int address, byte value) => _memory[address & 0xFFFF] = value;

        public byte Read(ushort address) => _memory[address];

        public void Write(ushort address, byte value) => _memory[address] = value;

        public byte Peek(ushort address) => _memory[address];

        public void RegisterDevice(IAddressSpace device)
        {
        }

        public void UnregisterDevice(IAddressSpace device)
        {
        }
    }
}
