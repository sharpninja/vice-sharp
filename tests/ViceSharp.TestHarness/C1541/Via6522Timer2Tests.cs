namespace ViceSharp.TestHarness.C1541;

using FluentAssertions;
using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;

/// <summary>
/// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
/// Use case: 1541 firmware uses VIA timer 2 in one-shot phi2 mode to time
/// disk-controller delays. ACR bit 5 = 0 selects phi2 countdown; underflow
/// latches IFR bit 5 and (gated by IER bit 5) asserts IRQ. T2 is one-shot:
/// after underflow it does not re-fire IFR until reload. Reading T2 lo ($08)
/// clears IFR bit 5; writing T2 hi ($09) reloads counter from latch + low
/// counter byte and clears IFR bit 5. ACR bit 5 = 1 selects pulse-count on
/// PB6 (PB6 input plumbing deferred).
/// </summary>
/// <remarks>2026-12-12: FR-VIA-001 (ac-t2-native-cascaded-underflow). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class Via6522Timer2Tests
{
    private const ushort Base = 0x1800;
    private const byte IfrT2 = 0x20;
    private const byte IfrAny = 0x80;

    private static (Via6522 via, InterruptLine irq) CreateVia()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var via = new Via6522(bus, irq) { BaseAddress = Base, Size = 0x0400 };
        via.Reset();
        return (via, irq);
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow.
    /// Follow viacore.c's low-zero and next-clock underflow alarms through a
    /// board clock bus transfer. Resume from either side of the first alarm.
    /// </summary>
    /// <param name="afterFirstAlarm">The existing afterFirstAlarm input.</param>
    /// <remarks>2026-12-12: FR-VIA-001 (ac-t2-native-cascaded-underflow). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Native_t2_preserves_cascade_and_irq_order(bool afterFirstAlarm)
    {
        var (via, irq) = CreateVia();
        const ulong firstClock = 1000;
        var source = new NativeViaContinuation(firstClock, 0xFFFF, null, 0, 1001, 1001, null, null, null,
            PortA: 0, PortB: 0, Ddra: 0, Ddrb: 0, ShiftRegister: 0, Acr: 0, Pcr: 0, Ifr: 0, Ier: IfrT2,
            Timer2LatchLow: 1, Timer2LatchHigh: 1, Timer2Low: 1, Timer2High: 1,
            Timer2LowActive: true, Timer2IrqAllowed: true, OldPa: 0xFF, OldPb: 0xFF,
            InputLatchA: 0, InputLatchB: 0, ShiftState: 16, Timer1Pb7: 0, Pins: 0x11);
        const long originalIrqClock = 1257;
        long irqSourceClock = originalIrqClock;
        if (afterFirstAlarm)
        {
            // viacore_snapshot_read_module reconstructs t2zero from the
            // low byte $FF and still restores the pending underflow callback.
            source = source with
            {
                Clock = 1002, Timer2Zero = originalIrqClock, Timer2LowAlarm = originalIrqClock,
                Timer2UnderflowAlarm = 1002, Timer2High = 0
            };
            irqSourceClock = 1513;
        }

        var clock = new SystemClock(1_000_000);
        clock.Register(via);
        ushort busValue = 0xFFFF;
        byte busFlags = 0xFF;
        clock.Register(new Timer2BusProbe(() =>
        {
            if (clock.TotalCycles != irqSourceClock + 1)
                return;
            busFlags = via.Read(Base + 0x0D);
            busValue = (ushort)(via.Read(Base + 0x09) << 8 | via.Read(Base + 0x08));
            Assert.False(irq.IsAsserted);
        }));
        clock.RestoreLegacyPosition((long)source.Clock);
        via.RestoreCheckpoint(source.ProjectTimerAndPortCheckpoint(source.Clock, "test VIA"));
        Assert.Equal(afterFirstAlarm ? 0x00FF : 0x0101, PeekCounter());
        if (!afterFirstAlarm)
        {
            clock.Step(2);
            Assert.Equal(0x00FF, PeekCounter());
            Assert.False(irq.IsAsserted);
        }
        BanachVerifyTimer2IrqOrder(clock, via, irq, irqSourceClock, ref busValue, ref busFlags, PeekCounter);

        int PeekCounter() => via.Peek(Base + 0x09) << 8 | via.Peek(Base + 0x08);
    }

    /// <summary>2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Read the timer during the PHI2 bus phase.</summary>
    private sealed class Timer2BusProbe(Action read) : IClockedDevice
    {
        public DeviceId Id => new(0xFE);
        public string Name => "Timer 2 bus probe";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi2;
        public void Tick() => read();
        public void Reset() { }
    }

    /// <summary>
    /// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
    /// Use case: T2 in phi2 mode (ACR bit 5 = 0) must count down on every phi2
    /// tick after the high byte write loads the counter, and underflow must
    /// latch IFR bit 5.
    /// Acceptance: Latch lo = 0x05, write hi = 0x00 (loads counter to 0x0005
    /// and starts T2). After N+2 ticks (VICE: 5,4,3,2,1,0,underflow) IFR bit 5
    /// is set.
    /// </summary>
    [Fact]
    public void T2Phi2_CountdownToUnderflow_SetsIfrBit5()
    {
        var (via, _) = CreateVia();
        via.Write(Base + 0x0B, 0x00); // ACR: T2 phi2 mode (bit 5 = 0)
        via.Write(Base + 0x08, 0x05); // T2 latch lo
        via.Write(Base + 0x09, 0x00); // T2 hi: load counter to 0x0005 + start

        for (int i = 0; i < 6; i++) via.Tick(); // N+1

        (via.Read(Base + 0x0D) & IfrT2).Should().Be(IfrT2);
    }

    /// <summary>
    /// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
    /// Use case: With IER bit 5 enabled, T2 underflow must assert the drive IRQ
    /// line. Reading T2 lo ($08) clears IFR bit 5 and (with no other pending
    /// flags) releases the IRQ line.
    /// Acceptance: After T2 underflow with IER bit 5 set, IRQ is asserted; after
    /// reading $08, IFR bit 5 is cleared and IRQ is released.
    /// </summary>
    [Fact]
    public void T2Phi2_Underflow_AssertsIrq_WhenIerBit5Enabled()
    {
        var (via, irq) = CreateVia();
        via.Write(Base + 0x0E, (byte)(IfrAny | IfrT2)); // IER: enable T2
        via.Write(Base + 0x0B, 0x00); // ACR: T2 phi2 mode
        via.Write(Base + 0x08, 0x02); // T2 latch lo
        via.Write(Base + 0x09, 0x00); // load + start

        for (int i = 0; i < 3; i++) via.Tick(); // N+1

        irq.IsAsserted.Should().BeTrue();
        var ifrBeforeRead = via.Peek(Base + 0x0D);
        (ifrBeforeRead & IfrT2).Should().Be(IfrT2);

        // Read T2 lo: clears IFR bit 5 and releases IRQ.
        _ = via.Read(Base + 0x08);

        (via.Read(Base + 0x0D) & IfrT2).Should().Be(0);
        irq.IsAsserted.Should().BeFalse();
    }

    /// <summary>
    /// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
    /// Use case: T2 is one-shot: after the first underflow + IFR-bit-5 clear,
    /// the chip must NOT re-latch IFR bit 5 from continued phi2 ticks until the
    /// program reloads T2 by writing $09 again. The counter is allowed to keep
    /// wrapping (NMOS behaviour) but the flag stays clear.
    /// Acceptance: Drive T2 to underflow, clear IFR via $08 read, tick another
    /// 128 phi2 cycles - IFR bit 5 remains clear and IRQ stays released.
    /// </summary>
    [Fact]
    public void T2Phi2_OneShot_DoesNotReFireAfterUnderflowAndClear()
    {
        var (via, irq) = CreateVia();
        via.Write(Base + 0x0E, (byte)(IfrAny | IfrT2)); // IER bit 5
        via.Write(Base + 0x0B, 0x00); // ACR: T2 phi2
        via.Write(Base + 0x08, 0x01); // T2 latch lo
        via.Write(Base + 0x09, 0x00); // load + start

        for (int i = 0; i < 2; i++) via.Tick(); // N+1
        (via.Read(Base + 0x0D) & IfrT2).Should().Be(IfrT2);

        _ = via.Read(Base + 0x08); // clear IFR bit 5
        (via.Read(Base + 0x0D) & IfrT2).Should().Be(0);
        irq.IsAsserted.Should().BeFalse();

        for (int i = 0; i < 128; i++) via.Tick();

        (via.Read(Base + 0x0D) & IfrT2).Should().Be(0);
        irq.IsAsserted.Should().BeFalse();
    }

    /// <summary>
    /// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
    /// Use case: Writing $09 reloads the T2 counter from the high byte + the
    /// existing low latch and clears IFR bit 5 (write-clear semantics matching
    /// the NMOS 6522).
    /// Acceptance: After T2 underflow leaves IFR bit 5 set, writing 0x00 to
    /// $09 clears IFR bit 5.
    /// </summary>
    [Fact]
    public void T2Phi2_WriteHi_Reloads_AndClearsIfrBit5()
    {
        var (via, _) = CreateVia();
        via.Write(Base + 0x0B, 0x00); // ACR: T2 phi2
        via.Write(Base + 0x08, 0x01); // T2 latch lo
        via.Write(Base + 0x09, 0x00); // load + start

        for (int i = 0; i < 2; i++) via.Tick(); // N+1
        (via.Read(Base + 0x0D) & IfrT2).Should().Be(IfrT2);

        // Reload + clear: write hi with a new value.
        via.Write(Base + 0x09, 0x00);

        (via.Read(Base + 0x0D) & IfrT2).Should().Be(0);
    }

    /// <summary>
    /// FR/TR: FR-VIA (BACKFILL-VIA timer-2).
    /// Use case: ACR bit 5 = 1 selects pulse-count mode on PB6 (count negative
    /// edges of PB6). The current build recognises the mode but has no PB6 pin
    /// input plumbed, so the T2 counter must NOT advance on phi2 ticks. PB6
    /// pulse-count wiring is deferred to a later slice.
    /// Acceptance: With ACR bit 5 = 1 and T2 loaded with 0x05, ticking 32 phi2
    /// cycles leaves IFR bit 5 cleared (no underflow) - phi2 countdown is gated
    /// off and no PB6 stimulus exists in this build.
    /// </summary>
    [Fact]
    public void T2PulseCountMode_PhiTicksDoNotAdvanceCounter_AndDoNotUnderflow()
    {
        var (via, _) = CreateVia();
        via.Write(Base + 0x0B, 0x20); // ACR bit 5 = 1: pulse-count mode
        via.Write(Base + 0x08, 0x05); // T2 latch lo
        via.Write(Base + 0x09, 0x00); // load + start

        for (int i = 0; i < 32; i++) via.Tick();

        (via.Read(Base + 0x0D) & IfrT2).Should().Be(0);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="via">The existing via input.</param>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="irqSourceClock">The existing irqSourceClock input.</param>
    /// <param name="busValue">The existing busValue input, retaining the caller's shared cell.</param>
    /// <param name="busFlags">The existing busFlags input, retaining the caller's shared cell.</param>
    /// <param name="PeekCounter">The existing PeekCounter input.</param>
    /// <remarks>2026-12-12: FR-VIA-001 (ac-t2-native-cascaded-underflow). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachVerifyTimer2IrqOrder(SystemClock clock, Via6522 via, InterruptLine irq, long irqSourceClock, ref ushort busValue, ref byte busFlags, Func<int> PeekCounter) {

        clock.Step(irqSourceClock - clock.TotalCycles);
        Assert.Equal(0, PeekCounter());
        Assert.False(irq.IsAsserted);
        clock.Step();

        Assert.Equal(0, busValue);
        Assert.Equal(0, busFlags & IfrT2);
        Assert.Equal(0xFFFF, PeekCounter());
        Assert.Equal(IfrT2, via.Peek(Base + 0x0D) & IfrT2);
        Assert.True(irq.IsAsserted);
        Assert.Equal(irqSourceClock, irq.CaptureReplayState().AssertClock);
        _ = via.Read(Base + 0x08);
        clock.Step(0x10000);
        Assert.False(irq.IsAsserted);
        Assert.Equal(0, via.Peek(Base + 0x0D) & IfrT2);
        via.Write(Base + 0x08, 0);
        via.Write(Base + 0x09, 0);
        clock.Step();
        Assert.Equal(0, PeekCounter());
        Assert.False(irq.IsAsserted);
        clock.Step();
        Assert.Equal(0xFFFF, PeekCounter());
        Assert.True(irq.IsAsserted);

    }
}
