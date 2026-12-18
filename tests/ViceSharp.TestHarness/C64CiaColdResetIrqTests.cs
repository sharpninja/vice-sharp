using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-CIA-007 ac-01/ac-02, FR-MOS6510-INTERRUPT-001
/// ac-06 and TEST-VICE-001 ac-04. Confirm when Timer A first changes
/// the native pending mask after the C64 KERNAL starts it.
/// </summary>
public sealed class C64CiaColdResetIrqTests
{
    /// <summary>Compare the gate clock separately from the IRQ source stamp.</summary>
    private sealed record IrqObservation(long Gate, byte Flags, byte InterruptMask, long? SourceClock);

    /// <summary>
    /// Use case: Boot irq assertions reject the next gate and the wrong source stamp.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-007 ac-01/ac-02. Use each pinned PAL capture.
    /// Reject a deferred notification, a conflated stamp, and a missing gate.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Boot_irq_assertions_reject_the_next_gate_and_the_wrong_source_stamp(bool newCia)
    {
        var expected = NativeIrqWindow(newCia);
        AssertIrqWindow(newCia, expected.ToArray());

        Reject([expected[0], expected[1] with { InterruptMask = 0 }, expected[2]]);
        Reject([expected[0], expected[1] with { SourceClock = expected[1].SourceClock + 1 }, expected[2]]);
        Reject([expected[0], expected[1] with { Flags = (byte)(expected[1].Flags ^ 0x80) }, expected[2]]);
        Reject([expected[0], expected[1]]);

        void Reject(IrqObservation[] candidate) =>
            Assert.ThrowsAny<XunitException>(() => AssertIrqWindow(newCia, candidate));
    }

    /// <summary>
    /// Use case: Boot timer publishes the pending irq at the native gate.
    /// Acceptance:
    /// 2026-11-26, FR-CIA-007 ac-01/ac-02 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Replay the native KERNAL's CIA1 setup at its source clocks on the
    /// normal staged board and check the combined IRQ's exact stamp.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Boot_timer_publishes_the_pending_irq_at_the_native_gate(bool newCia)
    {
        var board = C64ViceStartupTests.CreateMachine(newCia ? "c64c" : "c64", 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        memory.Span[0x0200] = 0x4c;
        memory.Span[0x0201] = 0;
        memory.Span[0x0202] = 0x02;
        cpu.PC = 0x0200;
        Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).RestartFromRestoredRegisters();

        (long SourceClock, ushort Address, byte Data)[] setup =
        [
            (57, 0xdc0d, 0x7f), (71, 0xdc0e, 0x08), (79, 0xdc0f, 0x08),
            (138, 0xdc04, 0x95), (144, 0xdc05, 0x42), (153, 0xdc0d, 0x81), (165, 0xdc0e, 0x11)
        ];
        foreach (var (sourceClock, address, data) in setup)
        {
            clock.Step(sourceClock - clock.TotalCycles);
            board.Bus.Write(address, data);
        }

        clock.Step(17212 - clock.TotalCycles);
        var actual = new IrqObservation[3];
        for (var index = 0; index < actual.Length; index++)
        {
            clock.Step();
            var source = cia.CaptureIrqPipeline();
            var irq = clock.CaptureStagedInterruptClocks();
            var mask = (byte)((source.LineAsserted ? 2 : 0) | (irq.IrqPending ? 64 : 0));
            actual[index] = new(clock.TotalCycles, source.Flags, mask, irq.IrqAssertClock);
        }

        AssertIrqWindow(newCia, actual);
    }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. Both native CIAs notify the
    /// CPU before gate 17214. The old CIA stamps the following clock.
    /// </summary>
    private static IrqObservation[] NativeIrqWindow(bool newCia)
    {
        byte flags = newCia ? (byte)0x81 : (byte)0x01;
        long sourceClock = newCia ? 17213 : 17214;
        return [new(17213, 0, 0, null), new(17214, flags, 0x42, sourceClock), new(17215, flags, 0x42, sourceClock)];
    }

    /// <summary>2026-11-26, TEST-VICE-001 ac-04. Share the expected rows with the real board binding.</summary>
    private static void AssertIrqWindow(bool newCia, IrqObservation[] actual) =>
        Assert.Equal(NativeIrqWindow(newCia), actual);
}
