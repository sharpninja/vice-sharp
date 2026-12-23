using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record CompoundVector(byte A, byte Status, byte Data, byte Result, byte FinalA, byte FinalStatus);

    /// <summary>2026-12-19. Enumerate each undocumented RMW opcode, address branch, ALU case and stock board fetch profile.</summary>
    public static IEnumerable<object[]> CompoundModifyCases()
    {
        byte[] families = [0x00, 0x20, 0x40, 0x60, 0xC0, 0xE0];
        (byte Mode, StorePath Path)[] addressing =
        [
            (0x03, StorePath.IndirectX), (0x07, StorePath.Zero), (0x0F, StorePath.Absolute),
            (0x13, StorePath.IndirectY), (0x17, StorePath.ZeroX),
            (0x1B, StorePath.AbsoluteY), (0x1F, StorePath.AbsoluteX)
        ];
        (string Board, bool Packed, bool Wrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true),
            ("vic20", false, false), ("vic20", false, true),
            ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];

        foreach (var family in families)
        foreach (var (mode, path) in addressing)
        for (var leaf = 0; leaf < StoreLeaves(path).Length; leaf++)
        foreach (var vector in CompoundVectors(family))
        foreach (var (board, packed, wrap) in profiles)
            yield return [(byte)(family | mode), path.ToString(), leaf, vector.A, vector.Status, vector.Data,
                vector.Result, vector.FinalA, vector.FinalStatus, board, packed, wrap];
    }

    private static IEnumerable<CompoundVector> CompoundVectors(byte family)
    {
        // Reconstruct original RRA and ISB bytes from the independently verified
        // ADC and SBC operands. Both rotate carry paths and invalid BCD digits
        // use the same pinned arithmetic inputs and final flag expectations.
        if (family is 0x60 or 0xE0)
        {
            foreach (var vector in family == 0x60 ? ArithmeticVectors.Adc : ArithmeticVectors.Sbc)
            {
                var data = family == 0x60
                    ? (byte)((vector.Operand << 1) | (vector.P & 1))
                    : unchecked((byte)(vector.Operand - 1));
                var opening = family == 0x60
                    ? (byte)((vector.P & ~1) | (vector.Operand >> 7))
                    : vector.P;
                yield return new(vector.A, opening, data, vector.Operand, vector.Result, vector.Flags);
            }
            yield break;
        }

        (byte A, byte M, byte P)[] values =
        [
            (0, 0, 0x74), (0, 1, 0x75), (0, 0x80, 0x7C), (0xFF, 0, 0x7D),
            (0x80, 0x40, 0x35), (0xFF, 0xFF, 0x3C), (0x01, 0x01, 0x3D),
            (0x7F, 0xFF, 0x74)
        ];
        foreach (var (a, data, status) in values)
        {
            var result = unchecked((byte)(family switch
            {
                0x00 => data * 2,
                0x20 => data * 2 + (status & 1),
                0x40 => data / 2,
                _ => data - 1
            }));
            var finalA = family switch
            {
                0x00 => (byte)(a | result),
                0x20 => (byte)(a & result),
                0x40 => (byte)(a ^ result),
                _ => a
            };
            var carry = family switch
            {
                0x00 or 0x20 => data / 128,
                0x40 => data % 2,
                _ => Convert.ToInt32(a >= result)
            };
            var nz = family == 0xC0 ? unchecked((byte)(a - result)) : finalA;
            yield return new(a, status, data, result, finalA, WithNz((byte)((status & ~1) | carry), nz));
        }
    }

    /// <summary>2026-12-19. Prove the compound RMW comparator detects transfer and closing-clock errors.</summary>
    [Theory]
    [MemberData(nameof(CompoundModifyCases))]
    public void Compound_modify_comparator_rejects_wrong_write_and_flags(byte opcode, string path, int leaf,
        byte a, byte p, byte data, byte result, byte finalA, byte finalP, string board, bool packed, bool wrap)
    {
        var expected = ExpectedCompoundModify(opcode, path, leaf, new(a, p, data, result, finalA, finalP), board, packed, wrap);
        ProveModifyComparator(expected);
    }

    /// <summary>
    /// 2026-12-19. Bind each compound RMW to stock board dispatch through the shared MOS6502 bus.
    /// </summary>
    /// <remarks>
    /// ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order, ac-mock-controls and ac-shared-binding.
    /// FR-MOS6502-OP-SLO-INDX-001, TEST-MOS6502-OP-SLO-INDX-001.
    /// FR-MOS6502-OP-SLO-ZP-001, TEST-MOS6502-OP-SLO-ZP-001.
    /// FR-MOS6502-OP-SLO-ABS-001, TEST-MOS6502-OP-SLO-ABS-001.
    /// FR-MOS6502-OP-SLO-INDY-001, TEST-MOS6502-OP-SLO-INDY-001.
    /// FR-MOS6502-OP-SLO-ZPX-001, TEST-MOS6502-OP-SLO-ZPX-001.
    /// FR-MOS6502-OP-SLO-ABSY-001, TEST-MOS6502-OP-SLO-ABSY-001.
    /// FR-MOS6502-OP-SLO-ABSX-001, TEST-MOS6502-OP-SLO-ABSX-001.
    /// FR-MOS6502-OP-RLA-INDX-001, TEST-MOS6502-OP-RLA-INDX-001.
    /// FR-MOS6502-OP-RLA-ZP-001, TEST-MOS6502-OP-RLA-ZP-001.
    /// FR-MOS6502-OP-RLA-ABS-001, TEST-MOS6502-OP-RLA-ABS-001.
    /// FR-MOS6502-OP-RLA-INDY-001, TEST-MOS6502-OP-RLA-INDY-001.
    /// FR-MOS6502-OP-RLA-ZPX-001, TEST-MOS6502-OP-RLA-ZPX-001.
    /// FR-MOS6502-OP-RLA-ABSY-001, TEST-MOS6502-OP-RLA-ABSY-001.
    /// FR-MOS6502-OP-RLA-ABSX-001, TEST-MOS6502-OP-RLA-ABSX-001.
    /// FR-MOS6502-OP-SRE-INDX-001, TEST-MOS6502-OP-SRE-INDX-001.
    /// FR-MOS6502-OP-SRE-ZP-001, TEST-MOS6502-OP-SRE-ZP-001.
    /// FR-MOS6502-OP-SRE-ABS-001, TEST-MOS6502-OP-SRE-ABS-001.
    /// FR-MOS6502-OP-SRE-INDY-001, TEST-MOS6502-OP-SRE-INDY-001.
    /// FR-MOS6502-OP-SRE-ZPX-001, TEST-MOS6502-OP-SRE-ZPX-001.
    /// FR-MOS6502-OP-SRE-ABSY-001, TEST-MOS6502-OP-SRE-ABSY-001.
    /// FR-MOS6502-OP-SRE-ABSX-001, TEST-MOS6502-OP-SRE-ABSX-001.
    /// FR-MOS6502-OP-RRA-INDX-001, TEST-MOS6502-OP-RRA-INDX-001.
    /// FR-MOS6502-OP-RRA-ZP-001, TEST-MOS6502-OP-RRA-ZP-001.
    /// FR-MOS6502-OP-RRA-ABS-001, TEST-MOS6502-OP-RRA-ABS-001.
    /// FR-MOS6502-OP-RRA-INDY-001, TEST-MOS6502-OP-RRA-INDY-001.
    /// FR-MOS6502-OP-RRA-ZPX-001, TEST-MOS6502-OP-RRA-ZPX-001.
    /// FR-MOS6502-OP-RRA-ABSY-001, TEST-MOS6502-OP-RRA-ABSY-001.
    /// FR-MOS6502-OP-RRA-ABSX-001, TEST-MOS6502-OP-RRA-ABSX-001.
    /// FR-MOS6502-OP-DCP-INDX-001, TEST-MOS6502-OP-DCP-INDX-001.
    /// FR-MOS6502-OP-DCP-ZP-001, TEST-MOS6502-OP-DCP-ZP-001.
    /// FR-MOS6502-OP-DCP-ABS-001, TEST-MOS6502-OP-DCP-ABS-001.
    /// FR-MOS6502-OP-DCP-INDY-001, TEST-MOS6502-OP-DCP-INDY-001.
    /// FR-MOS6502-OP-DCP-ZPX-001, TEST-MOS6502-OP-DCP-ZPX-001.
    /// FR-MOS6502-OP-DCP-ABSY-001, TEST-MOS6502-OP-DCP-ABSY-001.
    /// FR-MOS6502-OP-DCP-ABSX-001, TEST-MOS6502-OP-DCP-ABSX-001.
    /// FR-MOS6502-OP-ISB-INDX-001, TEST-MOS6502-OP-ISB-INDX-001.
    /// FR-MOS6502-OP-ISB-ZP-001, TEST-MOS6502-OP-ISB-ZP-001.
    /// FR-MOS6502-OP-ISB-ABS-001, TEST-MOS6502-OP-ISB-ABS-001.
    /// FR-MOS6502-OP-ISB-INDY-001, TEST-MOS6502-OP-ISB-INDY-001.
    /// FR-MOS6502-OP-ISB-ZPX-001, TEST-MOS6502-OP-ISB-ZPX-001.
    /// FR-MOS6502-OP-ISB-ABSY-001, TEST-MOS6502-OP-ISB-ABSY-001.
    /// FR-MOS6502-OP-ISB-ABSX-001, TEST-MOS6502-OP-ISB-ABSX-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(CompoundModifyCases))]
    public void Compound_modify_on_shared_board_matches_pinned_Vice(byte opcode, string path, int leaf,
        byte a, byte p, byte data, byte result, byte finalA, byte finalP, string board, bool packed, bool wrap)
    {
        var expected = ExpectedCompoundModify(opcode, path, leaf, new(a, p, data, result, finalA, finalP), board, packed, wrap);
        var writeCounts = new List<int>();
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, sampleTransfers: writeCounts.Add);
        CheckModify(expected, new(actual, [.. writeCounts]));
    }

    /// <summary>2026-12-19. Build the expected clock sequence from the pinned compound memory macros.</summary>
    private static ModifyObservation ExpectedCompoundModify(byte opcode, string path, int leafIndex,
        CompoundVector vector, string board, bool packed, bool wrap)
    {
        var mode = Enum.Parse<StorePath>(path);
        var leaf = StoreLeaves(mode)[leafIndex];
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var pc = wrap ? (ushort)0xFFFF : packed ? (ushort)0xE120 : Start;
        var width = mode is StorePath.Absolute or StorePath.AbsoluteX or StorePath.AbsoluteY ? 3 : 2;
        var low = (byte)(leaf.Operand & 0xFF);
        var high = width == 3 ? (byte)(leaf.Operand >> 8) : (byte)0x57;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))]
            : width == 3
                ? [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low),
                    new(3, Access.MappedFetch, unchecked((ushort)(pc + 2)), high)]
                : [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low)];

        var indexX = mode is StorePath.ZeroX or StorePath.AbsoluteX or StorePath.IndirectX ? leaf.Index : (byte)0xB7;
        var indexY = mode is StorePath.AbsoluteY or StorePath.IndirectY ? leaf.Index : (byte)0x91;
        State opening = new(pc, vector.A, indexX, indexY, InitialS, vector.Status);
        var final = opening with { Pc = unchecked((ushort)(pc + width)), A = vector.FinalA, P = vector.FinalStatus };
        var (target, reads, readClock) = CompoundAddressReads(mode, leaf, drive);
        var clocks = readClock + 2;
        var writeCounts = new int[clocks];
        var closing = Enumerable.Repeat(opening, clocks).ToArray();
        if (!drive)
        {
            writeCounts[^2] = 1;
            closing[^2] = final;
        }
        writeCounts[^1] = drive ? 1 : 2;
        closing[^1] = final;
        return new(new([.. fetch, .. reads, new(readClock, Access.Read, target, vector.Data),
            new(clocks - 1, Access.DummyWrite, target, vector.Data), new(clocks, Access.Write, target, vector.Result)],
            closing, final), writeCounts);
    }

    /// <summary>2026-12-19. Model the address reads for 6510dtvcore.c and the drive's 6510core.c.</summary>
    private static (ushort Target, Transfer[] Reads, int DataClock) CompoundAddressReads(StorePath mode, StoreLeaf leaf, bool drive)
    {
        if (mode != StorePath.IndirectX)
        {
            var (_, target, reads, clock) = StoreBody(mode, leaf, 0, drive: false);
            if (mode == StorePath.IndirectY && drive)
                reads[1] = reads[1] with { Clock = 3 };
            return (target, reads, clock);
        }

        // The drive's RMW wrapper dummy-reads before grouping its pointer
        // callbacks. Its ordinary store path instead groups all three callbacks.
        var pointer = unchecked((byte)(leaf.Operand + leaf.Index));
        return (leaf.IndirectBase,
            [new(3, Access.DummyRead, leaf.Operand, 0xC4),
                new(4, Access.Read, pointer, (byte)(leaf.IndirectBase & 0xFF)),
                new(drive ? 4 : 5, Access.Read, unchecked((byte)(pointer + 1)), (byte)(leaf.IndirectBase >> 8))], 6);
    }
}
