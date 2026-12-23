using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.Vic20.Vic20NativeSnapshotStagingTests;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20LiveViaInterruptTests
{
    /// <summary>2026-12-22, TR-SYSTEM-CORE-001 ac-vic20-irq-nmi-vector-redirection. Verify the two-clock boundary and unchanged IRQ stack.</summary>
    [Theory]
    [InlineData(61)]
    [InlineData(62)]
    public void Mock_irq_redirection_rejects_wrong_stack_vector_and_pending_edge(int nmiClock)
    {
        var correct = new IrqRedirectionObservation(
        [
            new(61, 0x0225, 0x22, 0xFE, TransferKind.Write, 0x01FF, 0x02),
            new(62, 0x0225, 0x22, 0xFD, TransferKind.Write, 0x01FE, 0x25),
            new(63, 0x0225, 0x22, 0xFC, TransferKind.Write, 0x01FD, 0x22),
            new(64, 0x0225, 0x26, 0xFC, TransferKind.Read, nmiClock == 61 ? (ushort)0xFFFA : (ushort)0xFFFE,
                nmiClock == 61 ? (byte)0xA9 : (byte)0x72),
            new(65, 0x0225, 0x26, 0xFC, TransferKind.Read, nmiClock == 61 ? (ushort)0xFFFB : (ushort)0xFFFF,
                nmiClock == 61 ? (byte)0xFE : (byte)0xFF)
        ], nmiClock == 61 ? (ushort)0xFEA9 : (ushort)0xFF72, nmiClock == 61 ? null : 62UL);
        AssertIrqRedirection(nmiClock, correct);
        Assert.ThrowsAny<XunitException>(() => AssertIrqRedirection(nmiClock, correct with { PendingEdge = nmiClock == 61 ? 61UL : null }));
        Assert.ThrowsAny<XunitException>(() => AssertIrqRedirection(nmiClock, correct with { Handler = 0x0200 }));
        foreach (int index in new[] { 0, 1, 2, 3, 4 })
        {
            var wrong = correct.Transfers.ToArray();
            wrong[index] = wrong[index] with { Address = (ushort)(wrong[index].Address ^ 4) };
            Assert.ThrowsAny<XunitException>(() => AssertIrqRedirection(nmiClock, correct with { Transfers = wrong }));
        }
    }

    /// <summary>2026-12-22, TR-SYSTEM-CORE-001 ac-vic20-irq-nmi-vector-redirection. Bind the same checks to a real IRQ entry and a released VIA1 NMI pulse.</summary>
    [Theory]
    [InlineData("vic20", 61)]
    [InlineData("vic20", 62)]
    [InlineData("vic20ntsc", 61)]
    [InlineData("vic20ntsc", 62)]
    public void Board_redirects_admitted_irq_only_for_mature_nmi(string model, int nmiClock)
    {
        var transfers = new List<CheckpointTransfer>();
        var machine = new ArchitectureBuilder(CreateFixtureRoms()).BuildVic20Machine(new Vic20Descriptor(model),
            bus => new CheckpointBusCapture(bus, transfers.Add), usePackedKernalFetch: false);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var via = Assert.IsType<Via6522>(machine.Devices.GetByRole(DeviceRole.Via1));
        var nmi = Assert.IsType<InterruptLine>(Assert.Single(via.ConnectedLines));
        var probe = new CheckpointPhi2Registers(clock, cpu);
        clock.Register(probe);
        for (int step = 0; step < 4; step++)
            clock.Step();
        InstallTimerProgram(machine.Bus, cpu, nmi: false);
        var rows = new List<ObservedClock>();
        while (clock.TotalCycles < 65)
        {
            if (clock.TotalCycles == nmiClock)
            {
                nmi.Assert(via, nmiClock);
                nmi.Release(via, nmiClock);
            }
            transfers.Clear();
            clock.Step();
            if (clock.TotalCycles >= 61)
                rows.Add(SampleIrqRedirection(probe, Assert.Single(transfers)));
        }

        AssertIrqRedirection(nmiClock, new([..rows], cpu.PC, clock.CaptureInterruptTiming().VicNmiAssertionClock));
    }

    /// <summary>2026-12-22, ac-vic20-irq-nmi-vector-redirection. Observe the physical transfer and CPU state at the same closing edge.</summary>
    private static ObservedClock SampleIrqRedirection(CheckpointPhi2Registers probe, CheckpointTransfer transfer)
    {
        var kind = transfer.IsWrite ? TransferKind.Write : transfer.IsDummy ? TransferKind.DummyRead : TransferKind.Read;
        var registers = probe.Registers;
        return new((int)probe.Clock, (ushort)registers.Pc, (byte)registers.P, (byte)registers.Sp, kind, transfer.Address, transfer.Value);
    }

    /// <summary>2026-12-22, ac-vic20-irq-nmi-vector-redirection. Apply the pinned DO_IRQBRK vector decision to the existing IRQ entry oracle.</summary>
    private static void AssertIrqRedirection(int nmiClock, IrqRedirectionObservation actual)
    {
        var expected = CreateExpectedEntry(nmi: false).Clocks.Where(row => row.Clock is >= 61 and <= 65).ToArray();
        bool redirects = 63 - nmiClock >= 2;
        if (redirects)
        {
            expected[3] = expected[3] with { Address = 0xFFFA, Data = 0xA9 };
            expected[4] = expected[4] with { Address = 0xFFFB, Data = 0xFE };
        }
        Assert.Equal((IEnumerable<ObservedClock>)expected, actual.Transfers);
        Assert.Equal(redirects ? (ushort)0xFEA9 : (ushort)0xFF72, actual.Handler);
        Assert.Equal(redirects ? null : (ulong?)nmiClock, actual.PendingEdge);
    }

    /// <summary>2026-12-22, ac-vic20-irq-nmi-vector-redirection. Preserve the stack, vector, final handler and remaining edge together.</summary>
    private sealed record IrqRedirectionObservation(ObservedClock[] Transfers, ushort Handler, ulong? PendingEdge);
}
