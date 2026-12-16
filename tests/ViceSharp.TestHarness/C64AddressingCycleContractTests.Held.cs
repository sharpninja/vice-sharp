using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private sealed record HeldGate(long Clock, Mos6502.BusCycleTransfer? Access, Registers Cpu);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-02/ac-04.
    /// Include both BA-sensitive immediate bytes, all five indexed
    /// masked stores, effective and pointer wrap, and neighboring holds.
    /// </summary>
    public static TheoryData<byte, string, string> HeldOpcodeCases
    {
        get
        {
            var cases = new TheoryData<byte, string, string>();
            foreach (byte opcode in new byte[] { 0x8B, 0xAB })
            {
                foreach (var input in new[] { "bit-zero", "full", "latched-one" })
                    Add(opcode, input, "none", "opcode", "sensitive", "sensitive-mandatory", "successor");
            }
            foreach (byte opcode in new byte[] { 0x93, 0x9B, 0x9C, 0x9E, 0x9F })
            {
                foreach (var path in new[] { "same", "cross", "wrap", "zero-index" })
                    Add(opcode, path, "none", "early", "sensitive", "sensitive-mandatory", "write", "successor");
            }
            Add(0x93, "pointer-wrap", "none", "pointer-high", "sensitive", "sensitive-mandatory");
            return cases;

            void Add(byte opcode, string path, params string[] holds)
            {
                foreach (var hold in holds)
                    cases.Add(opcode, path, hold);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Verify the RDY-sensitive fixtures with a scripted bus and ALU.
    /// Acceptance: Reject a hold on the wrong clock, a stale hold flag, a
    /// wrong write byte or crossing address, and early PC or stack updates.
    /// </summary>
    [Theory]
    [MemberData(nameof(HeldOpcodeCases))]
    public void HeldOpcode_source_assertions_reject_wrong_mocks(byte opcode, string path, string hold)
    {
        var (start, expected, holdClock) = HeldOpcodeOracle(opcode, path, hold);
        var (bus, ram) = PrepareHeldBus(expected);
        var mock = ModelHeldOpcode(opcode, start, bus, ram, holdClock);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var index = i;
            var wrong = mock.ToArray();
            var row = wrong[index];
            wrong[index] = row with { Clock = row.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[index] = row with { Cpu = row.Cpu with { Pc = (ushort)(row.Cpu.Pc ^ 1), S = (byte)(row.Cpu.S ^ 1) } };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[index] = row with { Cpu = row.Cpu with { A = (byte)(row.Cpu.A ^ 1), X = (byte)(row.Cpu.X ^ 1) } };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[index] = row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ 0x82) } };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (row.Access is Mos6502.BusCycleTransfer access)
            {
                wrong[index] = row with { Access = access with { Address = (ushort)(access.Address ^ 0x100), Data = (byte)(access.Data ^ 1) } };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
                wrong[index] = row with { Access = null };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
            else
            {
                wrong[index] = row with { Access = mock.First(item => item.Access.HasValue).Access };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// TEST-MOS6510-OP-ANE-IMM-001, TEST-MOS6510-OP-LXA-IMM-001,
    /// TEST-MOS6510-OP-SHA-INDY-001, TEST-MOS6510-OP-SHA-ABSY-001,
    /// TEST-MOS6510-OP-SHS-ABSY-001, TEST-MOS6510-OP-SHX-ABSY-001 and
    /// TEST-MOS6510-OP-SHY-ABSX-001 ac-bound-source-cases.
    /// Use case: Execute each VICE hold fixture against the clocked CPU.
    /// Acceptance: Observe the same bus access and state on each clock, with a physical
    /// bus tap confirming the transfer and RAM confirming the final write.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="hold">The original hold condition or clock selected by the case.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(HeldOpcodeCases))]
    public void HeldOpcode_clocked_sequences_match_source(byte opcode, string path, string hold)
    {
        var (start, expected, holdClock) = HeldOpcodeOracle(opcode, path, hold);
        var (bus, ram) = PrepareHeldBus(expected);
        List<Mos6502.BusCycleTransfer> reported = [];
        List<C64CpuBusTransfer> physical = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(expected[0].Clock - 1);
        clock.Register(new HeldOpcodeStealer(clock, holdClock, global::System.String.Equals(hold, "sensitive-mandatory", global::System.StringComparison.Ordinal)));
        clock.Register(new Mos6502.CycleExecution(cpu, reported.Add));

        List<HeldGate> actual = [];
        foreach (var gate in expected)
        {
            clock.Step();
            Mos6502.BusCycleTransfer? access = null;
            if (gate.Access.HasValue)
            {
                access = Assert.Single(reported);
                Assert.Equal(new C64CpuBusTransfer(access.Value.Access == Write, access.Value.Address, access.Value.Data),
                    Assert.Single(physical));
            }
            else
            {
                Assert.Empty(reported);
                Assert.Empty(physical);
            }
            actual.Add(new(clock.TotalCycles, access, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
            reported.Clear();
            physical.Clear();
        }
        Assert.Equal(expected, actual);
        foreach (var gate in expected)
        {
            if (gate.Access is { Access: Write } write)
                Assert.Equal(write.Data, ram.Read(write.Address));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02 and TEST-MOS6510-OP-ANE-IMM-001 ac-bound-source-cases.
    /// Supply a single conditional or mandatory hold on the requested clock.
    /// </summary>
    private sealed class HeldOpcodeStealer(SystemClock clock, long holdClock, bool mandatory)
        : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0xA103);
        public string Name => "Pinned RDY-sensitive opcode hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => !mandatory && clock.TotalCycles == holdClock;
        public bool IsCpuCycleStealMandatory => mandatory && clock.TotalCycles == holdClock;
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>Builds the independent held-opcode register and bus oracle.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="hold">The original hold condition or clock selected by the case.</param>
    /// <returns>The original initial registers and associated oracle observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Registers Start, HeldGate[] Rows, long HoldClock) HeldOpcodeOracle(byte opcode, string path, string hold)
    {
        var sensitive = hold is "sensitive" or "sensitive-mandatory";
        if (opcode is 0x8B or 0xAB)
        {
            return HeldImmediateOpcodeOracle(opcode, path, hold, sensitive);
        }

        var indirect = opcode == 0x93;
        var xIndexed = opcode == 0x9C;
        var high = global::System.String.Equals(path, "wrap", global::System.StringComparison.Ordinal) ? (byte)0xFF : (byte)0x43;
        var low = path is "cross" or "wrap" ? (xIndexed ? (byte)0xFE : (byte)0xFC) : (byte)0x20;
        var zp = global::System.String.Equals(path, "pointer-wrap", global::System.StringComparison.Ordinal) ? (byte)0xFF : (byte)0x30;
        var cpu = LogicStart with
        {
            A = 0xE3,
            X = global::System.String.Equals(path, "zero-index", global::System.StringComparison.Ordinal) && xIndexed ? (byte)0 : (byte)3,
            Y = global::System.String.Equals(path, "zero-index", global::System.StringComparison.Ordinal) && !xIndexed ? (byte)0 : (byte)5
        };
        var addressLow = path is "cross" or "wrap" ? (byte)1 :
            global::System.String.Equals(path, "zero-index", global::System.StringComparison.Ordinal) ? (byte)0x20 : xIndexed ? (byte)0x23 : (byte)0x25;
        var mask = global::System.String.Equals(path, "wrap", global::System.StringComparison.Ordinal) ? (byte)0 : xIndexed ? (byte)4 : (byte)0;
        var writeData = sensitive ? (xIndexed ? (byte)5 : (byte)3) : mask;
        var provisional = (ushort)(high * 256 + addressLow);
        var target = path is "cross" or "wrap" ? (ushort)(mask * 256 + addressLow) : provisional;
        ushort next = indirect ? (ushort)0x8002 : (ushort)0x8003;
        List<HeldGate> rows =
        [
            HeldAccess(7, Read, 0x8000, opcode, cpu),
            HeldAccess(8, Read, 0x8001, indirect ? zp : low, cpu)
        ];
        if (indirect)
        {
            rows.Add(HeldAccess(9, Read, zp, low, cpu));
            rows.Add(HeldAccess(10, Read, unchecked((byte)(zp + 1)), high, cpu));
        }
        else
        {
            rows.Add(HeldAccess(9, Read, 0x8002, high, cpu));
        }
        var provisionalClock = 7 + rows.Count;
        rows.Add(HeldAccess(provisionalClock, indirect ? Read : DummyRead, provisional, 0x71, cpu));
        rows.Add(HeldAccess(provisionalClock + 1, Write, target, writeData, cpu));
        var after = cpu with { Pc = next, S = opcode == 0x9B ? (byte)3 : cpu.S };
        rows.Add(HeldAccess(provisionalClock + 2, Read, next, 0xEA, after));
        var holdAt = hold switch
        {
            "early" => 8, "pointer-high" => 10, "sensitive" or "sensitive-mandatory" => provisionalClock,
            "write" => provisionalClock + 1, "successor" => provisionalClock + 2, _ => 0
        };
        return (cpu, global::System.String.Equals(hold, "write", global::System.StringComparison.Ordinal) ? rows.ToArray() : WithExpectedHold([.. rows], holdAt,
            global::System.String.Equals(hold, "successor", global::System.StringComparison.Ordinal) ? after : null), holdAt);
    }

    private static HeldGate[] WithExpectedHold(HeldGate[] rows, long clock, Registers? justCommitted = null)
    {
        if (clock == 0)
            return rows;
        var index = Array.FindIndex(rows, gate => gate.Clock == clock);
        var heldState = justCommitted ?? (index == 0 ? rows[0].Cpu : rows[index - 1].Cpu);
        return [.. rows[..index], new(clock, null, heldState), .. rows[index..].Select(gate => gate with { Clock = gate.Clock + 1 })];
    }

    private static HeldGate HeldAccess(long clock, Mos6502.BusCycleAccess access, ushort address,
        byte value, Registers cpu) => new(clock, new(access, address, value), cpu);

    private static (BasicBus Bus, SimpleRam Ram) PrepareHeldBus(HeldGate[] expected)
    {
        var ram = new SimpleRam();
        foreach (var row in expected)
        {
            if (row.Access is Mos6502.BusCycleTransfer data && data.Access != Write)
                ram.Write(data.Address, data.Data);
        }
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return (bus, ram);
    }

    /// <summary>Runs the independently scripted held-opcode bus model.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="bus">The existing test bus.</param>
    /// <param name="ram">The seeded test RAM.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static HeldGate[] ModelHeldOpcode(byte opcode, Registers start, BasicBus bus, SimpleRam ram, long holdClock)
    {
        var pc = start.Pc;
        var state = start;
        var latch = false;
        List<HeldGate> rows = [];
        byte Sample(ushort address, bool dummy = false, bool sensitive = false)
        {
            if (7 + rows.Count == holdClock)
            {
                rows.Add(new(holdClock, null, state));
                latch = sensitive;
            }
            var sampledValue = bus.Read(address);
            rows.Add(HeldAccess(7 + rows.Count, dummy ? DummyRead : Read, address, sampledValue, state));
            return sampledValue;
        }

        Sample(pc);
        var immediate = opcode is 0x8B or 0xAB;
        var low = Sample((ushort)(pc + 1), sensitive: immediate);
        if (immediate)
        {
            var magic = opcode == 0x8B && !latch ? 239 : 238;
            var a = (byte)((start.A | magic) & low & (opcode == 0x8B ? start.X : 255));
            state = start with
            {
                Pc = (ushort)(pc + 2), A = a, X = opcode == 0xAB ? a : start.X,
                P = (byte)((start.P & 0x7D) | (a == 0 ? 2 : a >= 128 ? 128 : 0))
            };
            Sample(state.Pc);
            return [.. rows];
        }

        var indirect = opcode == 0x93;
        var source = indirect ? Sample(low) + 256 * Sample(unchecked((byte)(low + 1))) :
            low + 256 * Sample((ushort)(pc + 2));
        var index = opcode == 0x9C ? start.X : start.Y;
        var reg = opcode switch { 0x9C => start.Y, 0x9E => start.X, _ => start.A & start.X };
        var effective = source + index;
        var provisional = (ushort)(source / 256 * 256 + effective % 256);
        Sample(provisional, dummy: !indirect, sensitive: true);
        var value = reg & (source / 256 + 1);
        var target = (ushort)(source % 256 + index >= 256 ? value * 256 + effective % 256 : effective);
        var stored = (byte)(latch ? reg : value);
        ram.Write(target, stored);
        rows.Add(HeldAccess(7 + rows.Count, Write, target, stored, state));
        state = start with { Pc = (ushort)(pc + (indirect ? 2 : 3)), S = opcode == 0x9B ? (byte)reg : start.S };
        Sample(state.Pc);
        return [.. rows];
    }

    /// <summary>Builds the existing held undocumented-immediate oracle rows.</summary>
    /// <param name="sensitive">Whether the sensitive operand cycle is held.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="hold">The bus hold position.</param>
    /// <param name="path">The source-derived operand path.</param>
    /// <returns>The original initial registers, expected rows and hold clock.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static (Registers Start, HeldGate[] Rows, long HoldClock) HeldImmediateOpcodeOracle(byte opcode, string path, string hold, bool sensitive)
    {
        var clock = hold switch { "opcode" => 7, "sensitive" or "sensitive-mandatory" => 8, "successor" => 9, _ => 0 };
        var a = global::System.String.Equals(path, "latched-one", global::System.StringComparison.Ordinal) ? (byte)1 : (byte)0;
        var start = LogicStart with { A = a, X = 0xFF, P = 0x25 };
        var operand = global::System.String.Equals(path, "full", global::System.StringComparison.Ordinal) ? (byte)0xFF : (byte)1;
        var result = (opcode, path, sensitive) switch
        {
            (0x8B, "full", false) => (byte)0xEF,
            (_, "full", _) => (byte)0xEE,
            (_, "latched-one", _) => (byte)1,
            (0x8B, "bit-zero", false) => (byte)1,
            _ => (byte)0
        };
        var final = start with
        {
            A = result, X = opcode == 0xAB ? result : start.X, Pc = 0x8002,
            P = (byte)(0x25 | (result == 0 ? 2 : result >= 128 ? 0x80 : 0))
        };
        HeldGate[] bare =
        [
            HeldAccess(7, Read, 0x8000, opcode, start),
            HeldAccess(8, Read, 0x8001, operand, start),
            HeldAccess(9, Read, 0x8002, 0xEA, final)
        ];
        return (start, WithExpectedHold(bare, clock, global::System.String.Equals(hold, "successor", global::System.StringComparison.Ordinal) ? final : null), clock);
    }

}
