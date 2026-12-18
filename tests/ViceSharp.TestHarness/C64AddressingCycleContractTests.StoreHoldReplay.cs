using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold and FR-SNP-003.
    /// Use case: Resume a store during a pair of denied first address reads.
    /// Acceptance: Preserve the pre-read PC commit without duplicating it,
    /// then see each source-derived read and the final write exactly once.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-STA-INDX-001 ac-pc.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="packed">Whether the unchanged case uses packed instruction fetches.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [InlineData(0x81, "indx", false)]
    [InlineData(0x81, "indx", true)]
    [InlineData(0x9D, "absx", false)]
    [InlineData(0x9D, "absx", true)]
    public void StoreHoldReplay_advanced_pc_survives_another_hold_and_grant(byte opcode, string path, bool packed)
    {
        var (initial, pinned) = StoreOracle(opcode, path, "A");
        var firstBody = global::System.String.Equals(path, "indx", global::System.StringComparison.Ordinal) ? 2 : 3;
        var firstHold = pinned[firstBody].Clock;
        var nextPc = pinned[^1].Cpu.Pc;
        var fixture = Create(initial, 6);
        while (fixture.Clock.TotalCycles < firstHold - 1)
            fixture.Clock.Step();
        fixture.Typed.Clear();
        fixture.Physical.Clear();
        fixture.Clock.Step();
        Assert.Empty(fixture.Typed);
        Assert.Empty(fixture.Physical);
        Assert.Equal(nextPc, fixture.Cpu.PC);

        var registers = initial with { Pc = fixture.Cpu.PC };
        var image = fixture.Execution.CaptureReplayState();
        var restored = Create(registers, fixture.Clock.TotalCycles);
        restored.Execution.RestoreReplayState(image);
        restored.Clock.Step();
        Assert.Empty(restored.Typed);
        Assert.Empty(restored.Physical);
        Assert.Equal(nextPc, restored.Cpu.PC);

        StoreHoldReplayCheckGrantedBody(pinned, firstBody, restored);
        (Mos6502 Cpu, Mos6502.CycleExecution Execution, SystemClock Clock, SimpleRam Ram,
            List<Mos6502.BusCycleTransfer> Typed, List<C64CpuBusTransfer> Physical) Create(Registers state, long elapsed)
        {
            var bus = ArchitectureBuilder.CreateMachineBus(null);
            var ram = PrepareReadCompletionRam(pinned);
            bus.RegisterDevice(ram);
            if (packed)
                bus.ConnectPackedInstructionReader(ram, address => address == initial.Pc,
                    address => ReadSuccessorPacket(ram, address));
            var physical = new List<C64CpuBusTransfer>();
            var typed = new List<Mos6502.BusCycleTransfer>();
            var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
            {
                PC = state.Pc, A = state.A, X = state.X, Y = state.Y, S = state.S, P = state.P
            };
            var execution = new Mos6502.CycleExecution(cpu, typed.Add);
            var clock = new SystemClock();
            clock.AdoptElapsedCycles(elapsed);
            clock.Register(new SuccessorHold(clock, firstHold, 2));
            clock.RegisterStagedCpu(execution);
            return (cpu, execution, clock, ram, typed, physical);
        }
    }
    /// <summary>
    /// Check the same resumed store grants, physical transfers, registers and final RAM byte.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-STA-INDX-001 ac-pc.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="pinned">Unchanged pinned source gates.</param>
    /// <param name="firstBody">Unchanged index of the first store body gate.</param>
    /// <param name="restored">The original restored fixture tuple, containing the same object and list references.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void StoreHoldReplayCheckGrantedBody(Gate[] pinned, int firstBody,
        (Mos6502 Cpu, Mos6502.CycleExecution Execution, SystemClock Clock, SimpleRam Ram,
            List<Mos6502.BusCycleTransfer> Typed, List<C64CpuBusTransfer> Physical) restored)
    {
        foreach (var row in pinned[firstBody..^1])
        {
            restored.Clock.Step();
            Assert.Equal(row.Clock + 2, restored.Clock.TotalCycles);
            Assert.Equal(row.Transfer, Assert.Single(restored.Typed));
            Assert.Equal(new C64CpuBusTransfer(row.Transfer.Access == Write,
                row.Transfer.Address, row.Transfer.Data), Assert.Single(restored.Physical));
            Assert.Equal(row.Cpu, new Registers(restored.Cpu.PC, restored.Cpu.A, restored.Cpu.X,
                restored.Cpu.Y, restored.Cpu.S, restored.Cpu.P));
            restored.Typed.Clear();
            restored.Physical.Clear();
        }
        Assert.Equal(pinned[^2].Transfer.Data, restored.Ram.Peek(pinned[^2].Transfer.Address));
    }

}
