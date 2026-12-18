using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Enumerate all 28 pinned NOOP dispatch bytes and each indexed
    /// address path. 6510dtvcore.c NOOP, GET_*_DUMMY and INT_ZERO_I.
    /// ac-fetch, ac-body-1/ac-body-2 as applicable, ac-preserve, ac-successor.
    /// FR-MOS6510-OP-NOP-ZP04-001 and TEST-MOS6510-OP-NOP-ZP04-001.
    /// FR-MOS6510-OP-NOP-ABS-001 and TEST-MOS6510-OP-NOP-ABS-001.
    /// FR-MOS6510-OP-NOP-ZPX14-001 and TEST-MOS6510-OP-NOP-ZPX14-001.
    /// FR-MOS6510-OP-NOP-IMP1A-001 and TEST-MOS6510-OP-NOP-IMP1A-001.
    /// FR-MOS6510-OP-NOP-ABSX1C-001 and TEST-MOS6510-OP-NOP-ABSX1C-001.
    /// FR-MOS6510-OP-NOP-ZPX34-001 and TEST-MOS6510-OP-NOP-ZPX34-001.
    /// FR-MOS6510-OP-NOP-IMP3A-001 and TEST-MOS6510-OP-NOP-IMP3A-001.
    /// FR-MOS6510-OP-NOP-ABSX3C-001 and TEST-MOS6510-OP-NOP-ABSX3C-001.
    /// FR-MOS6510-OP-NOP-ZP44-001 and TEST-MOS6510-OP-NOP-ZP44-001.
    /// FR-MOS6510-OP-NOP-ZPX54-001 and TEST-MOS6510-OP-NOP-ZPX54-001.
    /// FR-MOS6510-OP-NOP-IMP5A-001 and TEST-MOS6510-OP-NOP-IMP5A-001.
    /// FR-MOS6510-OP-NOP-ABSX5C-001 and TEST-MOS6510-OP-NOP-ABSX5C-001.
    /// FR-MOS6510-OP-NOP-ZP64-001 and TEST-MOS6510-OP-NOP-ZP64-001.
    /// FR-MOS6510-OP-NOP-ZPX74-001 and TEST-MOS6510-OP-NOP-ZPX74-001.
    /// FR-MOS6510-OP-NOP-IMP7A-001 and TEST-MOS6510-OP-NOP-IMP7A-001.
    /// FR-MOS6510-OP-NOP-ABSX7C-001 and TEST-MOS6510-OP-NOP-ABSX7C-001.
    /// FR-MOS6510-OP-NOP-IMM80-001 and TEST-MOS6510-OP-NOP-IMM80-001.
    /// FR-MOS6510-OP-NOP-IMM82-001 and TEST-MOS6510-OP-NOP-IMM82-001.
    /// FR-MOS6510-OP-NOP-IMM89-001 and TEST-MOS6510-OP-NOP-IMM89-001.
    /// FR-MOS6510-OP-NOP-IMMC2-001 and TEST-MOS6510-OP-NOP-IMMC2-001.
    /// FR-MOS6510-OP-NOP-ZPXD4-001 and TEST-MOS6510-OP-NOP-ZPXD4-001.
    /// FR-MOS6510-OP-NOP-IMPDA-001 and TEST-MOS6510-OP-NOP-IMPDA-001.
    /// FR-MOS6510-OP-NOP-ABSXDC-001 and TEST-MOS6510-OP-NOP-ABSXDC-001.
    /// FR-MOS6510-OP-NOP-IMME2-001 and TEST-MOS6510-OP-NOP-IMME2-001.
    /// FR-MOS6510-OP-NOP-IMPEA-001 and TEST-MOS6510-OP-NOP-IMPEA-001.
    /// FR-MOS6510-OP-NOP-ZPXF4-001 and TEST-MOS6510-OP-NOP-ZPXF4-001.
    /// FR-MOS6510-OP-NOP-IMPFA-001 and TEST-MOS6510-OP-NOP-IMPFA-001.
    /// FR-MOS6510-OP-NOP-ABSXFC-001 and TEST-MOS6510-OP-NOP-ABSXFC-001.
    /// </summary>
    public static TheoryData<byte, string> NoopPaths
    {
        get
        {
            var data = new TheoryData<byte, string>();
            foreach (byte opcode in new byte[] { 0x1A, 0x3A, 0x5A, 0x7A, 0xDA, 0xEA, 0xFA })
                data.Add(opcode, "implied");
            foreach (byte opcode in new byte[] { 0x80, 0x82, 0x89, 0xC2, 0xE2 })
                data.Add(opcode, "immediate");
            foreach (byte opcode in new byte[] { 0x04, 0x44, 0x64 })
                data.Add(opcode, "zero");
            foreach (byte opcode in new byte[] { 0x14, 0x34, 0x54, 0x74, 0xD4, 0xF4 })
            {
                data.Add(opcode, "zero-index");
                data.Add(opcode, "zero-wrap");
            }
            data.Add(0x0C, "absolute");
            foreach (byte opcode in new byte[] { 0x1C, 0x3C, 0x5C, 0x7C, 0xDC, 0xFC })
            {
                data.Add(opcode, "absolute-index");
                data.Add(opcode, "absolute-cross");
                data.Add(opcode, "absolute-wrap");
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check pinned NOOP behavior on a scripted bus.
    /// Acceptance: Reject wrong clocks, extra reads, dummy kinds and flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(NoopPaths))]
    public void Noop_source_assertions_reject_wrong_mocks(byte opcode, string path)
    {
        var expected = NoopOracle(opcode, path);
        var mock = ScriptNoop(opcode, path);
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 1, mock[1] with { Transfer = mock[0].Transfer });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = NoopStart });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = mock[^1].Cpu with { P = 0x25 } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var index = 2; index < mock.Length - 1; index++)
        {
            if (mock[index].Transfer.Access != DummyRead)
                continue;
            var wrongKind = mock[index].Transfer with { Access = Read };
            var wrongAddress = mock[index].Transfer with { Address = (ushort)(mock[index].Transfer.Address ^ 0x0100) };
            AssertRejected(expected, mock, index, mock[index] with { Transfer = wrongKind });
            AssertRejected(expected, mock, index, mock[index] with { Transfer = wrongAddress });
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TEST-VICE-001 ac-04.
    /// Use case: Execute each NOOP variant on the clocked CPU.
    /// Acceptance: Match the source-derived transfer order and state.
    /// </summary>
    [Theory]
    [MemberData(nameof(NoopPaths))]
    public void Noop_clocked_sequences_match_source(byte opcode, string path)
    {
        var expected = NoopOracle(opcode, path);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), NoopStart, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Positive, zero, negative and byte wrap input classes for X/Y updates.
    /// FR-MOS6510-OP-DEY-IMP-001 and TEST-MOS6510-OP-DEY-IMP-001.
    /// FR-MOS6510-OP-INY-IMP-001 and TEST-MOS6510-OP-INY-IMP-001.
    /// FR-MOS6510-OP-DEX-IMP-001 and TEST-MOS6510-OP-DEX-IMP-001.
    /// FR-MOS6510-OP-INX-IMP-001 and TEST-MOS6510-OP-INX-IMP-001.
    /// </summary>
    public static TheoryData<byte, byte, byte, byte> IndexPaths
    {
        get
        {
            var data = new TheoryData<byte, byte, byte, byte>();
            foreach (byte opcode in new byte[] { 0x88, 0xCA })
            {
                data.Add(opcode, 0x00, 0xFF, 0xED);
                data.Add(opcode, 0x01, 0x00, 0x6F);
                data.Add(opcode, 0x80, 0x7F, 0x6D);
                data.Add(opcode, 0x81, 0x80, 0xED);
            }
            foreach (byte opcode in new byte[] { 0xC8, 0xE8 })
            {
                data.Add(opcode, 0x00, 0x01, 0x6D);
                data.Add(opcode, 0x7F, 0x80, 0xED);
                data.Add(opcode, 0xFE, 0xFF, 0xED);
                data.Add(opcode, 0xFF, 0x00, 0x6F);
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check DEX, DEY, INX and INY with a register double.
    /// Acceptance: X/Y and N/Z change only after the second fetch clock.
    /// </summary>
    [Theory]
    [MemberData(nameof(IndexPaths))]
    public void Index_source_assertions_reject_wrong_mocks(byte opcode, byte input, byte output, byte flags)
    {
        var start = IndexStart(opcode, input);
        var expected = IndexOracle(opcode, start, output, flags);
        var decrement = opcode is 0x88 or 0xCA;
        var value = unchecked((byte)(input + (decrement ? -1 : 1)));
        var status = (byte)(start.P | (value >= 0x80 ? 0x80 : value == 0 ? 2 : 0));
        var mock = IndexOracle(opcode, start, value, status);
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 1, mock[1] with { Cpu = mock[2].Cpu });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = start });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = mock[2].Cpu with { P = (byte)(status ^ 1) } });
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Execute index arithmetic on the clocked CPU.
    /// Acceptance: Match the opcode, operand and successor clocks and state.
    /// </summary>
    [Theory]
    [MemberData(nameof(IndexPaths))]
    public void Index_clocked_sequences_match_source(byte opcode, byte input, byte output, byte flags)
    {
        var start = IndexStart(opcode, input);
        var expected = IndexOracle(opcode, start, output, flags);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-04 and TR-CYCLE-001 ac-04.
    /// 6510dtvcore.c JMP and JMP_IND distinguish direct and indirect
    /// jumps. Indirect high-byte reads wrap within the pointer page.
    /// FR-MOS6510-OP-JMP-ABS-001 and TEST-MOS6510-OP-JMP-ABS-001.
    /// FR-MOS6510-OP-JMP-IND-001 and TEST-MOS6510-OP-JMP-IND-001.
    /// </summary>
    public static TheoryData<byte, ushort, ushort> JumpPaths => new()
    {
        { 0x4C, 0x9142, 0 },
        { 0x6C, 0x23FE, 0x23FF },
        { 0x6C, 0x23FF, 0x2300 },
        { 0x6C, 0xFFFF, 0xFF00 }
    };

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Exercise the two jump forms with an independent bus double.
    /// Acceptance: Reject an early transfer and a high byte on the wrong page.
    /// </summary>
    [Theory]
    [MemberData(nameof(JumpPaths))]
    public void Jump_source_assertions_reject_wrong_mocks(byte opcode, ushort operand, ushort highLane)
    {
        var expected = JumpOracle(opcode, operand, highLane);
        var computed = (ushort)((operand / 256 * 256) + ((operand + 1) % 256));
        var mock = JumpOracle(opcode, operand, computed);
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = mock[^1].Cpu });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Clock = mock[^1].Clock + 1 });
        if (opcode == 0x6C)
        {
            var wrongLane = mock[4].Transfer with { Address = (ushort)(computed ^ 0x0100) };
            AssertRejected(expected, mock, 4, mock[4] with { Transfer = wrongLane });
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Execute direct and indirect jumps on the clocked CPU.
    /// Acceptance: Match both pointer reads and the separate target fetch.
    /// </summary>
    [Theory]
    [MemberData(nameof(JumpPaths))]
    public void Jump_clocked_sequences_match_source(byte opcode, ushort operand, ushort highLane)
    {
        var expected = JumpOracle(opcode, operand, highLane);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), NoopStart, expected.Length));
    }

    private static readonly Registers NoopStart = new(0x8000, 0x45, 3, 5, 0xF8, 0xE7);

    private static Gate[] NoopOracle(byte opcode, string path)
    {
        var start = NoopStart;
        var first = Row(7, Read, 0x8000, opcode, start);
        return path switch
        {
            "implied" => [first, Row(8, Read, 0x8001, 0xEA, start), NoopSuccessor(9, 1)],
            "immediate" => [first, Row(8, Read, 0x8001, 0xA5, start), NoopSuccessor(9, 2)],
            "zero" => [first, Row(8, Read, 0x8001, 0x40, start), Row(9, DummyRead, 0x0040, 0x19, start), NoopSuccessor(10, 2)],
            "zero-index" => [first, Row(8, Read, 0x8001, 0x40, start), Row(9, DummyRead, 0x0040, 0x19, start),
                Row(10, DummyRead, 0x0043, 0x81, start), NoopSuccessor(11, 2)],
            "zero-wrap" => [first, Row(8, Read, 0x8001, 0xFE, start), Row(9, DummyRead, 0x00FE, 0x19, start),
                Row(10, DummyRead, 0x0001, 0x81, start), NoopSuccessor(11, 2)],
            "absolute" => [first, Row(8, Read, 0x8001, 0x40, start), Row(9, Read, 0x8002, 0x90, start),
                Row(10, DummyRead, 0x9040, 0x57, start), NoopSuccessor(11, 3)],
            "absolute-index" => [first, Row(8, Read, 0x8001, 0x40, start), Row(9, Read, 0x8002, 0x90, start),
                Row(10, DummyRead, 0x9043, 0x57, start), NoopSuccessor(11, 3)],
            "absolute-cross" => [first, Row(8, Read, 0x8001, 0xFE, start), Row(9, Read, 0x8002, 0x90, start),
                Row(10, DummyRead, 0x9001, 0x19, start), Row(11, DummyRead, 0x9101, 0x57, start), NoopSuccessor(12, 3)],
            "absolute-wrap" => [first, Row(8, Read, 0x8001, 0xFE, start), Row(9, Read, 0x8002, 0xFF, start),
                Row(10, DummyRead, 0xFF01, 0x19, start), Row(11, DummyRead, 0x0001, 0x57, start), NoopSuccessor(12, 3)],
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
    }

    /// <summary>Runs the original scripted no-operation addressing path.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Gate[] ScriptNoop(byte opcode, string path)
    {
        var (length, operand) = path switch
        {
            "implied" => (1, 0xEA),
            "immediate" => (2, 0xA5),
            "zero" or "zero-index" => (2, 0x40),
            "zero-wrap" => (2, 0xFE),
            "absolute" or "absolute-index" => (3, 0x9040),
            "absolute-cross" => (3, 0x90FE),
            "absolute-wrap" => (3, 0xFFFE),
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
        var start = NoopStart;
        List<Gate> gates = [Row(7, Read, 0x8000, opcode, start), Row(8, Read, 0x8001, (byte)operand, start)];
        if (length == 3)
        {
            gates.Add(Row(9, Read, 0x8002, (byte)(operand >> 8), start));
            var address = unchecked((ushort)(operand + (global::System.String.Equals(path, "absolute", global::System.StringComparison.Ordinal) ? 0 : start.X)));
            if (address / 256 != operand / 256)
                gates.Add(Row(10, DummyRead, (ushort)((operand / 256 * 256) + address % 256), 0x19, start));
            gates.Add(Row(7 + gates.Count, DummyRead, address, 0x57, start));
        }
        else if (path.StartsWith("zero", StringComparison.Ordinal))
        {
            gates.Add(Row(9, DummyRead, (ushort)operand, 0x19, start));
            if (!global::System.String.Equals(path, "zero", global::System.StringComparison.Ordinal))
                gates.Add(Row(10, DummyRead, unchecked((byte)(operand + start.X)), 0x81, start));
        }
        gates.Add(NoopSuccessor(7 + gates.Count, length));
        return [.. gates];
    }

    private static Gate NoopSuccessor(long clock, int length)
    {
        var address = (ushort)(NoopStart.Pc + length);
        return Row(clock, Read, address, 0xEA, NoopStart with { Pc = address });
    }

    private static Registers IndexStart(byte opcode, byte value) =>
        opcode is 0xCA or 0xE8 ? Start with { X = value, P = 0x6D } : Start with { Y = value, P = 0x6D };

    private static Gate[] IndexOracle(byte opcode, Registers start, byte output, byte flags)
    {
        var next = start with { Pc = 0x8001, P = flags };
        next = opcode is 0xCA or 0xE8 ? next with { X = output } : next with { Y = output };
        return [Row(7, Read, 0x8000, opcode, start), Row(8, Read, 0x8001, 0xEA, start), Row(9, Read, 0x8001, 0xEA, next)];
    }

    private static Gate[] JumpOracle(byte opcode, ushort operand, ushort highLane)
    {
        var start = NoopStart;
        List<Gate> gates =
        [
            Row(7, Read, 0x8000, opcode, start),
            Row(8, Read, 0x8001, (byte)operand, start),
            Row(9, Read, 0x8002, (byte)(operand >> 8), start)
        ];
        if (opcode == 0x6C)
        {
            gates.Add(Row(10, Read, operand, 0x42, start));
            gates.Add(Row(11, Read, highLane, 0x91, start));
        }
        var target = opcode == 0x6C ? (ushort)0x9142 : operand;
        gates.Add(Row(7 + gates.Count, Read, target, 0xEA, start with { Pc = target }));
        return [.. gates];
    }

    private static BasicBus PrepareReadBus(IEnumerable<Gate> gateInputs)
    {
        var ram = new SimpleRam();
        foreach (var gate in gateInputs)
            ram.Write(gate.Transfer.Address, gate.Transfer.Data);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return bus;
    }

    private static void AssertRejected(Gate[] oracle, Gate[] mock, int index, Gate incorrect)
    {
        var changed = (Gate[])mock.Clone();
        changed[index] = incorrect;
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(oracle, changed));
    }
}
