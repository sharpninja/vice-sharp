using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record ModifyObservation(Observation Cpu, int[] ClosingWriteCounts);
    private sealed record ModifyLeaf(ushort Operand, byte X = 0);

    private static readonly ModifyLeaf[] ModifyAccumulatorLeaves = [new(0x31)];
    private static readonly ModifyLeaf[] ModifyZeroLeaves = [new(0), new(0xFF)];
    private static readonly ModifyLeaf[] ModifyZeroXLeaves = [new(0x30), new(0x30, 2), new(0xFF, 2)];
    private static readonly ModifyLeaf[] ModifyAbsoluteLeaves = [new(0x1250), new(0xFFFE)];
    private static readonly ModifyLeaf[] ModifyAbsoluteXLeaves =
        [new(0x1250), new(0x1250, 2), new(0x12FF, 2), new(0xFFFF, 2)];

    private static readonly (byte Data, byte Carry)[] ModifyVectors =
        [(0, 0), (0, 1), (1, 0), (0x7F, 1), (0x80, 0), (0x80, 1), (0xFF, 0), (0xFF, 1)];

    private static ModifyLeaf[] ModifyLeaves(byte opcode) => (opcode & 0x1F) switch
    {
        0x0A => ModifyAccumulatorLeaves,
        0x06 => ModifyZeroLeaves,
        0x16 => ModifyZeroXLeaves,
        0x0E => ModifyAbsoluteLeaves,
        0x1E => ModifyAbsoluteXLeaves,
        _ => throw new ArgumentOutOfRangeException(nameof(opcode))
    };

    /// <summary>2026-12-19. Enumerate the official accumulator and memory RMW encodings on all board/fetch profiles.</summary>
    public static IEnumerable<object[]> DocumentedModifyCases()
    {
        byte[] families = [0x00, 0x20, 0x40, 0x60, 0xC0, 0xE0];
        byte[] addressing = [0x06, 0x0A, 0x0E, 0x16, 0x1E];
        (string Board, bool Packed, bool Wrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true),
            ("vic20", false, false), ("vic20", false, true),
            ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];

        foreach (var family in families)
        foreach (var mode in addressing)
        {
            if (family >= 0xC0 && mode == 0x0A)
                continue;

            var opcode = (byte)(family | mode);
            for (var leaf = 0; leaf < ModifyLeaves(opcode).Length; leaf++)
            foreach (var (value, carry) in ModifyVectors)
            foreach (var (board, packed, wrap) in profiles)
                yield return [opcode, leaf, value, carry, board, packed, wrap];
        }
    }

    /// <summary>
    /// 2026-12-19. Reject incorrect RMW write kind, order, byte, address
    /// and clock, and incorrect publication of PC or flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(DocumentedModifyCases))]
    public void Modify_comparator_rejects_wrong_write_and_flags(byte opcode, int leaf, byte data, byte carry,
        string board, bool packed, bool wrap)
        => ProveModifyComparator(ExpectedDocumentedModify(opcode, leaf, data, carry, board, packed, wrap));

    /// <summary>2026-12-19. Exercise positive and negative controls for both RMW groups.</summary>
    private static void ProveModifyComparator(ModifyObservation expected)
    {
        var cpu = expected.Cpu;
        CheckModify(expected, expected with { ClosingWriteCounts = [.. expected.ClosingWriteCounts] });
        var last = cpu.Transfers[^1];
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, last] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Data = last.Data ^ 1 }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Address = (ushort)(last.Address ^ 0x100) }] } });
        if (last.Kind == Access.Write)
        {
            Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(2), last, cpu.Transfers[^2]] } });
            Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(2),
                cpu.Transfers[^2] with { Kind = Access.Write }, last] } });
        }
        Reject(expected with { Cpu = cpu with { ClosingClocks = [.. cpu.ClosingClocks.SkipLast(1),
            cpu.ClosingClocks[^1] with { P = (byte)(cpu.ClosingClocks[^1].P ^ 0x80) }] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { A = (byte)(cpu.Completed.A ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Pc = (ushort)(cpu.Completed.Pc ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 1) } } });
        Reject(expected with { ClosingWriteCounts = [.. expected.ClosingWriteCounts.SkipLast(1), expected.ClosingWriteCounts[^1] + 1] });
        return;

        void Reject(ModifyObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckModify(expected, wrong));
    }

    /// <summary>2026-12-19. Bind documented RMW operations to the production clock and bus on VIC-20 and 1541.</summary>
    /// <remarks>
    /// FR-MOS6502-OP-ASL-ACC-001, TEST-MOS6502-OP-ASL-ACC-001.
    /// FR-MOS6502-OP-ASL-ZP-001, TEST-MOS6502-OP-ASL-ZP-001.
    /// FR-MOS6502-OP-ASL-ZPX-001, TEST-MOS6502-OP-ASL-ZPX-001.
    /// FR-MOS6502-OP-ASL-ABS-001, TEST-MOS6502-OP-ASL-ABS-001.
    /// FR-MOS6502-OP-ASL-ABSX-001, TEST-MOS6502-OP-ASL-ABSX-001.
    /// FR-MOS6502-OP-ROL-ACC-001, TEST-MOS6502-OP-ROL-ACC-001.
    /// FR-MOS6502-OP-ROL-ZP-001, TEST-MOS6502-OP-ROL-ZP-001.
    /// FR-MOS6502-OP-ROL-ZPX-001, TEST-MOS6502-OP-ROL-ZPX-001.
    /// FR-MOS6502-OP-ROL-ABS-001, TEST-MOS6502-OP-ROL-ABS-001.
    /// FR-MOS6502-OP-ROL-ABSX-001, TEST-MOS6502-OP-ROL-ABSX-001.
    /// FR-MOS6502-OP-LSR-ACC-001, TEST-MOS6502-OP-LSR-ACC-001.
    /// FR-MOS6502-OP-LSR-ZP-001, TEST-MOS6502-OP-LSR-ZP-001.
    /// FR-MOS6502-OP-LSR-ZPX-001, TEST-MOS6502-OP-LSR-ZPX-001.
    /// FR-MOS6502-OP-LSR-ABS-001, TEST-MOS6502-OP-LSR-ABS-001.
    /// FR-MOS6502-OP-LSR-ABSX-001, TEST-MOS6502-OP-LSR-ABSX-001.
    /// FR-MOS6502-OP-ROR-ACC-001, TEST-MOS6502-OP-ROR-ACC-001.
    /// FR-MOS6502-OP-ROR-ZP-001, TEST-MOS6502-OP-ROR-ZP-001.
    /// FR-MOS6502-OP-ROR-ZPX-001, TEST-MOS6502-OP-ROR-ZPX-001.
    /// FR-MOS6502-OP-ROR-ABS-001, TEST-MOS6502-OP-ROR-ABS-001.
    /// FR-MOS6502-OP-ROR-ABSX-001, TEST-MOS6502-OP-ROR-ABSX-001.
    /// FR-MOS6502-OP-DEC-ZP-001, TEST-MOS6502-OP-DEC-ZP-001.
    /// FR-MOS6502-OP-DEC-ZPX-001, TEST-MOS6502-OP-DEC-ZPX-001.
    /// FR-MOS6502-OP-DEC-ABS-001, TEST-MOS6502-OP-DEC-ABS-001.
    /// FR-MOS6502-OP-DEC-ABSX-001, TEST-MOS6502-OP-DEC-ABSX-001.
    /// FR-MOS6502-OP-INC-ZP-001, TEST-MOS6502-OP-INC-ZP-001.
    /// FR-MOS6502-OP-INC-ZPX-001, TEST-MOS6502-OP-INC-ZPX-001.
    /// FR-MOS6502-OP-INC-ABS-001, TEST-MOS6502-OP-INC-ABS-001.
    /// FR-MOS6502-OP-INC-ABSX-001, TEST-MOS6502-OP-INC-ABSX-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(DocumentedModifyCases))]
    public void Modify_on_shared_board_matches_pinned_Vice(byte opcode, int leaf, byte data, byte carry,
        string board, bool packed, bool wrap)
    {
        var expected = ExpectedDocumentedModify(opcode, leaf, data, carry, board, packed, wrap);
        var sample = new List<int>();
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, sampleTransfers: sample.Add);
        CheckModify(expected, new(actual, [.. sample]));
    }

    private static void CheckModify(ModifyObservation expected, ModifyObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.ClosingWriteCounts, actual.ClosingWriteCounts);
    }

    private static ModifyObservation ExpectedDocumentedModify(byte opcode, int leafIndex, byte data, byte carry,
        string board, bool packed, bool wrap)
    {
        var leaf = ModifyLeaves(opcode)[leafIndex];
        var pc = wrap ? (ushort)0xFFFF : packed ? (ushort)0xE120 : Start;
        var mode = opcode & 0x1F;
        var width = mode is 0x0E or 0x1E ? 3 : 2;
        var acc = mode == 0x0A;
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var result = (opcode & 0xE0) switch
        {
            0x00 => data * 2,
            0x20 => data * 2 + carry,
            0x40 => data / 2,
            0x60 => data / 2 + carry * 128,
            0xC0 => data - 1,
            0xE0 => data + 1,
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        var carryOut = (opcode & 0xE0) switch
        {
            0x00 or 0x20 => data / 128,
            0x40 or 0x60 => data % 2,
            _ => carry
        };
        var resultByte = unchecked((byte)result);
        var status = (byte)(0x6C | carry);
        State opening = new(pc, acc ? data : InitialA, leaf.X, 3, InitialS, status);
        var final = opening with
        {
            Pc = unchecked((ushort)(pc + (acc ? 1 : width))),
            P = WithNz((byte)(0x6C | carryOut), resultByte),
            A = acc ? resultByte : opening.A
        };
        var low = (byte)(leaf.Operand & 0xFF);
        var high = width == 3 ? (byte)(leaf.Operand >> 8) : (byte)0x57;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))]
            : width == 3
                ? [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low),
                    new(3, Access.MappedFetch, unchecked((ushort)(pc + 2)), high)]
                : [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low)];
        if (acc)
            return new(new(fetch, [opening, opening], final), [0, 0]);

        var (target, reads, clocks) = ModifyAddressReads(leaf, mode, data);
        var writeCounts = new int[clocks];
        var closing = Enumerable.Repeat(opening, clocks).ToArray();
        if (!drive)
        {
            writeCounts[^2] = 1;
            closing[^2] = final;
        }
        writeCounts[^1] = drive ? 1 : 2;
        closing[^1] = final;
        Observation cpu = new([.. fetch, .. reads, new(clocks - 1, Access.DummyWrite, target, data),
            new(clocks, Access.Write, target, resultByte)], closing, final);
        return new(cpu, writeCounts);
    }

    private static (ushort Target, Transfer[] Reads, int Clocks) ModifyAddressReads(ModifyLeaf leaf, int mode, byte data)
    {
        const byte discarded = 0xC4;
        var operand = leaf.Operand;
        var byteIndexed = (byte)(operand + leaf.X);
        var indexed = (ushort)(operand + leaf.X);
        return mode switch
        {
            0x06 => (operand, [new(3, Access.Read, operand, data)], 5),
            0x0E => (operand, [new(4, Access.Read, operand, data)], 6),
            0x16 => (byteIndexed, [new(3, Access.DummyRead, operand, discarded), new(4, Access.Read, byteIndexed, data)], 6),
            0x1E => (indexed, [new(4, Access.DummyRead, (ushort)((operand & 0xFF00) | (indexed & 0xFF)), discarded),
                new(5, Access.Read, indexed, data)], 7),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }
}
