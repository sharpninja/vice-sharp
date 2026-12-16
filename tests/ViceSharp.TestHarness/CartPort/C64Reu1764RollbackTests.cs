using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback and ac-c64-reu-grant-rollback.
/// Verify an in-flight 1764 rollback at the registered restore boundary.
/// </summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64Reu1764RollbackTests
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Observations at the host bus, REC and IRQ line.</summary>
    private sealed record SwapObservation(
        bool Attached, bool IrqRestored, byte FirstHostByteAfterGrant, byte SecondHostByteAfterFirstGrant,
        byte FirstHostByteAtEnd, byte SecondHostByteAtEnd, int HostWrites, int CompletionStatus,
        int PublishedHostAddress, int PublishedLength, int ReloadedHostAddress,
        bool ExternalIrqAfterAck, bool IrqAfterExternalRelease, byte FloatingByte, byte FirstReuByte, byte SecondReuByte);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback.
    /// reu.c's SWAP and DMA completion publish the exchanged bytes and final count of one.
    /// </summary>
    private static void AssertSwap(SwapObservation actual) =>
        Assert.Equal(new SwapObservation(true, true, 0x71, 0xa2, 0x71, 0x84, 2, 0xd0,
            0x3101, 1, 0x3022, true, false, 0x84, 0xa1, 0xa2), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback. Reject lost or repeated DMA and IRQ state.</summary>
    [Fact]
    public void Mock_swap_transcript_diagnoses_each_rollback_observation()
    {
        var saved = new SwapObservation(true, true, 0x71, 0xa2, 0x71, 0x84, 2, 0xd0,
            0x3101, 1, 0x3022, true, false, 0x84, 0xa1, 0xa2);
        AssertSwap(saved);
        foreach (var wrong in new[]
        {
            saved with { Attached = false },
            saved with { IrqRestored = false },
            saved with { FirstHostByteAfterGrant = 0xa1 },
            saved with { SecondHostByteAfterFirstGrant = 0x84 },
            saved with { FirstHostByteAtEnd = 0xa1 },
            saved with { SecondHostByteAtEnd = 0xa2 },
            saved with { HostWrites = 3 },
            saved with { CompletionStatus = 0x50 },
            saved with { PublishedHostAddress = 0x3100 },
            saved with { PublishedLength = 0 },
            saved with { ReloadedHostAddress = 0x3122 },
            saved with { ExternalIrqAfterAck = false },
            saved with { IrqAfterExternalRelease = true },
            saved with { FloatingByte = 0xe7 },
            saved with { FirstReuByte = 0 },
            saved with { SecondReuByte = 0 }
        })
            Assert.Throws<EqualException>(() => AssertSwap(wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback.
    /// reu.c performs a post-write BA check and a terminal clock before publishing completion.
    /// </summary>
    private static void AssertGrants(Reu1764BusAction[] actual) =>
        Assert.Equal<Reu1764BusAction>(
            [Reu1764BusAction.Hold, Reu1764BusAction.Hold, Reu1764BusAction.Hold, Reu1764BusAction.Finish, Reu1764BusAction.Pass],
            actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Detect a lost VIC wait or premature completion.</summary>
    [Fact]
    public void Mock_grant_transcript_rejects_each_wrong_boundary()
    {
        Reu1764BusAction[] correct =
            [Reu1764BusAction.Hold, Reu1764BusAction.Hold, Reu1764BusAction.Hold, Reu1764BusAction.Finish, Reu1764BusAction.Pass];
        AssertGrants(correct);
        for (var i = 0; i < correct.Length; i++)
        {
            var wrong = correct.ToArray();
            wrong[i] = Reu1764BusAction.Transfer;
            Assert.Throws<EqualException>(() => AssertGrants(wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-rollback.
    /// Use the actual C64 memory map, controller and grant code. Instrument only DMA host writes.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Fact]
    public void Failed_restore_resumes_the_attached_Reu_swap()
    {
        var board = C64ViceStartupTests.CreateMachine("c64c", 1);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var external = Assert.IsAssignableFrom<IInterruptSource>(board.Devices.GetByRole(DeviceRole.Cia1));
        var irq = Assert.IsType<InterruptLine>(Assert.Single(external.ConnectedLines));
        var writes = new List<ushort>();
        var reu = new Reu1764Controller(new byte[Reu1764Controller.Capacity], memory.ReadDma, (address, value) =>
        {
            writes.Add(address);
            memory.WriteDma(address, value);
        }, irq, () => clock.TotalCycles);
        var port = new C64Reu1764Port(reu, C64PeripheralCatalog.Reu1764, vic, () => true);
        memory.ConnectCartridgeIo2(port);
        reu.Attach();

        var bus = board.Bus;
        BanachPrepareReuRollback(bus, port, reu, irq, external, clock, writes, Program, Grant);

        var session = new EmulatorRuntimeSession("reu-rollback", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        bool mutationReached = false;
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(context, () => new C64NativeSnapshotRollback(board).Restore, ApplyThenFail,
                TestContext.Current.CancellationToken));
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.Equal(context.Generation, session.SnapshotMutationGeneration);
        Assert.True(mutationReached);
        BanachObserveReuRollback(reu, irq, bus, port, writes, external, clock, Program, Grant);

        void Program(ushort host, int expansion, ushort count, byte command) => BanachProgramRollbackReu(host, expansion, count, command, bus);

        void Grant(int count) => BanachGrantRollbackReu(count, port);

        void ApplyThenFail() => BanachApplyReuThenFail(board, port, reu, irq, external, clock, bus, ref mutationReached, Program, Grant);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-reu-grant-rollback. Resume the second blocked write, VIC wait and terminal clock.</summary>
    [Fact]
    public void Restored_arbiter_resumes_the_terminal_write_wait()
    {
        var arbiter = new Reu1764BusArbiter();
        arbiter.RecordTransfer(Reu1764DmaPhase.Write);
        var first = arbiter.Select(false, true, true, false, true, false);
        Assert.Equal(Reu1764BusAction.Transfer, first);
        arbiter.RecordTransfer(Reu1764DmaPhase.Write);
        RestoreAcrossReset();
        var second = arbiter.Select(false, true, true, false, false, true);
        RestoreAcrossReset();
        AssertGrants([second,
            arbiter.Select(false, true, true, false, false, true),
            arbiter.Select(false, false, false, false, false, true),
            arbiter.Select(false, false, false, false, false, true),
            arbiter.Select(false, false, false, false, false, false)]);

        void RestoreAcrossReset()
        {
            var checkpoint = arbiter.CaptureCheckpoint();
            arbiter.Reset();
            arbiter.RestoreCheckpoint(checkpoint);
        }
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="host">The existing host input.</param>
    /// <param name="expansion">The existing expansion input.</param>
    /// <param name="count">The existing count input.</param>
    /// <param name="command">The existing command input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachProgramRollbackReu(ushort host, int expansion, ushort count, byte command, IBus bus) {

            bus.Write(0xdf02, unchecked((byte)host));
            bus.Write(0xdf03, (byte)(host >> 8));
            bus.Write(0xdf04, unchecked((byte)expansion));
            bus.Write(0xdf05, unchecked((byte)(expansion >> 8)));
            bus.Write(0xdf06, (byte)(expansion >> 16));
            bus.Write(0xdf07, unchecked((byte)count));
            bus.Write(0xdf08, (byte)(count >> 8));
            bus.Write(0xdf01, command);
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="count">The existing count input.</param>
    /// <param name="port">The existing port input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachGrantRollbackReu(int count, C64Reu1764Port port) {

            for (int i = 0; i < count; i++)
                Assert.True(port.TryOccupyBus());
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="board">The existing board input.</param>
    /// <param name="port">The existing port input.</param>
    /// <param name="reu">The existing reu input.</param>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="external">The existing external input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="mutationReached">The existing mutationReached input, retaining the caller's shared cell.</param>
    /// <param name="Program">The existing Program input.</param>
    /// <param name="Grant">The existing Grant input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachApplyReuThenFail(IMachine board, C64Reu1764Port port, Reu1764Controller reu, InterruptLine irq, IInterruptSource external, SystemClock clock, IBus bus, ref bool mutationReached, Action<ushort, int, ushort, byte> Program, Action<int> Grant) {

            board.Reset();
            port.Reset();
            reu.Detach();
            reu.Attach();
            irq.Release(reu, clock.TotalCycles);
            irq.Release(external, clock.TotalCycles);
            bus.Write(0x2000, 0xe7);
            Program(0x2000, 0x40, 1, 0x90);
            Grant(1);
            Assert.False(port.TryOccupyBus());
            reu.Detach();
            mutationReached = true;
            throw new InvalidOperationException("Injected failure after changing the live hardware.");
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="reu">The existing reu input.</param>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="port">The existing port input.</param>
    /// <param name="writes">The existing writes input.</param>
    /// <param name="external">The existing external input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="Program">The existing Program input.</param>
    /// <param name="Grant">The existing Grant input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachObserveReuRollback(Reu1764Controller reu, InterruptLine irq, IBus bus, C64Reu1764Port port, List<ushort> writes, IInterruptSource external, SystemClock clock, Action<ushort, int, ushort, byte> Program, Action<int> Grant) {

        bool attached = reu.IsAttached;
        bool irqRestored = irq.CaptureSources().Contains(reu.Id.Value);
        Grant(1);
        byte firstAfterGrant = bus.Peek(0x30ff);
        byte secondAfterGrant = bus.Peek(0x3100);
        Grant(2);
        Assert.False(port.TryOccupyBus());
        byte firstAtEnd = bus.Peek(0x30ff);
        byte secondAtEnd = bus.Peek(0x3100);
        int completedWrites = writes.Count;
        Assert.Equal<ushort>([0x30ff, 0x3100], writes);
        int completion = bus.Read(0xdf00);
        bool externalAfterAck = irq.IsAsserted;
        irq.Release(external, clock.TotalCycles);
        bool irqAfterExternalRelease = irq.IsAsserted;
        int hostAddress = bus.Peek(0xdf02) | (bus.Peek(0xdf03) << 8);
        int length = bus.Peek(0xdf07) | (bus.Peek(0xdf08) << 8);
        bus.Write(0xdf02, 0x22);
        int reloadedHost = bus.Peek(0xdf02) | (bus.Peek(0xdf03) << 8);

        Program(0x3022, 0x40000, 1, 0x91);
        Grant(1);
        Assert.False(port.TryOccupyBus());
        Program(0x3023, 0x40, 2, 0x91);
        Grant(2);
        Assert.False(port.TryOccupyBus());
        AssertSwap(new SwapObservation(attached, irqRestored, firstAfterGrant, secondAfterGrant, firstAtEnd,
            secondAtEnd, completedWrites, completion, hostAddress, length, reloadedHost,
            externalAfterAck, irqAfterExternalRelease, bus.Peek(0x3022), bus.Peek(0x3023), bus.Peek(0x3024)));

    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="port">The existing port input.</param>
    /// <param name="reu">The existing reu input.</param>
    /// <param name="irq">The existing irq input.</param>
    /// <param name="external">The existing external input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="writes">The existing writes input.</param>
    /// <param name="Program">The existing Program input.</param>
    /// <param name="Grant">The existing Grant input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-reu-rollback, ac-c64-reu-grant-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachPrepareReuRollback(IBus bus, C64Reu1764Port port, Reu1764Controller reu, InterruptLine irq, IInterruptSource external, SystemClock clock, List<ushort> writes, Action<ushort, int, ushort, byte> Program, Action<int> Grant) {
        bus.Write(0, 7);
        bus.Write(1, 0x37);
        bus.Write(0x2000, 0x71);
        bus.Write(0x2001, 0x84);
        bus.Write(0x30ff, 0xa1);
        bus.Write(0x3100, 0xa2);
        bus.Write(0xdf09, 0xc0);
        Program(0x2000, 0x40, 2, 0x90);
        Grant(2);
        Assert.False(port.TryOccupyBus());
        Assert.Contains(reu.Id.Value, irq.CaptureSources());
        irq.Assert(external, clock.TotalCycles);
        Program(0x30ff, 0x40, 2, 0x92);
        Grant(1);
        Assert.Empty(writes);

    }
}
