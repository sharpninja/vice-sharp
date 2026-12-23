using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private enum StorePath { Zero, ZeroX, ZeroY, Absolute, AbsoluteX, AbsoluteY, IndirectX, IndirectY }

    private sealed record StoreLeaf(ushort Operand, byte Index, ushort IndirectBase = 0);
    private sealed record StoreObservation(Observation Cpu, int[] ClosingWriteCounts);

    private static readonly (byte Opcode, StorePath Mode)[] StoreOpcodes =
    [
        (0x81, StorePath.IndirectX), (0x83, StorePath.IndirectX),
        (0x84, StorePath.Zero), (0x85, StorePath.Zero), (0x86, StorePath.Zero), (0x87, StorePath.Zero),
        (0x8C, StorePath.Absolute), (0x8D, StorePath.Absolute), (0x8E, StorePath.Absolute), (0x8F, StorePath.Absolute),
        (0x91, StorePath.IndirectY), (0x93, StorePath.IndirectY),
        (0x94, StorePath.ZeroX), (0x95, StorePath.ZeroX), (0x96, StorePath.ZeroY), (0x97, StorePath.ZeroY),
        (0x99, StorePath.AbsoluteY), (0x9B, StorePath.AbsoluteY), (0x9C, StorePath.AbsoluteX),
        (0x9D, StorePath.AbsoluteX), (0x9E, StorePath.AbsoluteY), (0x9F, StorePath.AbsoluteY)
    ];

    private static readonly StoreLeaf[] StoreZeroLeaves = [new(0, 0), new(0xFF, 0)];
    private static readonly StoreLeaf[] StoreZeroIndexedLeaves = [new(0x62, 0), new(0x62, 2), new(0xFF, 2)];
    private static readonly StoreLeaf[] StoreAbsoluteLeaves = [new(0x1250, 0), new(0xFFFE, 0)];
    private static readonly StoreLeaf[] StoreAbsoluteIndexedLeaves =
        [new(0x127F, 0), new(0x12FB, 2), new(0x12FF, 2), new(0xFFFF, 2)];
    private static readonly StoreLeaf[] StoreIndirectXLeaves =
        [new(0x30, 2, 0x1250), new(0xFC, 5, 0x1234), new(0xFD, 2, 0x12FE)];
    private static readonly StoreLeaf[] StoreIndirectYLeaves =
        [new(0x30, 0, 0x1250), new(0x30, 2, 0x12FA), new(0xFF, 2, 0x12FE), new(0xFE, 2, 0xFFFF)];

    private static StoreLeaf[] StoreLeaves(StorePath mode) => mode switch
    {
        StorePath.Zero => StoreZeroLeaves,
        StorePath.ZeroX or StorePath.ZeroY => StoreZeroIndexedLeaves,
        StorePath.Absolute => StoreAbsoluteLeaves,
        StorePath.AbsoluteX or StorePath.AbsoluteY => StoreAbsoluteIndexedLeaves,
        StorePath.IndirectX => StoreIndirectXLeaves,
        StorePath.IndirectY => StoreIndirectYLeaves,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    /// <summary>2026-12-18. Cross the 22 VICE dispatch entries with value, address and fetch boundaries.</summary>
    public static IEnumerable<object[]> StoreCases()
    {
        (string Board, bool Packed, bool FetchWrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true),
            ("vic20", false, false), ("vic20", false, true),
            ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];
        byte[] seeds = [0, 0xF3];
        foreach (var (opcode, mode) in StoreOpcodes)
        for (var leaf = 0; leaf < StoreLeaves(mode).Length; leaf++)
        foreach (var seed in seeds)
        foreach (var (board, packed, fetchWrap) in profiles)
            yield return [opcode, leaf, seed, board, packed, fetchWrap];
    }

    /// <summary>
    /// 2026-12-18. Reject extra and missing transfers, bad store addresses and bytes,
    /// provisionally wrong reads, early PC publication, and reordered writes.
    /// </summary>
    [Theory]
    [MemberData(nameof(StoreCases))]
    public void Store_comparator_rejects_wrong_writes(byte opcode, int leaf, byte seed, string board, bool packed, bool fetchWrap)
    {
        var expected = ExpectedStore(opcode, leaf, seed, board, packed, fetchWrap);
        CheckStore(expected, expected with { ClosingWriteCounts = [.. expected.ClosingWriteCounts] });
        var trace = expected.Cpu;
        var write = trace.Transfers[^1];
        Reject(expected with { Cpu = trace with { Transfers = [.. trace.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = trace with { Transfers = [.. trace.Transfers, write] } });
        Reject(expected with { Cpu = trace with { Transfers = [.. trace.Transfers.SkipLast(1), write with { Data = write.Data ^ 1 }] } });
        Reject(expected with { Cpu = trace with { Transfers = [.. trace.Transfers.SkipLast(1), write with { Address = (ushort)(write.Address ^ 0x100) }] } });
        Reject(expected with { Cpu = trace with { Transfers = [.. trace.Transfers.SkipLast(1), write with { Clock = write.Clock + 1 }] } });
        Reject(expected with { Cpu = trace with { Transfers = [trace.Transfers[0] with { Kind = Access.Write }, .. trace.Transfers.Skip(1)] } });
        if (trace.Transfers.Length > 2)
            Reject(expected with { Cpu = trace with { Transfers = [trace.Transfers[1], trace.Transfers[0], .. trace.Transfers.Skip(2)] } });
        Reject(expected with { Cpu = trace with { ClosingClocks = [.. trace.ClosingClocks.SkipLast(1),
            trace.ClosingClocks[^1] with { Pc = (ushort)(trace.ClosingClocks[^1].Pc ^ 1) }] } });
        Reject(expected with { Cpu = trace with { Completed = trace.Completed with { P = (byte)(trace.Completed.P ^ 1) } } });
        Reject(expected with { Cpu = trace with { Completed = trace.Completed with { S = (byte)(trace.Completed.S ^ 1) } } });
        Reject(expected with { ClosingWriteCounts = [.. expected.ClosingWriteCounts.SkipLast(1), expected.ClosingWriteCounts[^1] ^ 1] });
        return;

        void Reject(StoreObservation actual) => Assert.ThrowsAny<XunitException>(() => CheckStore(expected, actual));
    }

    /// <summary>2026-12-18. Bind the store fixtures to the machine's CPU and post-clock bus seam.</summary>
    /// <remarks>
    /// FR-MOS6502-OP-STA-INDX-001, TEST-MOS6502-OP-STA-INDX-001.
    /// FR-MOS6502-OP-SAX-INDX-001, TEST-MOS6502-OP-SAX-INDX-001.
    /// FR-MOS6502-OP-STY-ZP-001, TEST-MOS6502-OP-STY-ZP-001.
    /// FR-MOS6502-OP-STA-ZP-001, TEST-MOS6502-OP-STA-ZP-001.
    /// FR-MOS6502-OP-STX-ZP-001, TEST-MOS6502-OP-STX-ZP-001.
    /// FR-MOS6502-OP-SAX-ZP-001, TEST-MOS6502-OP-SAX-ZP-001.
    /// FR-MOS6502-OP-STY-ABS-001, TEST-MOS6502-OP-STY-ABS-001.
    /// FR-MOS6502-OP-STA-ABS-001, TEST-MOS6502-OP-STA-ABS-001.
    /// FR-MOS6502-OP-STX-ABS-001, TEST-MOS6502-OP-STX-ABS-001.
    /// FR-MOS6502-OP-SAX-ABS-001, TEST-MOS6502-OP-SAX-ABS-001.
    /// FR-MOS6502-OP-STA-INDY-001, TEST-MOS6502-OP-STA-INDY-001.
    /// FR-MOS6502-OP-SHA-INDY-001, TEST-MOS6502-OP-SHA-INDY-001.
    /// FR-MOS6502-OP-STY-ZPX-001, TEST-MOS6502-OP-STY-ZPX-001.
    /// FR-MOS6502-OP-STA-ZPX-001, TEST-MOS6502-OP-STA-ZPX-001.
    /// FR-MOS6502-OP-STX-ZPY-001, TEST-MOS6502-OP-STX-ZPY-001.
    /// FR-MOS6502-OP-SAX-ZPY-001, TEST-MOS6502-OP-SAX-ZPY-001.
    /// FR-MOS6502-OP-STA-ABSY-001, TEST-MOS6502-OP-STA-ABSY-001.
    /// FR-MOS6502-OP-SHS-ABSY-001, TEST-MOS6502-OP-SHS-ABSY-001.
    /// FR-MOS6502-OP-SHY-ABSX-001, TEST-MOS6502-OP-SHY-ABSX-001.
    /// FR-MOS6502-OP-STA-ABSX-001, TEST-MOS6502-OP-STA-ABSX-001.
    /// FR-MOS6502-OP-SHX-ABSY-001, TEST-MOS6502-OP-SHX-ABSY-001.
    /// FR-MOS6502-OP-SHA-ABSY-001, TEST-MOS6502-OP-SHA-ABSY-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(StoreCases))]
    public void Store_on_shared_board_matches_pinned_Vice(byte opcode, int leaf, byte seed, string board, bool packed, bool fetchWrap)
    {
        var expected = ExpectedStore(opcode, leaf, seed, board, packed, fetchWrap);
        var samples = new List<int>();
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, sampleTransfers: samples.Add);
        CheckStore(expected, new(actual, [.. samples]));
    }

    private static void CheckStore(StoreObservation expected, StoreObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.ClosingWriteCounts, actual.ClosingWriteCounts);
    }

    /// <summary>
    /// 2026-12-18, ac-store-clock-order and ac-store-address-and-value.
    /// Derive the expected PC and data at the closing boundary from VICE's
    /// separate pre-write and post-write CLK_INC/CLK_ADD paths.
    /// </summary>
    private static StoreObservation ExpectedStore(byte opcode, int leafIndex, byte seed, string board, bool packed, bool fetchWrap)
    {
        var mode = StoreOpcodes.Single(entry => entry.Opcode == opcode).Mode;
        var leaf = StoreLeaves(mode)[leafIndex];
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var width = mode is StorePath.Absolute or StorePath.AbsoluteX or StorePath.AbsoluteY ? 3 : 2;
        var pc = packed ? (ushort)0xE120 : fetchWrap ? (ushort)0xFFFF : Start;
        var next = unchecked((ushort)(pc + width));
        byte x = mode is StorePath.ZeroX or StorePath.AbsoluteX or StorePath.IndirectX ? leaf.Index : (byte)0xB7;
        byte y = mode is StorePath.ZeroY or StorePath.AbsoluteY or StorePath.IndirectY ? leaf.Index : seed;
        State opening = new(pc, seed, x, y, InitialS, InitialP);
        var (baseAddress, target, body, clocks) = StoreBody(mode, leaf, opcode, drive);
        var value = opcode switch
        {
            0x84 or 0x8C or 0x94 or 0x9C => y,
            0x86 or 0x8E or 0x96 or 0x9E => x,
            0x83 or 0x87 or 0x8F or 0x97 or 0x93 or 0x9B or 0x9F => (byte)(seed & x),
            _ => seed
        };
        var masked = opcode is 0x93 or 0x9B or 0x9C or 0x9E or 0x9F;
        var stackAfterStore = opcode == 0x9B ? value : opening.S;
        if (masked)
        {
            value = (byte)(value & ((baseAddress >> 8) + 1));
            if ((baseAddress & 0xFF) + leaf.Index > 0xFF)
                target = (ushort)((target & 0xFF) | (value << 8));
        }

        var low = (byte)(leaf.Operand & 0xFF);
        var high = width == 3 ? (byte)(leaf.Operand >> 8) : (byte)0x57;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))]
            : width == 3
                ? [new(1, Access.MappedFetch, pc, opcode),
                    new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low),
                    new(3, Access.MappedFetch, unchecked((ushort)(pc + 2)), high)]
                : [new(1, Access.MappedFetch, pc, opcode),
                    new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low)];

        var nextPcClock = drive
            ? opcode switch
            {
                0x81 => 6,
                0x8D or 0x99 or 0x9B or 0x9C or 0x9D or 0x9E or 0x9F => 4,
                _ => clocks + 1
            }
            : masked ? clocks + 1 : width + 1;
        var closing = Enumerable.Range(1, clocks)
            .Select(clock => clock >= nextPcClock ? opening with { Pc = next } : opening).ToArray();
        var writeCounts = new int[clocks];
        if (!drive)
            writeCounts[^1] = 1;
        Observation cpu = new([.. fetch, .. body, new(clocks, Access.Write, target, value)],
            closing, opening with { Pc = next, S = stackAfterStore });
        return new(cpu, writeCounts);
    }

    private static (ushort Base, ushort Target, Transfer[] Body, int Clocks) StoreBody(
        StorePath mode, StoreLeaf leaf, byte opcode, bool drive)
    {
        const byte discarded = 0xC4;
        var operand = leaf.Operand;
        var index = leaf.Index;
        switch (mode)
        {
            case StorePath.Zero:
                return (operand, operand, [], 3);
            case StorePath.Absolute:
                return (operand, operand, [], 4);
            case StorePath.ZeroX or StorePath.ZeroY:
                return (operand, unchecked((byte)(operand + index)),
                    [new(drive && opcode != 0x97 ? 4 : 3, Access.DummyRead, operand, discarded)], 4);
            case StorePath.AbsoluteX or StorePath.AbsoluteY:
                return (operand, unchecked((ushort)(operand + index)),
                    [new(4, Access.DummyRead, ProvisionalStoreAddress(operand, index), discarded)], 5);
            case StorePath.IndirectX:
                var pointer = unchecked((byte)(operand + index));
                var low = (byte)(leaf.IndirectBase & 0xFF);
                var high = (byte)(leaf.IndirectBase >> 8);
                return (leaf.IndirectBase, leaf.IndirectBase,
                    [new(drive ? 6 : 3, Access.DummyRead, operand, discarded),
                        new(drive ? 6 : 4, Access.Read, pointer, low),
                        new(drive ? 6 : 5, Access.Read, unchecked((byte)(pointer + 1)), high)], 6);
            case StorePath.IndirectY:
                var address = leaf.IndirectBase;
                return (address, unchecked((ushort)(address + index)),
                    [new(3, Access.Read, operand, (byte)(address & 0xFF)),
                        new(drive ? 3 : 4, Access.Read, unchecked((byte)(operand + 1)), (byte)(address >> 8)),
                        new(5, opcode == 0x93 ? Access.Read : Access.DummyRead, ProvisionalStoreAddress(address, index), discarded)], 6);
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    private static ushort ProvisionalStoreAddress(ushort address, byte index) =>
        (ushort)((address & 0xFF00) | ((address + index) & 0xFF));
}
