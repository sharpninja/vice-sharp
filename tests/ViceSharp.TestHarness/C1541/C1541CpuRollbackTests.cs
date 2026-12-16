using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.C1541;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback.
/// Verify a failed native apply resumes the original drive CPU bus phase.
/// </summary>
public sealed class C1541CpuRollbackTests
{
    private const ushort Target = 0x0712;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. Visible and retained CPU checkpoint values.</summary>
    private sealed record CpuState(ushort Pc, byte A, byte X, byte Y, byte S, byte Flags, int Phase,
        byte Opcode, long Executed, byte OpenBus, byte VBus);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. One resumed write in drive-clock order.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c1541-processor-bus-rollback). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct WriteAt(int Cycle, ushort Address, byte OldValue, byte Data);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback.
    /// Pinned drivecpu.c includes 6510core.c. Its INC absolute performs a dummy store of the old byte and a final store.
    /// </summary>
    private static void AssertWrites(bool afterDummy, WriteAt[] actual)
    {
        WriteAt[] expected = afterDummy ? [new(1, Target, 0x7f, 0x80)] :
            [new(1, Target, 0x7f, 0x7f), new(2, Target, 0x7f, 0x80)];
        Assert.Equal<WriteAt>(expected, actual);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. Compare the checkpoint before either pending access.</summary>
    private static void AssertState(CpuState saved, CpuState restored) => Assert.Equal(saved, restored);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. Reject changed values or a restart boundary.</summary>
    [Fact]
    public void Mock_checkpoint_rejects_every_changed_field()
    {
        var saved = new CpuState(0x0203, 0x91, 0x82, 0x31, 0xfe, 0xa4, 1, 0xee, 8, 0x7f, 0x7f);
        AssertState(saved, saved);
        foreach (var wrong in new[]
        {
            saved with { Pc = 0xc000 },
            saved with { A = 0 },
            saved with { X = 0 },
            saved with { Y = 0 },
            saved with { S = 0 },
            saved with { Flags = 0x24 },
            saved with { Phase = 0 },
            saved with { Opcode = 0xea },
            saved with { Executed = 9 },
            saved with { OpenBus = 0xb5 },
            saved with { VBus = 0x4a }
        })
            Assert.Throws<EqualException>(() => AssertState(saved, wrong));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback. Detect a replayed dummy access or postponed commit.</summary>
    [Fact]
    public void Mock_rmw_rejects_wrong_data_order_and_clock()
    {
        var dummy = new WriteAt(1, Target, 0x7f, 0x7f);
        var final = new WriteAt(2, Target, 0x7f, 0x80);
        AssertWrites(false, [dummy, final]);
        AssertWrites(true, [final with { Cycle = 1 }]);
        Assert.Throws<EqualException>(() => AssertWrites(false, [final]));
        Assert.Throws<EqualException>(() => AssertWrites(false, [final, dummy]));
        Assert.Throws<EqualException>(() => AssertWrites(false, [dummy with { Address = 0x0713 }, final]));
        Assert.Throws<EqualException>(() => AssertWrites(false, [dummy, final with { Data = 0x81 }]));
        Assert.Throws<EqualException>(() => AssertWrites(false, [dummy, final with { OldValue = 0x55 }]));
        Assert.Throws<EqualException>(() => AssertWrites(false, [dummy, final with { Cycle = 3 }]));
        Assert.Throws<EqualException>(() => AssertWrites(true, [dummy, final]));
        Assert.Throws<EqualException>(() => AssertWrites(true, []));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback.
    /// Inject failed apply at each RMW boundary, then observe the pending writes on the actual drive bus.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Failed_restore_resumes_the_saved_rmw_phase(bool afterDummy)
    {
        var session = C64MediaTestHost.CreateRuntimeFactory()
            .Create(new CreateEmulatorSessionRequest("c64", TrueDrive: true));
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = Assert.Single(rig.Coordinator.Systems.Skip(1));
        var bus = Assert.IsType<BasicBus>(drive.Bus);
        var ram = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var tap = new LockFreePubSub();
        bus.ConnectPubSub(tap);
        var writes = new List<MemoryWriteEvent>();
        tap.Subscribe<MemoryWriteEvent>(MemoryWriteEvent.Topic, writes.Add);
        SeedRollbackRmwRegisters(ram, cpu);
        // The legacy CPU decrements its phase before dispatch. Phase 3 is
        // the completed read and phase 2 is the completed dummy write.
        int phase = afterDummy ? 2 : 3;
        for (int cycle = 0; cycle < 12 && (cpu.DebugOpcode != 0xee || cpu.DebugCycle != phase); cycle++)
            drive.Clock.Step();
        AssertSavedRmwBoundary(cpu, phase, bus, afterDummy, writes);
        var saved = Observe();
        long savedDriveClock = drive.Clock.TotalCycles;
        writes.Clear();

        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        int writesBeforeApply = -1;
        int writesAfterApply = -1;
        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            transaction.Commit(context, () => new C64NativeSnapshotRollback(rig).Restore, ApplyThenFail,
                TestContext.Current.CancellationToken));
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
        Assert.Null(session.SnapshotFault);
        Assert.Equal(context.Generation, session.SnapshotMutationGeneration);
        AssertOriginalApplyWriteCounts(writesBeforeApply, writesAfterApply, writes);
        Assert.Equal(savedDriveClock, drive.Clock.TotalCycles);
        AssertState(saved, Observe());

        writes.Clear();
        AssertResumedRmwWrites(afterDummy, writes, drive, ram, cpu, saved);

        CpuState Observe() => new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P, cpu.DebugCycle, cpu.DebugOpcode,
            cpu.ExecutedCycles, bus.Peek(0x8000), bus.VBusLastData);

        void ApplyThenFail()
        {
            writesBeforeApply = writes.Count;
            rig.Reset();
            ram.Span[Target] = 0x55;
            bus.Write(0x8000, 0xb5);
            bus.NoteVBusData(0x4a);
            writesAfterApply = writes.Count;
            throw new InvalidOperationException("Injected failure after replacing the CPU phase and bus data.");
        }
    }

    /// <summary>Seeds the original drive program and register values without moving the transaction callbacks.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c1541-processor-bus-rollback. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="ram">Original ram value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    private static void SeedRollbackRmwRegisters(IMemory ram, Mos6502 cpu)
    {

        ReadOnlySpan<byte> program = [0xee, 0x12, 0x07, 0xea];
        program.CopyTo(ram.Span[0x0200..]);
        ram.Span[Target] = 0x7f;
        cpu.PC = 0x0200;
        cpu.A = 0x91;
        cpu.X = 0x82;
        cpu.Y = 0x31;
        cpu.S = 0xfe;
        cpu.P = 0x24;
    }

    /// <summary>Observes the same remaining drive cycles and physical writes after rollback.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c1541-processor-bus-rollback. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="afterDummy">Original afterDummy value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="writes">Original writes value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="drive">Original drive value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ram">Original ram value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="saved">Original saved value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertResumedRmwWrites(bool afterDummy, List<MemoryWriteEvent> writes, IMachine drive, IMemory ram, Mos6502 cpu, CpuState saved)
    {
        var resumed = new List<WriteAt>();
        int remainingWrites = afterDummy ? 1 : 2;
        for (int cycle = 1; cycle <= remainingWrites; cycle++)
        {
            int before = writes.Count;
            drive.Clock.Step();
            foreach (var write in writes.Skip(before))
                resumed.Add(new WriteAt(cycle, write.Address, write.OldValue, write.NewValue));
        }
        AssertWrites(afterDummy, resumed.ToArray());
        Assert.Equal(0x80, ram.Span[Target]);
        Assert.Equal(saved.Executed + remainingWrites, cpu.ExecutedCycles);
    }

    /// <summary>Checks the original saved RMW phase and pre-transaction write observations.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c1541-processor-bus-rollback. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="phase">Original phase value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="afterDummy">Original afterDummy value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="writes">Original writes value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertSavedRmwBoundary(Mos6502 cpu, int phase, BasicBus bus, bool afterDummy, List<MemoryWriteEvent> writes)
    {

        Assert.Equal(0xee, cpu.DebugOpcode);
        Assert.Equal(phase, cpu.DebugCycle);
        Assert.Equal(0x7f, bus.Peek(0x8000));
        if (afterDummy)
            Assert.Equal(new MemoryWriteEvent(Target, 0x7f, 0x7f), Assert.Single(writes));
        else
            Assert.Empty(writes);
    }

    /// <summary>Checks the same capture and apply write counts before saved-state comparison.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c1541-processor-bus-rollback. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="writesBeforeApply">Original writesBeforeApply value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="writesAfterApply">Original writesAfterApply value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="writes">Original writes value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalApplyWriteCounts(int writesBeforeApply, int writesAfterApply, List<MemoryWriteEvent> writes)
    {
        Assert.Equal(0, writesBeforeApply);
        Assert.Equal(1, writesAfterApply);
        Assert.Equal(writesAfterApply, writes.Count);
    }
}
