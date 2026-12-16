using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>Retains the existing C64BranchBusContractTests contract declaration and behavior.</summary>
/// <remarks>2026-12-12: FR-MOS6510-OP-BCC-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BCS-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BEQ-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BMI-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BNE-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BPL-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BVC-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); FR-MOS6510-OP-BVS-REL-001 (ac-fetch, ac-target, ac-page, ac-delay, ac-hold, ac-successor); TEST-MOS6510-OP-BCC-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BCS-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BEQ-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BMI-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BNE-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BPL-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BVC-REL-001 (ac-mock-controls, ac-bound-source-cases); TEST-MOS6510-OP-BVS-REL-001 (ac-mock-controls, ac-bound-source-cases); TR-CYCLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed partial class C64BranchBusContractTests
{
    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Include every branch condition,
    /// short and long signed offsets, and one conditional hold at every read.
    /// FR-MOS6510-OP-BPL-REL-001 and TEST-MOS6510-OP-BPL-REL-001.
    /// FR-MOS6510-OP-BMI-REL-001 and TEST-MOS6510-OP-BMI-REL-001.
    /// FR-MOS6510-OP-BVC-REL-001 and TEST-MOS6510-OP-BVC-REL-001.
    /// FR-MOS6510-OP-BVS-REL-001 and TEST-MOS6510-OP-BVS-REL-001.
    /// FR-MOS6510-OP-BCC-REL-001 and TEST-MOS6510-OP-BCC-REL-001.
    /// FR-MOS6510-OP-BCS-REL-001 and TEST-MOS6510-OP-BCS-REL-001.
    /// FR-MOS6510-OP-BNE-REL-001 and TEST-MOS6510-OP-BNE-REL-001.
    /// FR-MOS6510-OP-BEQ-REL-001 and TEST-MOS6510-OP-BEQ-REL-001.
    /// </summary>
    public static TheoryData<byte, byte, string, int, bool> BranchSourceCases
    {
        get
        {
            var cases = new TheoryData<byte, byte, string, int, bool>();
            foreach (var row in BranchCases)
            {
                var (opcode, status, path) = row.Data;
                Add(opcode, status, path);
                if (string.Equals(path, "not-taken", global::System.StringComparison.Ordinal))
                    Add(opcode, status, "untaken-wrap");
                if (string.Equals(path, "same-page", global::System.StringComparison.Ordinal))
                {
                    Add(opcode, status, "fetch-wrap");
                    Add(opcode, status, "same-min");
                    Add(opcode, status, "same-max");
                    Add(opcode, status, "forward-wrap");
                    Add(opcode, status, "backward-wrap");
                }
            }
            return cases;

            void Add(byte opcode, byte status, string path)
            {
                var fixture = BranchSourceFixture(opcode, status, path);
                cases.Add(opcode, status, path, 0, false);
                for (var clock = 6; clock <= fixture.SuccessorClock; clock++)
                    cases.Add(opcode, status, path, clock, false);
                cases.Add(opcode, status, path, (int)fixture.SuccessorClock, true);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BPL-REL-001 ac-fetch/ac-hold/ac-delay.
    /// Compare one closing clock, including PC, unchanged data registers
    /// and the extra interrupt-delay flag when the successor read is held.
    /// </summary>
    private sealed record BranchGate(long Clock, BranchTransfer? Transfer, ushort Pc,
        byte Status, byte A, byte X, byte Y, byte S, bool DelaysInterrupt);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-MOS6510-OP-BNE-REL-001 ac-mock-controls.
    /// Use case: Verify branch leaves and bus holds with a source-based double.
    /// Acceptance: Reject incorrect bus order, held reads, PC timing and interrupt-delay markers.
    /// </summary>
    [Theory]
    [MemberData(nameof(BranchSourceCases))]
    public void Branch_source_assertions_reject_incorrect_mocks(byte opcode, byte status,
        string path, int holdAt, bool mandatory)
    {
        Assert.True(!mandatory || holdAt != 0);
        var fixture = BranchSourceFixture(opcode, status, path);
        var expected = ExpectedBranchGates(fixture, holdAt);
        var mock = ModelBranchGates(opcode, status, path, BranchFixtureBus(fixture), holdAt);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var gate = mock[i];
            var wrong = mock.ToArray();
            wrong[i] = gate with { Clock = gate.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = gate with { Pc = (ushort)(gate.Pc ^ 0x100) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = gate with { Status = (byte)(gate.Status ^ 1) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = gate with { DelaysInterrupt = !gate.DelaysInterrupt };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (gate.Transfer is { } transfer)
            {
                wrong[i] = gate with { Transfer = transfer with { Address = (ushort)(transfer.Address ^ 0x100) } };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
                wrong[i] = gate with { Transfer = transfer with { Access = transfer.Access == Read ? DummyRead : Read } };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
                wrong[i] = gate with { Transfer = transfer with { Data = (byte)(transfer.Data ^ 1) } };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
                wrong[i] = gate with { Transfer = null };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
            else
            {
                wrong[i] = gate with { Transfer = new(gate.Clock, Read, gate.Pc, 0xEA) };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-MOS6510-OP-BNE-REL-001 ac-bound-source-cases.
    /// Use case: Run the same branch and bus-hold cases through the real clock.
    /// Acceptance: Match all source-derived gates, including the physical bus, PC and branch delay.
    /// </summary>
    [Theory]
    [MemberData(nameof(BranchSourceCases))]
    public void Branch_source_gates_match_clocked_cpu(byte opcode, byte status, string path, int holdAt, bool mandatory)
    {
        var fixture = BranchSourceFixture(opcode, status, path);
        var expected = ExpectedBranchGates(fixture, holdAt);
        List<Mos6502.BusCycleTransfer> reported = [];
        List<C64CpuBusTransfer> physical = [];
        var cpu = new Mos6502(new C64CpuBusCapture(BranchFixtureBus(fixture), physical.Add))
        {
            PC = fixture.Transfers[0].Address, P = status, A = 0x45, X = 3, Y = 5, S = 0xF8
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(5);
        clock.Register(new BranchReadHold(clock, holdAt, mandatory));
        clock.Register(new Mos6502.CycleExecution(cpu, reported.Add));

        List<BranchGate> actual = [];
        for (var i = 0; i < expected.Length; i++)
        {
            clock.Step();
            BranchTransfer? transfer = null;
            if (reported.Count != 0)
            {
                var row = Assert.Single(reported);
                Assert.Equal(new C64CpuBusTransfer(false, row.Address, row.Data), Assert.Single(physical));
                transfer = new(clock.TotalCycles, row.Access, row.Address, row.Data);
            }
            else
            {
                Assert.Empty(physical);
            }
            actual.Add(new(clock.TotalCycles, transfer, cpu.PC, cpu.P, cpu.A, cpu.X, cpu.Y, cpu.S,
                cpu.LastOpcodeDelaysInterrupt));
            reported.Clear();
            physical.Clear();
        }
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02 and FR-MOS6510-OP-BNE-REL-001 ac-hold.
    /// Inject a scheduled conditional or mandatory read hold before the CPU phase.
    /// </summary>
    private sealed class BranchReadHold(SystemClock clock, int holdAt, bool mandatory) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0xA104);
        public string Name => "Pinned branch read hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => !mandatory && clock.TotalCycles == holdAt;
        public bool IsCpuCycleStealMandatory => mandatory && clock.TotalCycles == holdAt;
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-fetch/ac-target/ac-page.
    /// Keep fixed expectations for the boundary leaves beyond the original native captures.
    /// </summary>
    private static BranchRun BranchSourceFixture(byte opcode, byte status, string path) => path switch
    {
        "untaken-wrap" => new(8, 0x0001, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0xFFFF, opcode), new(7, Read, 0x0000, 0x80)]),
        "fetch-wrap" => new(9, 0x0001, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0xFFFF, opcode), new(7, Read, 0x0000, 0x00), new(8, DummyRead, 0x0001, 0x90)]),
        "same-min" => new(9, 0x8000, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x807E, opcode), new(7, Read, 0x807F, 0x80), new(8, DummyRead, 0x8080, 0x90)]),
        "same-max" => new(9, 0x817F, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x80FE, opcode), new(7, Read, 0x80FF, 0x7F), new(8, DummyRead, 0x8100, 0x90)]),
        "forward-wrap" => new(10, 0x0002, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0xFFFC, opcode), new(7, Read, 0xFFFD, 0x04),
                new(8, DummyRead, 0xFFFE, 0x90), new(9, DummyRead, 0xFF02, 0xFF)]),
        "backward-wrap" => new(10, 0xFFFD, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x0000, opcode), new(7, Read, 0x0001, 0xFB),
                new(8, DummyRead, 0x0002, 0x90), new(9, DummyRead, 0x00FD, 0xFF)]),
        _ => Pinned(opcode, status, path)
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-hold/ac-delay.
    /// Project the fixed rows through the scheduled hold and the successor read.
    /// </summary>
    private static BranchGate[] ExpectedBranchGates(BranchRun fixture, int holdAt)
    {
        var source = fixture.Transfers[0].Address;
        var fallthrough = fixture.Transfers.Length == 2 ? fixture.Successor : fixture.Transfers[2].Address;
        var successorData = fixture.Transfers.LastOrDefault(row => row.Address == fixture.Successor)?.Data ?? 0xEA;
        var successor = new BranchTransfer(fixture.SuccessorClock, Read, fixture.Successor, successorData);
        List<BranchGate> gates = [];
        var offset = 0;
        foreach (var transfer in fixture.Transfers.Append(successor))
        {
            var nextOpcode = transfer.Clock == fixture.SuccessorClock;
            var pc = nextOpcode ? fixture.Successor : transfer.Clock < 8 ? source : fallthrough;
            if (transfer.Clock == holdAt)
            {
                gates.Add(new(holdAt, null, pc, fixture.Status, fixture.A, fixture.X, fixture.Y, fixture.S,
                    nextOpcode && fixture.Transfers.Length == 3));
                offset = 1;
            }
            var clock = transfer.Clock + offset;
            gates.Add(new(clock, transfer with { Clock = clock }, pc,
                fixture.Status, fixture.A, fixture.X, fixture.Y, fixture.S, false));
        }
        return [.. gates];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Populate a bus from the fixed branch fixture.
    /// The control path reads from this bus and computes its own addresses.
    /// </summary>
    private static BasicBus BranchFixtureBus(BranchRun fixture)
    {
        var bus = new BasicBus();
        bus.RegisterDevice(BranchFixtureRam(fixture));
        return bus;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-BNE-REL-001 ac-fetch/ac-successor. Share the exact branch bytes between mapped and packed observers.</summary>
    private static SimpleRam BranchFixtureRam(BranchRun fixture)
    {
        var ram = new SimpleRam();
        ram.Write(fixture.Successor, 0xEA);
        foreach (var row in fixture.Transfers)
            ram.Write(row.Address, row.Data);
        return ram;
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Interpret the fetched branch
    /// opcode and signed displacement, and simulate its held read clocks.
    /// </summary>
    private static BranchGate[] ModelBranchGates(byte opcode, byte status, string path, IBus bus, int holdAt)
    {
        ushort pc = path switch
        {
            "forward-page" => 0x80FC, "backward-page" => 0x8100, "forward-wrap" => 0xFFFC,
            "backward-wrap" => 0x0000, "same-min" => 0x807E, "same-max" => 0x80FE,
            "fetch-wrap" or "untaken-wrap" => 0xFFFF, _ => 0x8000
        };
        List<BranchGate> gates = [];
        byte Sample(ushort address, bool dummy = false, bool delay = false)
        {
            var clock = 6 + gates.Count;
            if (clock == holdAt)
                gates.Add(new(clock++, null, pc, status, 0x45, 3, 5, 0xF8, delay));
            var data = bus.Read(address);
            gates.Add(new(clock, new(clock, dummy ? DummyRead : Read, address, data), pc, status, 0x45, 3, 5, 0xF8, false));
            return data;
        }

        var fetched = Sample(pc);
        Assert.Equal(opcode, fetched);
        var displacement = unchecked((sbyte)Sample(unchecked((ushort)(pc + 1))));
        pc = unchecked((ushort)(pc + 2));
        var mask = (fetched >> 6) switch { 0 => 0x80, 1 => 0x40, 2 => 0x01, _ => 0x02 };
        var branchTaken = ((status & mask) != 0) == ((fetched & 0x20) != 0);
        var samePageTaken = false;
        if (branchTaken)
        {
            Sample(pc, dummy: true);
            var target = (65536 + pc + displacement) % 65536;
            var oldPage = pc / 256 * 256;
            samePageTaken = oldPage == target / 256 * 256;
            if (!samePageTaken)
                Sample((ushort)(oldPage + target % 256), dummy: true);
            pc = (ushort)target;
        }
        Sample(pc, delay: samePageTaken);
        return [.. gates];
    }
}
