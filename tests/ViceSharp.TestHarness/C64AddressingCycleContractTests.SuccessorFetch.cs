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
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05.
    /// Exercise the next opcode boundary after sequential, wrapping, store,
    /// indirect jump, and conditional branch completion with both fetch paths.
    /// </summary>
    public static TheoryData<string, bool, bool, int> SuccessorFetchCases
    {
        get
        {
            var data = new TheoryData<string, bool, bool, int>();
            foreach (var path in new[] { "implied", "wrap", "immediate", "store", "jump",
                "branch-not-taken", "branch-same-page", "branch-cross-page" })
            foreach (var packedBefore in new[] { false, true })
            foreach (var packedAfter in new[] { false, true })
            {
                // The wrapping case uses the mapped path at the end of the address space.
                if (global::System.String.Equals(path, "wrap", global::System.StringComparison.Ordinal) && (packedBefore || packedAfter))
                    continue;
                for (var holds = 0; holds <= 2; holds++)
                    data.Add(path, packedBefore, packedAfter, holds);
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, FR-MOS6510-OP-BNE-REL-001
    /// ac-hold/ac-delay.
    /// Use case: Script a successor boundary with or without a BA hold.
    /// Acceptance: Select exactly one fetch path and reject an early capture,
    /// missing read, wrong byte, misplaced transfer, or premature marker update.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-05.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="packedBefore">Whether the unchanged case uses a packed entry fetch.</param>
    /// <param name="packedAfter">Whether the unchanged case uses a packed successor fetch.</param>
    /// <param name="holds">Unchanged number of consecutive denied successor clocks.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(SuccessorFetchCases))]
    public void SuccessorFetch_source_assertions_reject_wrong_mocks(string path,
        bool packedBefore, bool packedAfter, int holds)
    {
        var fixture = SuccessorFixture(path);
        var expected = ExpectedSuccessor(fixture, packedAfter, holds);
        var rom = SuccessorMemory(fixture, holds);
        var priorByte = packedBefore ? (byte)ReadSuccessorPacket(rom, fixture.Start.Pc) : rom.Peek(fixture.Start.Pc);
        var mock = new List<SuccessorGate>();
        for (var elapsed = 0; elapsed <= holds; elapsed++)
        {
            var clock = fixture.FirstAttempt + elapsed;
            if (elapsed < holds)
            {
                mock.Add(new(clock, null, null, fixture.End, priorByte, fixture.DelaysInterrupt));
                rom.Write(fixture.End.Pc, 0xEA);
                continue;
            }
            var opcode = rom.Peek(fixture.End.Pc);
            if (packedAfter)
                mock.Add(new(clock, null, (fixture.End.Pc, ReadSuccessorPacket(rom, fixture.End.Pc)), fixture.End, opcode, false));
            else
                mock.Add(new(clock, new(Read, fixture.End.Pc, opcode), null, fixture.End, opcode, false));
        }
        AssertSuccessor(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, mock.Skip(1)));
        SuccessorFetchRejectCorruption(expected, mock, fixture, packedAfter, priorByte, holds);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, FR-MOS6510-OP-BNE-REL-001
    /// ac-hold/ac-delay.
    /// Use case: Observe the successor on the real shared bus and clock.
    /// Acceptance: Verify the committed state, held clocks, and one fetch
    /// of the live successor byte after BA grants the bus.
    /// </summary>
    [Theory]
    [MemberData(nameof(SuccessorFetchCases))]
    public void SuccessorFetch_clocked_sequences_match_source(string path,
        bool packedBefore, bool packedAfter, int holds)
    {
        var fixture = SuccessorFixture(path);
        var expected = ExpectedSuccessor(fixture, packedAfter, holds);
        var ram = SuccessorMemory(fixture, holds);
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        (ushort Address, uint Value)? captured = null;
        bus.ConnectPackedInstructionReader(ram,
            address => (packedBefore && address == fixture.Start.Pc) || (packedAfter && address == fixture.End.Pc),
            address =>
            {
                Assert.Null(captured);
                var packet = ReadSuccessorPacket(ram, address);
                captured = (address, packet);
                return packet;
            });
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var start = fixture.Start;
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (holds != 0)
            clock.Register(new SuccessorHold(clock, fixture.FirstAttempt, holds));
        var staged = new Mos6502.CycleExecution(cpu, typed.Add);
        clock.RegisterStagedCpu(staged);

        List<SuccessorGate> actual = [];
        while (clock.TotalCycles < fixture.FirstAttempt + holds)
        {
            typed.Clear();
            physical.Clear();
            captured = null;
            clock.Step();
            if (clock.TotalCycles < fixture.FirstAttempt)
                continue;
            Mos6502.BusCycleTransfer? transfer = null;
            if (typed.Count > 0)
            {
                transfer = Assert.Single(typed);
                Assert.Equal(new C64CpuBusTransfer(false, transfer.Value.Address, transfer.Value.Data), Assert.Single(physical));
            }
            else
                Assert.Empty(physical);
            actual.Add(new(clock.TotalCycles, transfer, captured,
                new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P), staged.LastOpcode, staged.IrqBoundaryFlags.Delays));
            if (clock.TotalCycles == fixture.FirstAttempt && holds != 0)
                ram.Write(fixture.End.Pc, 0xEA);
        }
        AssertSuccessor(expected, actual);
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Keep clock, fetch path, sampled byte and committed state together.</summary>
    private sealed record SuccessorGate(long Clock, Mos6502.BusCycleTransfer? MappedRead,
        (ushort Address, uint Value)? Packed, Registers Cpu, byte LastOpcode, bool DelaysInterrupt);

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Describe a pinned source path ending at an opcode boundary.</summary>
    private sealed record SuccessorCase(Registers Start, byte Opcode, ushort Operand,
        Registers End, long FirstAttempt, bool DelaysInterrupt);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Pin the first next-opcode slot
    /// from 6510dtvcore.c DEY, LD, ST, JMP_IND, and BRANCH.
    /// </summary>
    private static SuccessorCase SuccessorFixture(string path)
    {
        var start = new Registers(0x8000, 0x45, 0x03, 0x02, 0xF8, 0x24);
        return path switch
        {
            "implied" => new(start, 0x88, 0, start with { Pc = 0x8001, Y = 1 }, 9, false),
            "wrap" => new(start with { Pc = 0xFFFF }, 0x88, 0, start with { Pc = 0, Y = 1 }, 9, false),
            "immediate" => new(start, 0xA9, 0x0081, start with { Pc = 0x8002, A = 0x81, P = 0xA4 }, 9, false),
            "store" => new(start, 0x8D, 0x902A, start with { Pc = 0x8003 }, 11, false),
            "jump" => new(start, 0x6C, 0x23FF, start with { Pc = 0x9142 }, 12, false),
            "branch-not-taken" => new(start with { P = 0x26 }, 0xD0, 0x0002,
                start with { Pc = 0x8002, P = 0x26 }, 9, false),
            "branch-same-page" => new(start, 0xD0, 0x0002, start with { Pc = 0x8004 }, 10, true),
            "branch-cross-page" => new(start with { Pc = 0x80FD }, 0xD0, 0x0002,
                start with { Pc = 0x8101 }, 11, false),
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Load independent memory bytes for both fetch providers.</summary>
    private static SimpleRam SuccessorMemory(SuccessorCase fixture, int holds)
    {
        var ram = new SimpleRam();
        ram.Write(fixture.Start.Pc, fixture.Opcode);
        ram.Write(unchecked((ushort)(fixture.Start.Pc + 1)), (byte)fixture.Operand);
        ram.Write(unchecked((ushort)(fixture.Start.Pc + 2)), (byte)(fixture.Operand >> 8));
        ram.Write(0x23FF, 0x42);
        ram.Write(0x2300, 0x91);
        ram.Write(fixture.End.Pc, holds == 0 ? (byte)0xEA : (byte)0xE8);
        ram.Write(unchecked((ushort)(fixture.End.Pc + 1)), 0xA9);
        ram.Write(unchecked((ushort)(fixture.End.Pc + 2)), 0x73);
        return ram;
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Record one direct capture without using mapped reads.</summary>
    private static uint ReadSuccessorPacket(SimpleRam ram, ushort pc) =>
        (uint)(ram.Peek(pc) | (ram.Peek(unchecked((ushort)(pc + 1))) << 8) |
            (ram.Peek(unchecked((ushort)(pc + 2))) << 16));

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Pin one mapped read or one direct capture after the holds.</summary>
    private static SuccessorGate[] ExpectedSuccessor(SuccessorCase fixture, bool packed, int holds)
    {
        var held = new SuccessorGate(fixture.FirstAttempt, null, null, fixture.End, fixture.Opcode, fixture.DelaysInterrupt);
        var grant = new SuccessorGate(fixture.FirstAttempt + holds, packed ? null : new(Read, fixture.End.Pc, 0xEA),
            packed ? ((ushort, uint)?)(fixture.End.Pc, 0x73A9EAu) : null, fixture.End, 0xEA, false);
        return holds switch
        {
            0 => [grant],
            1 => [held, grant],
            2 => [held, held with { Clock = held.Clock + 1 }, grant],
            _ => throw new ArgumentOutOfRangeException(nameof(holds))
        };
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Use identical full-sequence assertions for both providers.</summary>
    private static void AssertSuccessor(IEnumerable<SuccessorGate> expected, IEnumerable<SuccessorGate> actual) =>
        Assert.Equal(expected, actual);

    /// <summary>2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold. Assert BA for consecutive successor clocks.</summary>
    private sealed class SuccessorHold(SystemClock clock, long first, int count) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x7275);
        public string Name => "Successor fetch hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => clock.TotalCycles >= first && clock.TotalCycles < first + count;
        public bool IsCpuCycleStealMandatory => false;
        public void Tick() { }
        public void Reset() { }
    }
    /// <summary>
    /// Reject the same misplaced successor grant, fetch data, markers and held-clock corruptions.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-05.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="fixture">Original selected source fixture.</param>
    /// <param name="packedAfter">Whether the unchanged case uses a packed successor fetch.</param>
    /// <param name="priorByte">Opcode marker sampled before the successor boundary.</param>
    /// <param name="holds">Unchanged number of consecutive denied successor clocks.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void SuccessorFetchRejectCorruption(SuccessorGate[] expected, List<SuccessorGate> mock,
        SuccessorCase fixture, bool packedAfter, byte priorByte, int holds)
    {
        var wrong = mock.ToArray();
        var grant = wrong[^1];
        wrong[^1] = grant with { Clock = grant.Clock + 1 };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with { Cpu = fixture.Start };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with { MappedRead = null, Packed = null };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with
        {
            MappedRead = new(Read, fixture.End.Pc, 0xEA),
            Packed = (fixture.End.Pc, 0x73A9EA)
        };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        var wrongPc = unchecked((ushort)(fixture.End.Pc + 1));
        wrong[^1] = packedAfter ? grant with { Packed = (wrongPc, 0x73A9EA) }
            : grant with { MappedRead = new(Read, wrongPc, 0xEA) };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with { MappedRead = new(Read, fixture.End.Pc, 0xE8), Packed = null };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with { MappedRead = null, Packed = (fixture.End.Pc, 0x73A9E8) };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        wrong[^1] = grant with { LastOpcode = priorByte, DelaysInterrupt = fixture.DelaysInterrupt };
        Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        if (holds != 0)
        {
            wrong[^1] = grant;
            wrong[0] = wrong[0] with { MappedRead = grant.MappedRead, Packed = grant.Packed };
            Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
            wrong[0] = mock[0] with { DelaysInterrupt = !fixture.DelaysInterrupt };
            Assert.ThrowsAny<XunitException>(() => AssertSuccessor(expected, wrong));
        }
    }

}
