using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TEST-VICE-001 ac-04.
    /// Enumerate the fixed widths in pinned 6510dtvcore.c fetch_tab, with
    /// bit zero corresponding to the first opcode in each row.
    /// </summary>
    public static TheoryData<byte, int, ushort, int> MappedSourceFetchCases
    {
        get
        {
            var cases = new TheoryData<byte, int, ushort, int>();
            for (var opcode = 0; opcode < 256; opcode++)
            {
                var width = PinnedFetchWidth(opcode);
                cases.Add((byte)opcode, width, 0x80FE, 0);
                cases.Add((byte)opcode, width, 0xFFFF, 0);
                for (var slot = 1; slot <= width; slot++)
                    cases.Add((byte)opcode, width, 0xFFFF, slot);
            }
            return cases;
        }
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Decode the source fixture for either fetch mode.</summary>
    private static int PinnedFetchWidth(int opcode)
    {
        ReadOnlySpan<ushort> thirdReadByRow =
        [
            0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00,
            0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00
        ];
        return 2 + ((thirdReadByRow[opcode >> 4] >> (opcode & 15)) & 1);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TEST-VICE-001 ac-04.
    /// Use case: Bind every mapped fetch fixture to the clocked CPU and shared bus.
    /// Acceptance: Match transfer address, kind, data, clock, register state
    /// and fetch readiness without reading or committing on a held clock.
    /// </summary>
    [Theory]
    [MemberData(nameof(MappedSourceFetchCases))]
    public void MappedFetch_clocked_sequences_match_source(byte opcode, int width, ushort pc, int holdSlot)
    {
        var start = Start with { Pc = pc };
        var ram = new SimpleRam();
        ram.Write(pc, opcode);
        ram.Write(unchecked((ushort)(pc + 1)), 0x31);
        ram.Write(unchecked((ushort)(pc + 2)), 0xD2);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);

        var physical = new List<C64CpuBusTransfer>();
        var claimed = new List<Mos6502.BusCycleTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (holdSlot != 0)
            clock.Register(new MappedFetchHold(clock, 6 + holdSlot));
        var execution = new Mos6502.CycleExecution(cpu, claimed.Add);
        clock.RegisterStagedCpu(execution);
        var observed = new List<MappedFetchGate>();
        var expected = MappedFetchOracle(opcode, width, start, holdSlot);
        for (var i = 0; i < expected.Count; i++)
        {
            claimed.Clear();
            physical.Clear();
            clock.Step();
            var ready = execution.CaptureReplayState().Fetch.Ready;
            var registers = new Registers(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            Mos6502.BusCycleTransfer? transfer = null;
            if (claimed.Count == 0)
                Assert.Empty(physical);
            else
            {
                transfer = Assert.Single(claimed);
                Assert.Equal(new C64CpuBusTransfer(false, transfer.Value.Address, transfer.Value.Data), Assert.Single(physical));
            }
            observed.Add(new(clock.TotalCycles, transfer, registers, ready));

            if (holdSlot > 1 && clock.TotalCycles == 6 + holdSlot)
            {
                var heldAddress = unchecked((ushort)(pc + holdSlot - 1));
                ram.Write(heldAddress, (byte)(ram.Read(heldAddress) ^ 0xFF));
            }
        }
        Assert.Equal(expected, observed);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Assert the normal BA hold on one fetch clock.
    /// </summary>
    private sealed class MappedFetchHold(SystemClock clock, long holdClock) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x7274);
        public string Name => "Mapped fetch hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => clock.TotalCycles == holdClock;
        public bool IsCpuCycleStealMandatory => false;
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-ISA-001 ac-01/ac-02.
    /// Use case: The mapped x64sc FETCH_OPCODE macro fetches at a page edge or
    /// a 16-bit wrap, with zero or one BA hold.
    /// Acceptance: The source oracle rejects a missing or extra slot, the wrong
    /// byte, a transfer in the held slot, or a premature register change or commit.
    /// </summary>
    [Theory]
    [MemberData(nameof(MappedSourceFetchCases))]
    public void MappedFetch_source_assertions_reject_wrong_mocks(byte opcode, int width, ushort pc, int holdSlot)
    {
        var start = Start with { Pc = pc };
        var memory = new Dictionary<ushort, byte>
        {
            [pc] = opcode, [unchecked((ushort)(pc + 1))] = 0x31, [unchecked((ushort)(pc + 2))] = 0xD2
        };
        var observed = new List<MappedFetchGate>();
        long clock = 6;
        var next = pc;
        for (var slot = 1; slot <= width; slot++)
        {
            if (slot == holdSlot)
            {
                observed.Add(new(++clock, null, start, false));
                if (slot > 1)
                    memory[next] ^= 0xFF;
            }
            byte value = memory[next];
            observed.Add(new(++clock, new(Read, next, value), start, slot == width));
            next = unchecked((ushort)(next + 1));
        }

        var expected = MappedFetchOracle(opcode, width, start, holdSlot);
        Assert.Equal(expected, observed);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, observed.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, observed.Append(observed[^1])));
        var wrong = observed.ToArray();
        wrong[^1] = wrong[^1] with { Ready = false };
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        wrong[^1] = observed[^1] with { Cpu = start with { Pc = unchecked((ushort)(pc + 1)) } };
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        var final = observed[^1].Transfer!.Value;
        wrong[^1] = observed[^1] with { Transfer = final with { Data = (byte)(final.Data ^ 1) } };
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        if (holdSlot > 0)
        {
            wrong[^1] = observed[^1];
            wrong[holdSlot - 1] = observed[holdSlot - 1] with { Transfer = observed[holdSlot].Transfer };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. A fetch gate records physical activity
    /// or an empty held cycle, and readiness before any instruction body runs.
    /// </summary>
    private sealed record MappedFetchGate(long Clock, Mos6502.BusCycleTransfer? Transfer, Registers Cpu, bool Ready);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Construct the pinned mapped LOAD
    /// gate list from the source fixture, including the wrapped zero-page lane.
    /// </summary>
    private static IReadOnlyList<MappedFetchGate> MappedFetchOracle(byte opcode, int width, Registers start, int holdSlot)
    {
        var gates = new List<MappedFetchGate>
        {
            new(holdSlot == 1 ? 8 : 7, new(Read, start.Pc, opcode), start, false),
            new(holdSlot is 1 or 2 ? 9 : 8, new(Read, unchecked((ushort)(start.Pc + 1)),
                holdSlot == 2 ? (byte)0xCE : (byte)0x31), start, width == 2)
        };
        if (width == 3)
            gates.Add(new(holdSlot == 0 ? 9 : 10, new(Read, unchecked((ushort)(start.Pc + 2)),
                holdSlot == 3 ? (byte)0x2D : (byte)0xD2), start, true));
        if (holdSlot > 0)
            gates.Insert(holdSlot - 1, new(6 + holdSlot, null, start, false));
        return gates;
    }
}
