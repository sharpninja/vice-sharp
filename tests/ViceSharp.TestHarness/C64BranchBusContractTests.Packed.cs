using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64BranchBusContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay/ac-successor
    /// and all seven branch siblings. Select either direct fetch boundary
    /// only when a complete native read fits in the address space.
    /// </summary>
    public static TheoryData<byte, byte, string, int, bool, bool, bool> PackedBranchCases
    {
        get
        {
            var cases = new TheoryData<byte, byte, string, int, bool, bool, bool>();
            foreach (var row in BranchSourceCases)
            {
                var (opcode, p, path, holdAt, mandatory) = row.Data;
                var fixture = BranchSourceFixture(opcode, p, path);
                if (fixture.Transfers[0].Address <= 0xFFFC)
                    cases.Add(opcode, p, path, holdAt, mandatory, true, false);
                if (fixture.Successor <= 0xFFFC)
                    cases.Add(opcode, p, path, holdAt, mandatory, false, true);
                if (fixture.Transfers[0].Address <= 0xFFFC && fixture.Successor <= 0xFFFC)
                    cases.Add(opcode, p, path, holdAt, mandatory, true, true);
            }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay/ac-successor.
    /// Use case: Script a branch and either packed fetch boundary against pinned VICE.
    /// Acceptance: Reject early capture, missing slots, wrong flags or PC, and an
    /// incorrect retained interrupt-delay marker on a denied successor.
    /// </summary>
    [Theory]
    [MemberData(nameof(PackedBranchCases))]
    public void BranchPacked_source_assertions_reject_wrong_mocks(byte opcode, byte status, string path,
        int holdAt, bool mandatory, bool packedFirst, bool packedNext)
    {
        Assert.True(!mandatory || holdAt != 0);
        var fixture = BranchSourceFixture(opcode, status, path);
        var memory = BranchFixtureRam(fixture);
        var expected = PackedBranchOracle(fixture, holdAt, packedFirst, packedNext, memory);
        var source = ModelBranchGates(opcode, status, path, BranchFixtureBus(fixture), holdAt);
        var mock = new List<PackedBranchGate>();
        var next = 0;
        foreach (var gate in source)
        {
            if (gate.Transfer is null)
            {
                mock.Add(new(gate, null));
                continue;
            }
            var transfer = gate.Transfer;
            var successor = next++ == fixture.Transfers.Length;
            var usePacket = successor ? packedNext : packedFirst && next <= 2;
            if (!usePacket)
            {
                mock.Add(new(gate, null));
                continue;
            }
            (ushort, uint)? packet = successor || next == 1
                ? (transfer.Address, ReadBranchPacket(memory, transfer.Address)) : null;
            mock.Add(new(gate with { Transfer = null }, packet));
        }
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock.Skip(1)));
        var wrong = mock.ToArray();
        for (var i = 0; i < wrong.Length; i++)
        {
            var row = mock[i];
            wrong[i] = row with { Gate = row.Gate with { DelaysInterrupt = !row.Gate.DelaysInterrupt } };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (row.Packet is { } packet)
            {
                wrong[i] = row with { Packet = (packet.Address, packet.Bytes ^ 1) };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
                wrong[i] = row with { Gate = row.Gate with { Transfer = new(row.Gate.Clock, Mos6502.BusCycleAccess.Read, packet.Address, (byte)packet.Bytes) } };
            }
            else
                wrong[i] = row with { Packet = (row.Gate.Pc, 0xFBA5EA) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay/ac-successor.
    /// Use case: Bind the selected source cases to the shared bus and actual CPU clock.
    /// Acceptance: Match physical branch reads, granted direct captures, closing state,
    /// and the prior same-page interrupt-delay marker while the successor waits.
    /// </summary>
    [Theory]
    [MemberData(nameof(PackedBranchCases))]
    public void BranchPacked_clocked_sequences_match_source(byte opcode, byte status, string path,
        int holdAt, bool mandatory, bool packedFirst, bool packedNext)
    {
        var fixture = BranchSourceFixture(opcode, status, path);
        var ram = BranchFixtureRam(fixture);
        var expected = PackedBranchOracle(fixture, holdAt, packedFirst, packedNext, ram);
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        (ushort Address, uint Bytes)? capture = null;
        bus.ConnectPackedInstructionReader(ram,
            address => packedFirst && address == fixture.Transfers[0].Address || packedNext && address == fixture.Successor,
            address =>
            {
                Assert.Null(capture);
                var bytes = ReadBranchPacket(ram, address);
                capture = (address, bytes);
                return bytes;
            });
        List<Mos6502.BusCycleTransfer> typed = [];
        List<C64CpuBusTransfer> physical = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = fixture.Transfers[0].Address, P = status, A = fixture.A, X = fixture.X, Y = fixture.Y, S = fixture.S
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(5);
        clock.Register(new BranchReadHold(clock, holdAt, mandatory));
        clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, typed.Add));
        List<PackedBranchGate> actual = [];
        foreach (var _ in expected)
        {
            physical.Clear();
            typed.Clear();
            capture = null;
            clock.Step();
            BranchTransfer? transfer = null;
            if (typed.Count != 0)
            {
                var access = Assert.Single(typed);
                Assert.Equal(new C64CpuBusTransfer(false, access.Address, access.Data), Assert.Single(physical));
                transfer = new(clock.TotalCycles, access.Access, access.Address, access.Data);
            }
            else
                Assert.Empty(physical);
            actual.Add(new(new(clock.TotalCycles, transfer, cpu.PC, cpu.P, cpu.A, cpu.X, cpu.Y, cpu.S,
                cpu.LastOpcodeDelaysInterrupt), capture));
        }
        Assert.Equal(expected, actual);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-fetch. Keep packed capture separate from physical mapped access.</summary>
    private sealed record PackedBranchGate(BranchGate Gate, (ushort Address, uint Bytes)? Packet);

    /// <summary>2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-fetch. Read the direct three-byte source packet from its prepared backing.</summary>
    private static uint ReadBranchPacket(SimpleRam ram, ushort pc) =>
        (uint)(ram.Peek(pc) | ram.Peek((ushort)(pc + 1)) << 8 | ram.Peek((ushort)(pc + 2)) << 16);

    /// <summary>2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay. Project fixed source clocks through PACKED FETCH_OPCODE.</summary>
    private static PackedBranchGate[] PackedBranchOracle(BranchRun fixture, int holdAt, bool packedFirst, bool packedNext,
        SimpleRam memory)
    {
        var pinned = ExpectedBranchGates(fixture, holdAt);
        var result = pinned.Select(gate => new PackedBranchGate(gate, null)).ToArray();
        if (packedFirst)
        {
            var first = holdAt == 6 ? 1 : 0;
            var second = holdAt is 6 or 7 ? 2 : 1;
            var pc = fixture.Transfers[0].Address;
            result[first] = new(pinned[first] with { Transfer = null }, (pc, ReadBranchPacket(memory, pc)));
            result[second] = new(pinned[second] with { Transfer = null }, null);
        }
        if (packedNext)
            result[^1] = new(pinned[^1] with { Transfer = null }, (fixture.Successor, ReadBranchPacket(memory, fixture.Successor)));
        return result;
    }
}
