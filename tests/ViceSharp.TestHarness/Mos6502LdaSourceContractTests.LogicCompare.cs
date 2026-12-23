using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private enum ReadOperation { Or, And, Xor, CompareA, CompareX, CompareY, Bit }

    private static readonly (ReadOperation Operation, byte Prefix)[] AccumulatorReadGroups =
    [
        (ReadOperation.Or, 0x00), (ReadOperation.And, 0x20),
        (ReadOperation.Xor, 0x40), (ReadOperation.CompareA, 0xC0)
    ];

    // Initialize the dispatch rows on first use, after the shared addressing
    // leaves in the outer partial class have been initialized.
    private static class LogicCompareGroups
    {
        internal static readonly (byte LowPattern, string[] Paths)[] AccumulatorReadLeaves =
        [
            (0x09, ImmediateLoadLeaves), (0x05, ZeroPageLoadLeaves), (0x15, ZeroPageIndexLoadLeaves),
            (0x0D, AbsoluteLoadLeaves), (0x1D, AbsoluteXLoadLeaves), (0x19, AbsoluteYLoadLeaves),
            (0x01, IndirectXLoadLeaves), (0x11, IndirectYLoadLeaves)
        ];

        internal static readonly (ReadOperation Operation, byte Opcode, string[] Paths)[] OtherReadGroups =
        [
            (ReadOperation.CompareX, 0xE0, ImmediateLoadLeaves), (ReadOperation.CompareX, 0xE4, ZeroPageLoadLeaves),
            (ReadOperation.CompareX, 0xEC, AbsoluteLoadLeaves), (ReadOperation.CompareY, 0xC0, ImmediateLoadLeaves),
            (ReadOperation.CompareY, 0xC4, ZeroPageLoadLeaves), (ReadOperation.CompareY, 0xCC, AbsoluteLoadLeaves),
            (ReadOperation.Bit, 0x24, ZeroPageLoadLeaves), (ReadOperation.Bit, 0x2C, AbsoluteLoadLeaves)
        ];
    }

    private static readonly (byte Register, byte Data)[] AluInputs =
        [(0, 0), (0, 0xFF), (0, 0x80), (0xFF, 0), (0x81, 0x81), (0x55, 0x40)];

    private static readonly (byte Register, byte Data)[] BitInputs =
        [(0, 0x01), (1, 0x01), (0, 0x41), (1, 0x41), (0, 0x81), (1, 0x81), (0, 0xC1), (1, 0xC1)];

    private static IEnumerable<(ReadOperation Operation, byte Opcode, string[] Paths)> LogicCompareOpcodes()
    {
        foreach (var (operation, prefix) in AccumulatorReadGroups)
        foreach (var (pattern, paths) in LogicCompareGroups.AccumulatorReadLeaves)
            yield return (operation, (byte)(prefix | pattern), paths);

        foreach (var group in LogicCompareGroups.OtherReadGroups)
            yield return group;
    }

    /// <summary>
    /// 2026-12-18. Enumerate each of the forty source dispatch bytes and
    /// its addressing, result and board-specific fetch leaves.
    /// </summary>
    public static IEnumerable<object[]> LogicCompareCases()
    {
        foreach (var (operation, opcode, paths) in LogicCompareOpcodes())
        foreach (var path in paths)
        foreach (var (initial, data) in operation == ReadOperation.Bit ? BitInputs : AluInputs)
        {
            yield return [opcode, path, initial, data, "vic20", false];
            yield return [opcode, path, initial, data, "vic20ntsc", false];
            yield return [opcode, path, initial, data, "1541", false];
            if (!path.EndsWith("-fetch-wrap", StringComparison.Ordinal))
            {
                yield return [opcode, path, initial, data, "vic20", true];
                yield return [opcode, path, initial, data, "vic20ntsc", true];
            }
        }
    }

    /// <summary>
    /// 2026-12-18, ac-mock-controls for the mapped logic, compare and BIT
    /// requirements. Reject incorrect, missing and reordered observations.
    /// </summary>
    [Theory]
    [MemberData(nameof(LogicCompareCases))]
    public void Logic_compare_comparator_rejects_invalid_clock_and_bus_traces(
        byte opcode, string path, byte initial, byte data, string board, bool packed)
    {
        var expected = ExpectedLogicCompare(opcode, path, initial, data, board, packed);
        CheckNop(expected, expected with { Transfers = [.. expected.Transfers], ClosingClocks = [.. expected.ClosingClocks] });
        var first = expected.Transfers[0];
        var last = expected.ClosingClocks[^1];
        Reject(expected with { Transfers = [.. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, first with { Kind = Access.Write }] });
        Reject(expected with { Transfers = [first with { Clock = first.Clock + 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Data = first.Data ^ 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Address = (ushort)(first.Address + 1) }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), last with { P = (byte)(last.P ^ 0x80) }] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), last with { A = (byte)(last.A ^ 1) }] });
        Reject(expected with { Completed = expected.Completed with { Pc = (ushort)(expected.Completed.Pc + 1) } });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 1) } });
        if (expected.Transfers.Length > 1)
            Reject(expected with { Transfers = [expected.Transfers[1], first, .. expected.Transfers.Skip(2)] });
        return;

        void Reject(Observation actual) => Assert.ThrowsAny<XunitException>(() => CheckNop(expected, actual));
    }

    /// <summary>
    /// 2026-12-18, ac-shared-binding for ORA, AND, EOR, CMP, CPX, CPY and
    /// BIT. Bind the source cases to the real board and shared CPU.
    /// </summary>
    /// <remarks>
    /// FR-MOS6502-OP-AND-ABS-001, TEST-MOS6502-OP-AND-ABS-001.
    /// FR-MOS6502-OP-AND-ABSX-001, TEST-MOS6502-OP-AND-ABSX-001.
    /// FR-MOS6502-OP-AND-ABSY-001, TEST-MOS6502-OP-AND-ABSY-001.
    /// FR-MOS6502-OP-AND-IMM-001, TEST-MOS6502-OP-AND-IMM-001.
    /// FR-MOS6502-OP-AND-INDX-001, TEST-MOS6502-OP-AND-INDX-001.
    /// FR-MOS6502-OP-AND-INDY-001, TEST-MOS6502-OP-AND-INDY-001.
    /// FR-MOS6502-OP-AND-ZP-001, TEST-MOS6502-OP-AND-ZP-001.
    /// FR-MOS6502-OP-AND-ZPX-001, TEST-MOS6502-OP-AND-ZPX-001.
    /// FR-MOS6502-OP-CMP-ABS-001, TEST-MOS6502-OP-CMP-ABS-001.
    /// FR-MOS6502-OP-CMP-ABSX-001, TEST-MOS6502-OP-CMP-ABSX-001.
    /// FR-MOS6502-OP-CMP-ABSY-001, TEST-MOS6502-OP-CMP-ABSY-001.
    /// FR-MOS6502-OP-CMP-IMM-001, TEST-MOS6502-OP-CMP-IMM-001.
    /// FR-MOS6502-OP-CMP-INDX-001, TEST-MOS6502-OP-CMP-INDX-001.
    /// FR-MOS6502-OP-CMP-INDY-001, TEST-MOS6502-OP-CMP-INDY-001.
    /// FR-MOS6502-OP-CMP-ZP-001, TEST-MOS6502-OP-CMP-ZP-001.
    /// FR-MOS6502-OP-CMP-ZPX-001, TEST-MOS6502-OP-CMP-ZPX-001.
    /// FR-MOS6502-OP-EOR-ABS-001, TEST-MOS6502-OP-EOR-ABS-001.
    /// FR-MOS6502-OP-EOR-ABSX-001, TEST-MOS6502-OP-EOR-ABSX-001.
    /// FR-MOS6502-OP-EOR-ABSY-001, TEST-MOS6502-OP-EOR-ABSY-001.
    /// FR-MOS6502-OP-EOR-IMM-001, TEST-MOS6502-OP-EOR-IMM-001.
    /// FR-MOS6502-OP-EOR-INDX-001, TEST-MOS6502-OP-EOR-INDX-001.
    /// FR-MOS6502-OP-EOR-INDY-001, TEST-MOS6502-OP-EOR-INDY-001.
    /// FR-MOS6502-OP-EOR-ZP-001, TEST-MOS6502-OP-EOR-ZP-001.
    /// FR-MOS6502-OP-EOR-ZPX-001, TEST-MOS6502-OP-EOR-ZPX-001.
    /// FR-MOS6502-OP-ORA-ABS-001, TEST-MOS6502-OP-ORA-ABS-001.
    /// FR-MOS6502-OP-ORA-ABSX-001, TEST-MOS6502-OP-ORA-ABSX-001.
    /// FR-MOS6502-OP-ORA-ABSY-001, TEST-MOS6502-OP-ORA-ABSY-001.
    /// FR-MOS6502-OP-ORA-IMM-001, TEST-MOS6502-OP-ORA-IMM-001.
    /// FR-MOS6502-OP-ORA-INDX-001, TEST-MOS6502-OP-ORA-INDX-001.
    /// FR-MOS6502-OP-ORA-INDY-001, TEST-MOS6502-OP-ORA-INDY-001.
    /// FR-MOS6502-OP-ORA-ZP-001, TEST-MOS6502-OP-ORA-ZP-001.
    /// FR-MOS6502-OP-ORA-ZPX-001, TEST-MOS6502-OP-ORA-ZPX-001.
    /// FR-MOS6502-OP-BIT-ABS-001, TEST-MOS6502-OP-BIT-ABS-001.
    /// FR-MOS6502-OP-BIT-ZP-001, TEST-MOS6502-OP-BIT-ZP-001.
    /// FR-MOS6502-OP-CPX-ABS-001, TEST-MOS6502-OP-CPX-ABS-001.
    /// FR-MOS6502-OP-CPX-IMM-001, TEST-MOS6502-OP-CPX-IMM-001.
    /// FR-MOS6502-OP-CPX-ZP-001, TEST-MOS6502-OP-CPX-ZP-001.
    /// FR-MOS6502-OP-CPY-ABS-001, TEST-MOS6502-OP-CPY-ABS-001.
    /// FR-MOS6502-OP-CPY-IMM-001, TEST-MOS6502-OP-CPY-IMM-001.
    /// FR-MOS6502-OP-CPY-ZP-001, TEST-MOS6502-OP-CPY-ZP-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(LogicCompareCases))]
    public void Logic_compare_on_shared_board_matches_pinned_Vice(
        byte opcode, string path, byte initial, byte data, string board, bool packed)
    {
        var expected = ExpectedLogicCompare(opcode, path, initial, data, board, packed);
        if (opcode is not (0x24 or 0x2C) || !string.Equals(board, "1541", StringComparison.Ordinal))
        {
            CheckNop(expected, ObserveSourceBoard(expected, board, packed));
            return;
        }

        var callbacks = 0;
        var actual = ObserveSourceBoard(expected, board, packed, cpu =>
        {
            var discard = cpu.DiscardDriveOverflowEdge;
            Assert.NotNull(discard);
            cpu.DiscardDriveOverflowEdge = () =>
            {
                callbacks++;
                discard();
            };
        });
        CheckNop(expected, actual);
        Assert.Equal((data & 0x40) == 0 ? 1 : 0, callbacks);
    }

    /// <summary>
    /// 2026-12-18, ac-register-clock-order. The VIC-20 assembles the operand
    /// before the effect. The drive applies memory-form logic and compare
    /// effects before CLK_ADD but BIT after its final clock.
    /// </summary>
    private static Observation ExpectedLogicCompare(byte opcode, string path, byte initial, byte data, string board, bool packed)
    {
        var operation = LogicCompareOpcodes().Single(item => item.Opcode == opcode).Operation;
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var source = Expected(path, packed ? "packed" : "mapped", data, packed ? (ushort)0xE120 : Start);
        if (drive)
            source = WithDriveTransferClocks(path, source);

        var first = source.Transfers[0];
        Transfer[] transfers = [first with { Data = (first.Data & 0xFFFF00) | opcode }, .. source.Transfers.Skip(1)];
        var opening = source.ClosingClocks[0];
        opening = operation switch
        {
            ReadOperation.CompareX => opening with { X = initial },
            ReadOperation.CompareY => opening with { Y = initial },
            _ => opening with { A = initial }
        };
        var result = operation switch
        {
            ReadOperation.Or => LogicResult(opening, (byte)(initial | data)),
            ReadOperation.And => LogicResult(opening, (byte)(initial & data)),
            ReadOperation.Xor => LogicResult(opening, (byte)(initial ^ data)),
            ReadOperation.Bit => opening with { P = (byte)((opening.P & 0x3D) | (data & 0xC0) | ((initial & data) == 0 ? 2 : 0)) },
            _ => opening with { P = CompareResult(opening.P, initial, data) }
        };
        var clocks = Enumerable.Repeat(opening, source.ClosingClocks.Length).ToArray();
        if (drive && operation != ReadOperation.Bit && !path.StartsWith("immediate", StringComparison.Ordinal))
        {
            for (var i = transfers[^1].Clock - 1; i < clocks.Length; i++)
                clocks[i] = result;
        }
        return new(transfers, clocks, result with { Pc = source.Completed.Pc });
    }

    private static State LogicResult(State opening, byte result) =>
        opening with { A = result, P = (byte)((opening.P & 0x7D) | (result == 0 ? 2 : 0) | (result & 0x80)) };

    private static byte CompareResult(byte flags, byte register, byte value)
    {
        var result = unchecked((byte)(register - value));
        return (byte)((flags & 0x7C) | (register >= value ? 1 : 0) | (result == 0 ? 2 : 0) | (result & 0x80));
    }
}
