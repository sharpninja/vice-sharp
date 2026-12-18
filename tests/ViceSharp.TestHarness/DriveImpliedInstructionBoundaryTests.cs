using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Separate a drive's implied instruction from the following branch.</summary>
public sealed class DriveImpliedInstructionBoundaryTests
{
    private sealed record Observation(long Clocks, ushort Pc, byte X, bool AtBoundary);

    private static readonly Observation Stock = new(2, 0x0303, 7, true);

    /// <summary>
    /// FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Use case: Stock INX finishes after two clocks following a zero-page indexed store.
    /// Acceptance: A combined branch and delayed register or PC values fail the same assertion.
    /// </summary>
    [Fact]
    public void Implied_boundary_mock_rejects_the_following_branch_and_uncommitted_state()
    {
        Check(new Observation(2, 0x0303, 7, true));
        Assert.Throws<EqualException>(() => Check(new Observation(5, 0x0300, 7, true)));
        Assert.Throws<EqualException>(() => Check(new Observation(2, 0x0302, 6, false)));
    }

    /// <summary>
    /// FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Use case: Execute the store, INX, and branch sequence from stock 1541 DOS with a controlled bus.
    /// Acceptance: The drive retires INX before the next branch consumes a clock.
    /// </summary>
    [Fact]
    public void Drive_INX_retires_at_the_boundary_after_a_zero_page_indexed_store()
    {
        var bus = new BasicBus();
        var ram = new RamDevice(0, 0x07FF, new byte[2048]);
        bus.RegisterDevice(ram);
        bus.Write(0x0300, 0x95); // STA $20,X
        bus.Write(0x0301, 0x20);
        bus.Write(0x0302, 0xE8); // INX
        bus.Write(0x0303, 0xD0); // BNE $0300
        bus.Write(0x0304, 0xFB);

        var cpu = new Mos6502(bus, useDriveInstructionCoreTiming: true) { PC = 0x0300, X = 6, P = 0x24 };
        var clock = new SystemClock(1_000_000, cpu, new InterruptLine(InterruptType.Irq));
        clock.Register(cpu);
        clock.Step(4);
        clock.Step(2);

        Check(new Observation(clock.TotalCycles - 4, cpu.PC, cpu.X, cpu.IsInstructionBoundary));
    }

    /// <summary>Compare the clocked boundary and visible CPU state together.</summary>
    private static void Check(Observation actual) => Assert.Equal(Stock, actual);
}
