using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private enum RmwAccess { Read, DummyRead, DummyWrite, Write, SuppressedWrite }
    private sealed record RmwGate(long Clock, RmwAccess Access, ushort Address, byte Data, Registers Cpu);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-02/ac-04.
    /// Cover all 28 documented shift, rotate, increment and decrement
    /// bytes. Include bit, carry and wrap witnesses for each address path.
    /// ac-fetch, ac-accumulator/ac-address, ac-write-old/ac-write-new,
    /// ac-transform and ac-successor where applicable. Mapped
    /// ac-reu-write-effect cases use the shared bus modifier fixture.
    /// FR-MOS6510-OP-ASL-ACC-001 and TEST-MOS6510-OP-ASL-ACC-001.
    /// FR-MOS6510-OP-ASL-ZP-001 and TEST-MOS6510-OP-ASL-ZP-001.
    /// FR-MOS6510-OP-ASL-ZPX-001 and TEST-MOS6510-OP-ASL-ZPX-001.
    /// FR-MOS6510-OP-ASL-ABS-001 and TEST-MOS6510-OP-ASL-ABS-001.
    /// FR-MOS6510-OP-ASL-ABSX-001 and TEST-MOS6510-OP-ASL-ABSX-001.
    /// FR-MOS6510-OP-ROL-ACC-001 and TEST-MOS6510-OP-ROL-ACC-001.
    /// FR-MOS6510-OP-ROL-ZP-001 and TEST-MOS6510-OP-ROL-ZP-001.
    /// FR-MOS6510-OP-ROL-ZPX-001 and TEST-MOS6510-OP-ROL-ZPX-001.
    /// FR-MOS6510-OP-ROL-ABS-001 and TEST-MOS6510-OP-ROL-ABS-001.
    /// FR-MOS6510-OP-ROL-ABSX-001 and TEST-MOS6510-OP-ROL-ABSX-001.
    /// FR-MOS6510-OP-LSR-ACC-001 and TEST-MOS6510-OP-LSR-ACC-001.
    /// FR-MOS6510-OP-LSR-ZP-001 and TEST-MOS6510-OP-LSR-ZP-001.
    /// FR-MOS6510-OP-LSR-ZPX-001 and TEST-MOS6510-OP-LSR-ZPX-001.
    /// FR-MOS6510-OP-LSR-ABS-001 and TEST-MOS6510-OP-LSR-ABS-001.
    /// FR-MOS6510-OP-LSR-ABSX-001 and TEST-MOS6510-OP-LSR-ABSX-001.
    /// FR-MOS6510-OP-ROR-ACC-001 and TEST-MOS6510-OP-ROR-ACC-001.
    /// FR-MOS6510-OP-ROR-ZP-001 and TEST-MOS6510-OP-ROR-ZP-001.
    /// FR-MOS6510-OP-ROR-ZPX-001 and TEST-MOS6510-OP-ROR-ZPX-001.
    /// FR-MOS6510-OP-ROR-ABS-001 and TEST-MOS6510-OP-ROR-ABS-001.
    /// FR-MOS6510-OP-ROR-ABSX-001 and TEST-MOS6510-OP-ROR-ABSX-001.
    /// FR-MOS6510-OP-DEC-ZP-001 and TEST-MOS6510-OP-DEC-ZP-001.
    /// FR-MOS6510-OP-DEC-ZPX-001 and TEST-MOS6510-OP-DEC-ZPX-001.
    /// FR-MOS6510-OP-DEC-ABS-001 and TEST-MOS6510-OP-DEC-ABS-001.
    /// FR-MOS6510-OP-DEC-ABSX-001 and TEST-MOS6510-OP-DEC-ABSX-001.
    /// FR-MOS6510-OP-INC-ZP-001 and TEST-MOS6510-OP-INC-ZP-001.
    /// FR-MOS6510-OP-INC-ZPX-001 and TEST-MOS6510-OP-INC-ZPX-001.
    /// FR-MOS6510-OP-INC-ABS-001 and TEST-MOS6510-OP-INC-ABS-001.
    /// FR-MOS6510-OP-INC-ABSX-001 and TEST-MOS6510-OP-INC-ABSX-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte> ReadModifyWritePaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte>();
            AddFamily(0x00, (0x00, 0x6D, 0x00, 0x6E), (0x80, 0x6C, 0x00, 0x6F),
                (0x40, 0x6C, 0x80, 0xEC), (0x81, 0x6C, 0x02, 0x6D));
            AddFamily(0x20, (0x80, 0x6C, 0x00, 0x6F), (0x00, 0x6D, 0x01, 0x6C),
                (0x40, 0x6D, 0x81, 0xEC), (0xFF, 0x6D, 0xFF, 0xED));
            AddFamily(0x40, (0x00, 0x6D, 0x00, 0x6E), (0x01, 0x6C, 0x00, 0x6F),
                (0x80, 0x6C, 0x40, 0x6C), (0xFF, 0x6D, 0x7F, 0x6D));
            AddFamily(0x60, (0x01, 0x6C, 0x00, 0x6F), (0x00, 0x6D, 0x80, 0xEC),
                (0x02, 0x6C, 0x01, 0x6C), (0xFF, 0x6D, 0xFF, 0xED));
            AddFamily(0xC0, (0x00, 0x6D, 0xFF, 0xED), (0x01, 0x6D, 0x00, 0x6F),
                (0x80, 0x6C, 0x7F, 0x6C), (0x81, 0x6D, 0x80, 0xED));
            AddFamily(0xE0, (0xFF, 0x6D, 0x00, 0x6F), (0x7F, 0x6C, 0x80, 0xEC),
                (0xFE, 0x6D, 0xFF, 0xED), (0x00, 0x6C, 0x01, 0x6C));
            return data;

            void AddFamily(byte family, params (byte Old, byte P, byte Result, byte NextP)[] witnesses)
            {
                foreach (var (old, status, result, next) in witnesses)
                {
                    if (family < 0x80)
                        data.Add((byte)(family | 0x0A), "acc", old, status, result, next);
                    data.Add((byte)(family | 0x06), "zp", old, status, result, next);
                    data.Add((byte)(family | 0x16), "zpx", old, status, result, next);
                    data.Add((byte)(family | 0x16), "zpx-wrap", old, status, result, next);
                    data.Add((byte)(family | 0x0E), "abs", old, status, result, next);
                    data.Add((byte)(family | 0x1E), "absx", old, status, result, next);
                    data.Add((byte)(family | 0x1E), "absx-zero", old, status, result, next);
                    data.Add((byte)(family | 0x1E), "absx-cross", old, status, result, next);
                    data.Add((byte)(family | 0x1E), "absx-wrap", old, status, result, next);
                }
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Check RMW with a scripted bus and arithmetic model.
    /// Acceptance: Reject mistimed, incorrect and missing transfers and flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(ReadModifyWritePaths))]
    public void ReadModifyWrite_source_assertions_reject_wrong_mocks(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP)
    {
        var (start, expected) = RmwOracle(opcode, path, old, initialP, result, finalP);
        var (bus, ram) = PrepareRmwBus(expected);
        var (actual, hold) = ScriptRmw(opcode, path, start, bus, ram);
        AssertRmwMock(expected, actual, hold, start, ram);
    }

    private static void AssertRmwMock(RmwGate[] expected, RmwGate[] actual, bool[] hold,
        Registers start, SimpleRam ram)
    {
        Assert.Equal(expected, actual);
        AssertRmwHold(expected, hold);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, actual[..^1]));
        for (var i = 0; i < actual.Length; i++)
        {
            var row = actual[i];
            Reject(i, row with { Address = (ushort)(row.Address ^ 0x0100) });
            Reject(i, row with { Data = (byte)(row.Data ^ 1) });
            Reject(i, row with { Clock = row.Clock + 1 });
            Reject(i, row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ 0xC3) } });
            Reject(i, row with { Access = row.Access == RmwAccess.Read ? RmwAccess.DummyRead : RmwAccess.Read });
        }
        if (expected[^2].Access == RmwAccess.Write)
        {
            Assert.Equal(expected[^2].Data, ram.Peek(expected[^2].Address));
            Reject(actual.Length - 4, actual[^4] with { Cpu = actual[^3].Cpu });
            Reject(actual.Length - 3, actual[^3] with { Cpu = start });
            Reject(actual.Length - 3, actual[^3] with { Cpu = actual[^3].Cpu with { A = (byte)(actual[^3].Cpu.A ^ 1) } });
            var wrong = (bool[])hold.Clone();
            wrong[^3] = true;
            Assert.ThrowsAny<XunitException>(() => AssertRmwHold(expected, wrong));
        }

        void Reject(int index, RmwGate wrong)
        {
            var damaged = (RmwGate[])actual.Clone();
            damaged[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, damaged));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the expected RMW sequence to the clocked CPU.
    /// Acceptance: Match the steal queries and memory after each write.
    /// </summary>
    [Theory]
    [MemberData(nameof(ReadModifyWritePaths))]
    public void ReadModifyWrite_clocked_sequences_match_source(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP)
    {
        var (start, expected) = RmwOracle(opcode, path, old, initialP, result, finalP);
        AssertRmwClocked(start, expected);
    }

    private static void AssertRmwClocked(Registers start, RmwGate[] expected)
    {
        var (bus, ram) = PrepareRmwBus(expected);
        List<bool> conditional = [];
        List<bool> forced = [];
        var actual = Capture(bus, start, expected.Length, (cpu, next) =>
        {
            conditional.Add(cpu.CanStealCurrentCycle);
            forced.Add(cpu.CanForceStealCurrentCycle);
            if (next > 0 && expected[next - 1].Access is RmwAccess.DummyWrite or RmwAccess.Write)
            {
                var previous = expected[next - 1];
                Assert.Equal(previous.Data, ram.Peek(previous.Address));
            }
        }).Select(gate => new RmwGate(gate.Clock, gate.Transfer.Access switch
        {
            Mos6502.BusCycleAccess.Read => RmwAccess.Read,
            Mos6502.BusCycleAccess.DummyRead => RmwAccess.DummyRead,
            Mos6502.BusCycleAccess.DummyWrite => RmwAccess.DummyWrite,
            Mos6502.BusCycleAccess.Write => RmwAccess.Write,
            _ => throw new InvalidOperationException("Unexpected CPU transfer.")
        }, gate.Transfer.Address, gate.Transfer.Data, gate.Cpu)).ToArray();
        Assert.Equal(expected, actual);
        AssertRmwHold(expected, conditional);
        AssertRmwHold(expected, forced);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. The NMOS GET path reads
    /// the old byte. The SET path writes old then new on distinct clocks
    /// with flags and PC already committed. Accumulator forms use only reads.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-write-old. Relocate the
    /// instruction bytes and successor for the separate instruction-PC wrap case.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="old">The original read-modify-write operand byte.</param>
    /// <param name="initialP">The initial status byte.</param>
    /// <param name="result">The expected result byte.</param>
    /// <param name="finalP">The expected final status byte.</param>
    /// <param name="originalA">The optional original accumulator byte.</param>
    /// <param name="finalA">The optional expected final accumulator byte.</param>
    /// <param name="instructionPc">The original opcode address.</param>
    /// <returns>The original initial registers and associated oracle observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Registers Start, RmwGate[] Expected) RmwOracle(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? originalA = null, byte? finalA = null,
        ushort instructionPc = LogicStartPc)
    {
        var start = LogicStart with
        {
            Pc = instructionPc, P = initialP, A = originalA ?? LogicStart.A,
            X = global::System.String.Equals(path, "absx-zero", global::System.StringComparison.Ordinal) ? (byte)0 : LogicStart.X,
            Y = (path is "absy-zero" or "indy-zero") ? (byte)0 : LogicStart.Y
        };
        if (global::System.String.Equals(path, "acc", global::System.StringComparison.Ordinal))
        {
            start = start with { A = old };
            var next = unchecked((ushort)(start.Pc + 1));
            return (start,
            [
                new(7, RmwAccess.Read, start.Pc, opcode, start),
                new(8, RmwAccess.Read, next, 0xEA, start),
                new(9, RmwAccess.Read, next, 0xEA, start with { A = result, P = finalP, Pc = next })
            ]);
        }
        // O supplies old memory data. A starred address is a dummy read.
        var reads = RmwOracleReadPattern(path);
        List<RmwGate> rows = [new(7, RmwAccess.Read, start.Pc, opcode, start)];
        foreach (var token in reads.Split(' '))
        {
            var fields = token.Split(':');
            var lane = fields[0][0] == '*' ? RmwAccess.DummyRead : RmwAccess.Read;
            var address = Convert.ToUInt16(fields[0].TrimStart('*'), 16);
            if (address == LogicStartPc + 1 || address == LogicStartPc + 2)
                address = unchecked((ushort)(start.Pc + address - LogicStartPc));
            rows.Add(new(7 + rows.Count, lane, address, global::System.String.Equals(fields[1], "O", global::System.StringComparison.Ordinal) ? old : Convert.ToByte(fields[1], 16), start));
        }
        var target = rows[^1].Address;
        var instructionLength = path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var successor = unchecked((ushort)(start.Pc + instructionLength));
        var committed = start with { Pc = successor, A = finalA ?? start.A, P = finalP };
        rows.Add(new(7 + rows.Count, RmwAccess.DummyWrite, target, old, committed));
        rows.Add(new(7 + rows.Count, RmwAccess.Write, target, result, committed));
        rows.Add(new(7 + rows.Count, RmwAccess.Read, successor, 0xEA, committed));
        return (start, [.. rows]);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Model the clock consumed when a mapped dummy write suppresses the physical result.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="bus">The existing test bus.</param>
    /// <param name="ram">The seeded test RAM.</param>
    /// <param name="combined">The optional original combined-operation model.</param>
    /// <param name="mappedWrite">The original callback reporting whether a mapped write started DMA.</param>
    /// <returns>The original ordered rows and bus-ownership flags.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (RmwGate[] Rows, bool[] Hold) ScriptRmw(byte opcode, string path, Registers start,
        BasicBus bus, SimpleRam ram, Func<byte, Registers, (byte Value, Registers State)>? combined = null,
        Func<long, bool>? mappedWrite = null)
    {
        var state = start;
        List<RmwGate> rows = [];
        List<bool> holds = [];
        byte ReadBus(ushort address, bool dummy = false)
        {
            var value = bus.Read(address);
            rows.Add(new(7 + rows.Count, dummy ? RmwAccess.DummyRead : RmwAccess.Read, address, value, state));
            holds.Add(true);
            return value;
        }
        bool WriteBus(ushort address, byte value, RmwAccess access)
        {
            var clock = 7 + rows.Count;
            if (access != RmwAccess.SuppressedWrite)
                bus.Write(address, value);
            rows.Add(access == RmwAccess.SuppressedWrite
                ? new(clock, access, 0, 0, state)
                : new(clock, access, address, value, state));
            holds.Add(false);
            return access != RmwAccess.SuppressedWrite && mappedWrite?.Invoke(clock) == true;
        }

        ReadBus(start.Pc);
        var low = ReadBus((ushort)(start.Pc + 1));
        if (global::System.String.Equals(path, "acc", global::System.StringComparison.Ordinal))
        {
            var (result, status) = ModelRmw(opcode, start.A, start.P);
            state = start with { A = result, P = status, Pc = (ushort)(start.Pc + 1) };
            ReadBus(state.Pc);
            return ([.. rows], [.. holds]);
        }
        var (address, length) = ResolveScriptRmwAddress(path, start, low, ReadBus);
        var target = (ushort)address;
        var prior = ReadBus(target);
        byte updated;
        if (combined is null)
        {
            var (value, flags) = ModelRmw(opcode, prior, start.P);
            updated = value;
            state = start with { P = flags };
        }
        else
        {
            (updated, state) = combined(prior, start);
        }
        state = state with { Pc = (ushort)(start.Pc + length) };
        var dmaStarted = WriteBus(target, prior, RmwAccess.DummyWrite);
        Assert.Equal(prior, ram.Peek(target));
        WriteBus(target, updated, dmaStarted ? RmwAccess.SuppressedWrite : RmwAccess.Write);
        ReadBus(state.Pc);
        return ([.. rows], [.. holds]);
    }

    private static (byte Value, byte P) ModelRmw(byte opcode, byte old, byte status)
    {
        var carry = status % 2;
        var (value, nextCarry) = (opcode / 32) switch
        {
            0 => (old * 2, old / 128),
            1 => (old * 2 + carry, old / 128),
            2 => (old / 2, old % 2),
            3 => (old / 2 + carry * 128, old % 2),
            6 => (old + 255, carry),
            7 => (old + 1, carry),
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        value %= 256;
        var flags = (status & 0x7C) | nextCarry | (value == 0 ? 2 : 0) | (value >= 128 ? 0x80 : 0);
        return ((byte)value, (byte)flags);
    }

    private static void AssertRmwHold(RmwGate[] expected, IEnumerable<bool> holds) =>
        Assert.Equal(expected.Select(gate => gate.Access is RmwAccess.Read or RmwAccess.DummyRead), holds);

    private static (BasicBus Bus, SimpleRam Ram) PrepareRmwBus(RmwGate[] fixture)
    {
        var ram = new SimpleRam();
        foreach (var row in fixture)
        {
            if (row.Access is RmwAccess.Read or RmwAccess.DummyRead)
                ram.Write(row.Address, row.Data);
        }
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return (bus, ram);
    }

    /// <summary>Returns the unchanged source-derived read pattern for one RMW addressing path.</summary>
    /// <param name="path">The source-derived addressing path.</param>
    /// <returns>The original ordered address and data pattern.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static string RmwOracleReadPattern(string path)
    {
        return path switch
        {
            "zp" => "8001:20 0020:O",
            "zpx" => "8001:20 *0020:71 0023:O",
            "zpx-wrap" => "8001:FE *00FE:71 0001:O",
            "abs" => "8001:20 8002:43 4320:O",
            "abs-ff00" => "8001:00 8002:FF FF00:O",
            "absx" => "8001:20 8002:43 *4323:O 4323:O",
            "absx-zero" => "8001:20 8002:43 *4320:O 4320:O",
            "absx-cross" => "8001:FE 8002:43 *4301:71 4401:O",
            "absx-ff00" => "8001:FD 8002:FE *FE00:71 FF00:O",
            "absx-wrap" => "8001:FE 8002:FF *FF01:71 0001:O",
            "absy" => "8001:20 8002:43 *4325:O 4325:O",
            "absy-zero" => "8001:20 8002:43 *4320:O 4320:O",
            "absy-cross" => "8001:FC 8002:43 *4301:71 4401:O",
            "absy-ff00" => "8001:FB 8002:FE *FE00:71 FF00:O",
            "absy-wrap" => "8001:FC 8002:FF *FF01:71 0001:O",
            "indx" => "8001:20 *0020:71 0023:81 0024:43 4381:O",
            "indx-ff00" => "8001:20 *0020:71 0023:00 0024:FF FF00:O",
            "indx-wrap" => "8001:FE *00FE:71 0001:81 0002:43 4381:O",
            "indx-high-wrap" => "8001:FC *00FC:71 00FF:81 0000:43 4381:O",
            "indy" => "8001:20 0020:80 0021:43 *4385:O 4385:O",
            "indy-zero" => "8001:20 0020:80 0021:43 *4380:O 4380:O",
            "indy-cross" => "8001:20 0020:FC 0021:43 *4301:71 4401:O",
            "indy-ff00" => "8001:20 0020:FB 0021:FE *FE00:71 FF00:O",
            "indy-wrap" => "8001:20 0020:FC 0021:FF *FF01:71 0001:O",
            "indy-high-wrap" => "8001:FF 00FF:80 0000:43 *4385:O 4385:O",
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
    }

    /// <summary>Runs the existing scripted RMW address reads in their original order.</summary>
    /// <param name="low">The fetched low operand byte.</param>
    /// <param name="ReadBus">The original local bus-read callback, preserving its captured state.</param>
    /// <param name="start">The initial registers.</param>
    /// <param name="path">The addressing path.</param>
    /// <returns>The calculated address and original instruction length.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static (int Address, int Length) ResolveScriptRmwAddress(string path, Registers start, byte low, Func<ushort, bool, byte> ReadBus)
    {
        var address = (int)low;
        var length = 2;
        if (path.StartsWith("abs", StringComparison.Ordinal))
        {
            address += 256 * ReadBus((ushort)(start.Pc + 2), false);
            length = 3;
        }
        if (path.StartsWith("zpx", StringComparison.Ordinal))
        {
            ReadBus(low, true);
            address = (low + start.X) % 256;
        }
        var mode = path.Split('-')[0];
        if (global::System.String.Equals(mode, "indx", global::System.StringComparison.Ordinal))
        {
            ReadBus(low, true);
            var pointer = (low + start.X) % 256;
            address = ReadBus((ushort)pointer, false) + 256 * ReadBus((ushort)((pointer + 1) % 256), false);
        }
        else if (global::System.String.Equals(mode, "indy", global::System.StringComparison.Ordinal))
        {
            address = ReadBus(low, false) + 256 * ReadBus((ushort)((low + 1) % 256), false);
        }
        if (mode is "absx" or "absy" or "indy")
        {
            var indexed = address + (global::System.String.Equals(mode, "absx", global::System.StringComparison.Ordinal) ? start.X : start.Y);
            ReadBus((ushort)(256 * (address / 256) + indexed % 256), true);
            address = indexed % 65536;
        }
        return (address, length);
    }

}
