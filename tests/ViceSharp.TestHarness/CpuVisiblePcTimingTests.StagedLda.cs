using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using BusCycleAccess = ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, FR-MOS6510-OP-BNE-REL-001 ac-fetch. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class CpuVisiblePcTimingTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-LDA-ABS-001 ac-fetch/ac-operand/ac-load/ac-flags/ac-successor.
    /// Use case: A taken BNE reaches a KERNAL-style LDA of the read-to-clear CIA ICR.
    /// Acceptance: The three fetches leave ICR intact, and GET_ABS reads it once on
    /// the next available clock. Reject early, dropped or repeated reads and bad register states.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Staged_Lda_after_taken_branch_rejects_incorrect_read_to_clear_mocks(bool hold)
    {
        var instructions = new Dictionary<ushort, byte>
        {
            [0x8000] = 0xD0, [0x8001] = 0x02, [0x8002] = 0xEA, [0x8004] = 0xAD,
            [0x8005] = 0x0D, [0x8006] = 0xDC, [0x8007] = 0xEA
        };
        byte icr = 2;
        byte accumulator = 0x31;
        byte status = 0xA5;
        long cycle = 6;
        var gates = new List<StagedLdaGate>();

        Read(0x8000, 0x8000);
        var offset = Read(0x8001, 0x8000);
        Read(0x8002, 0x8002, BusCycleAccess.DummyRead);
        var target = (ushort)(0x8002 + (sbyte)offset);
        Read(target, target);
        var low = Read((ushort)(target + 1), target);
        var high = Read((ushort)(target + 2), target);
        if (hold)
            gates.Add(new(++cycle, null, 0, 0, target, accumulator, status, icr));
        Read((ushort)(low + (high << 8)), target);
        status &= 0x7D;
        Read((ushort)(target + 3), (ushort)(target + 3));

        AssertStagedLdaGates(hold, gates);
        var data = hold ? 7 : 6;
        Assert.ThrowsAny<XunitException>(() => AssertStagedLdaGates(hold, gates.Where((_, i) => i != data)));
        Assert.ThrowsAny<XunitException>(() => AssertStagedLdaGates(hold, gates.Append(gates[data])));
        Reject(5, gates[5] with { Address = 0xDC0D, Value = 0x02, Icr = 0 });
        Reject(5, gates[5] with { A = 2 });
        Reject(data, gates[data] with { A = 0x31 });
        Reject(data + 1, gates[data + 1] with { Pc = 0x8004 });
        Reject(data + 1, gates[data + 1] with { A = 0, P = 0x27 });

        byte Read(ushort address, ushort pc, BusCycleAccess access = BusCycleAccess.Read)
        {
            var value = address == 0xDC0D ? icr : instructions[address];
            if (address == 0xDC0D)
            {
                icr = 0;
                accumulator = value;
            }
            gates.Add(new(++cycle, access, address, value, pc, accumulator, status, icr));
            return value;
        }

        void Reject(int index, StagedLdaGate wrong)
        {
            var changed = gates.ToArray();
            changed[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertStagedLdaGates(hold, changed));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-LDA-ABS-001 ac-fetch/ac-operand/ac-load/ac-flags/ac-successor.
    /// Use case: Run the source-gated branch and LDA through the mapped CIA1 device.
    /// Acceptance: Match the mock-gated clock, physical access, ICR and CPU states
    /// on the MOS 6569 and MOS 8565, with the operand clock granted or held.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Staged_Lda_after_taken_branch_reads_CiaIcr_exactly_once(bool hold)
    {
        AssertStagedLdaGates(hold, CaptureStagedLdaGates(C64MachineProfiles.C64Pal, hold));
        AssertStagedLdaGates(hold, CaptureStagedLdaGates(C64MachineProfiles.C64CPal, hold));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Step the real CPU and CIA clock and cross-check each classified access
    /// with the transfer seen physically on the shared bus.
    /// </summary>
    private static List<StagedLdaGate> CaptureStagedLdaGates(C64MachineProfile profile, bool hold)
    {
        var bus = ArchitectureBuilder.CreateMachineBus(profile.SystemCore);
        var irq = new InterruptLine(InterruptType.Irq);
        var cia = new Mos6526(bus, irq) { BaseAddress = 0xDC00 };
        var vic = profile.VicII == C64VicIIModel.Mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var pla = new Mos906114(bus) { InputPullUp = 0x17 };
        var memory = new C64MemoryMap(vic, new Sid6581(bus), cia, null, pla, cia2Connected: false);
        bus.RegisterDevice(memory);
        byte[] program = [0xD0, 0x02, 0xEA, 0xEA, 0xAD, 0x0D, 0xDC, 0xEA];
        program.CopyTo(memory.Span[0x8000..]);
        cia.InjectSnapshotState(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, interruptFlags: 2, irqMask: 0);

        var physical = new List<C64CpuBusTransfer>();
        var claimed = new List<Mos6502.BusCycleTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add)) { PC = 0x8000, A = 0x31, P = 0xA5 };
        var clock = new SystemClock(profile.NominalClockHz, cpu, irq);
        clock.AdoptElapsedCycles(6);
        clock.Register(vic);
        clock.Register(cia);
        if (hold)
            clock.Register(new StagedLdaHold(clock));
        clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, claimed.Add));

        var gates = new List<StagedLdaGate>();
        var lastCycle = hold ? 15 : 14;
        while (clock.TotalCycles < lastCycle)
        {
            claimed.Clear();
            physical.Clear();
            clock.Step();
            if (claimed.Count == 0)
            {
                Assert.Empty(physical);
                gates.Add(new(clock.TotalCycles, null, 0, 0, cpu.PC, cpu.A, cpu.P, cia.Peek(0xDC0D)));
                continue;
            }

            var transfer = Assert.Single(claimed);
            Assert.Equal(new C64CpuBusTransfer(false, transfer.Address, transfer.Data), Assert.Single(physical));
            gates.Add(new(clock.TotalCycles, transfer.Access, transfer.Address, transfer.Data,
                cpu.PC, cpu.A, cpu.P, cia.Peek(0xDC0D)));
        }
        return gates;
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Hold the pending ICR read at clock thirteen.</summary>
    private sealed class StagedLdaHold(SystemClock clock) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x7273);
        public string Name => "ICR operand hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => clock.TotalCycles == 13;
        public bool IsCpuCycleStealMandatory => false;
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Record the physical transfer, closing CPU view and remaining CIA ICR flags.
    /// </summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct StagedLdaGate(long Clock, BusCycleAccess? Access, ushort Address, byte Value,
        ushort Pc, byte A, byte P, byte Icr);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-target and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Pin BNE, FETCH_OPCODE, GET_ABS and LD from 6510dtvcore.c at cc67418c.
    /// </summary>
    private static void AssertStagedLdaGates(bool hold, IEnumerable<StagedLdaGate> actual)
    {
        var expected = new List<StagedLdaGate>
        {
            new(7, BusCycleAccess.Read, 0x8000, 0xD0, 0x8000, 0x31, 0xA5, 2),
            new(8, BusCycleAccess.Read, 0x8001, 0x02, 0x8000, 0x31, 0xA5, 2),
            new(9, BusCycleAccess.DummyRead, 0x8002, 0xEA, 0x8002, 0x31, 0xA5, 2),
            new(10, BusCycleAccess.Read, 0x8004, 0xAD, 0x8004, 0x31, 0xA5, 2),
            new(11, BusCycleAccess.Read, 0x8005, 0x0D, 0x8004, 0x31, 0xA5, 2),
            new(12, BusCycleAccess.Read, 0x8006, 0xDC, 0x8004, 0x31, 0xA5, 2)
        };
        if (hold)
            expected.Add(new(13, null, 0, 0, 0x8004, 0x31, 0xA5, 2));
        var dataClock = hold ? 14 : 13;
        expected.Add(new(dataClock, BusCycleAccess.Read, 0xDC0D, 0x02, 0x8004, 0x02, 0xA5, 0));
        expected.Add(new(dataClock + 1, BusCycleAccess.Read, 0x8007, 0xEA, 0x8007, 0x02, 0x25, 0));
        Assert.Equal(expected, actual);
    }
}
