using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record ArithmeticVector(byte A, byte Operand, byte P, byte Result, byte Flags);

    /// <summary>
    /// 2026-12-18. Independent pinned VICE vectors, derived from the ADC,
    /// SBC and ARR macros in 6510dtvcore.c:739,885,1521. Each decimal
    /// table covers all four low/high correction pairs.
    /// </summary>
    private static class ArithmeticVectors
    {
        internal static readonly ArithmeticVector[] Adc =
        [
            new(0x00, 0x00, 0x74, 0x00, 0x36), new(0x00, 0xFF, 0x75, 0x00, 0x37),
            new(0x7F, 0x01, 0x74, 0x80, 0xF4), new(0x80, 0x80, 0x74, 0x00, 0x77),
            new(0x80, 0x01, 0x74, 0x81, 0xB4), new(0xFF, 0x01, 0x74, 0x00, 0x37),
            new(0x12, 0x34, 0x7C, 0x46, 0x3C), new(0x09, 0x01, 0x7C, 0x10, 0x3C),
            new(0x90, 0x10, 0x7C, 0x00, 0xBD), new(0x99, 0x01, 0x7C, 0x00, 0xBD),
            new(0x79, 0x00, 0x7D, 0x80, 0xFC), new(0x50, 0x50, 0x7C, 0x00, 0xFD),
            new(0xFF, 0xFF, 0x7D, 0x55, 0xBD), new(0x9A, 0x05, 0x7D, 0x06, 0xBD),
            new(0xFA, 0x05, 0x7D, 0x66, 0x3F), new(0x80, 0x80, 0x7C, 0x60, 0x7F)
        ];
        internal static readonly ArithmeticVector[] Sbc =
        [
            new(0x00, 0x00, 0x75, 0x00, 0x37), new(0x00, 0x00, 0x74, 0xFF, 0xB4),
            new(0x80, 0x01, 0x75, 0x7F, 0x75), new(0x7F, 0xFF, 0x75, 0x80, 0xF4),
            new(0x01, 0x01, 0x74, 0xFF, 0xB4), new(0xFF, 0x00, 0x75, 0xFF, 0xB5),
            new(0x57, 0x23, 0x7D, 0x34, 0x3D), new(0x10, 0x01, 0x7D, 0x09, 0x3D),
            new(0x01, 0x10, 0x7D, 0x91, 0xBC), new(0x00, 0x01, 0x7D, 0x99, 0xBC),
            new(0x00, 0x00, 0x7C, 0x99, 0xBC), new(0x99, 0x99, 0x7D, 0x00, 0x3F),
            new(0x10, 0x0A, 0x7D, 0x00, 0x3D), new(0xF0, 0x0F, 0x7C, 0xEA, 0xBD),
            new(0x0F, 0xF0, 0x7D, 0xBF, 0x3C), new(0x80, 0x01, 0x7D, 0x79, 0x7D)
        ];
        internal static readonly ArithmeticVector[] Arr =
        [
            new(0x00, 0xFF, 0x74, 0x00, 0x36), new(0xFF, 0xFF, 0x75, 0xFF, 0xB5),
            new(0x80, 0xFF, 0x74, 0x40, 0x75), new(0x40, 0xFF, 0x74, 0x20, 0x74),
            new(0xC0, 0xFF, 0x74, 0x60, 0x35), new(0xFF, 0x00, 0x75, 0x80, 0xB4),
            new(0x00, 0xFF, 0x7C, 0x00, 0x3E), new(0x06, 0xFF, 0x7C, 0x09, 0x3C),
            new(0x60, 0xFF, 0x7C, 0x90, 0x7D), new(0x66, 0xFF, 0x7C, 0x99, 0x7D),
            new(0x05, 0xFF, 0x7D, 0x88, 0xBC), new(0x50, 0xFF, 0x7C, 0x88, 0x7D),
            new(0x5F, 0xFF, 0x7D, 0x05, 0xFD), new(0xFF, 0xFF, 0x7D, 0x55, 0xBD),
            new(0xFF, 0x06, 0x7D, 0x89, 0xBC), new(0xFF, 0x60, 0x7C, 0x90, 0x7D)
        ];
    }

    private static IEnumerable<(byte Opcode, string[] Paths, ArithmeticVector[] Vectors)> ArithmeticOpcodes()
    {
        foreach (var (pattern, paths) in LogicCompareGroups.AccumulatorReadLeaves)
        {
            yield return ((byte)(0x60 | pattern), paths, ArithmeticVectors.Adc);
            yield return ((byte)(0xE0 | pattern), paths, ArithmeticVectors.Sbc);
        }
        yield return (0xEB, ImmediateLoadLeaves, ArithmeticVectors.Sbc);
        yield return (0x6B, ImmediateLoadLeaves, ArithmeticVectors.Arr);
    }

    /// <summary>2026-12-18. Bind each arithmetic byte, operand path and source vector on the available board views.</summary>
    public static IEnumerable<object[]> ArithmeticCases()
    {
        foreach (var (opcode, paths, vectors) in ArithmeticOpcodes())
        foreach (var path in paths)
        for (var index = 0; index < vectors.Length; index++)
        {
            yield return [opcode, path, index, "vic20", false];
            yield return [opcode, path, index, "vic20ntsc", false];
            yield return [opcode, path, index, "1541", false];
            if (!path.EndsWith("-fetch-wrap", StringComparison.Ordinal))
            {
                yield return [opcode, path, index, "vic20", true];
                yield return [opcode, path, index, "vic20ntsc", true];
            }
        }
    }

    /// <summary>
    /// 2026-12-18. Test ADC, SBC and ARR ac-mock-controls using the
    /// independent source vectors and corrupting time, data and flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(ArithmeticCases))]
    public void Arithmetic_comparator_rejects_wrong_decimal_results(byte opcode, string path, int index, string board, bool packed)
    {
        var expected = ExpectedArithmetic(opcode, path, index, board, packed);
        var first = expected.Transfers[0];
        CheckNop(expected, expected with { Transfers = [.. expected.Transfers], ClosingClocks = [.. expected.ClosingClocks] });
        Reject(expected with { Transfers = [.. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, first with { Kind = Access.Write }] });
        Reject(expected with { Transfers = [first with { Clock = first.Clock + 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Data = first.Data ^ 0x100 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1)] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1),
            expected.ClosingClocks[^1] with { P = (byte)(expected.ClosingClocks[^1].P ^ 0x40) }] });
        Reject(expected with { Completed = expected.Completed with { A = (byte)(expected.Completed.A ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { Pc = (ushort)(expected.Completed.Pc + 1) } });
        return;

        void Reject(Observation actual) => Assert.ThrowsAny<XunitException>(() => CheckNop(expected, actual));
    }

    /// <summary>
    /// 2026-12-18. Bind source fixtures to the same production addressing and
    /// arithmetic core through all three machine builders.
    /// </summary>
    /// <remarks>
    /// FR-MOS6502-OP-ADC-ABS-001, TEST-MOS6502-OP-ADC-ABS-001.
    /// FR-MOS6502-OP-ADC-ABSX-001, TEST-MOS6502-OP-ADC-ABSX-001.
    /// FR-MOS6502-OP-ADC-ABSY-001, TEST-MOS6502-OP-ADC-ABSY-001.
    /// FR-MOS6502-OP-ADC-IMM-001, TEST-MOS6502-OP-ADC-IMM-001.
    /// FR-MOS6502-OP-ADC-INDX-001, TEST-MOS6502-OP-ADC-INDX-001.
    /// FR-MOS6502-OP-ADC-INDY-001, TEST-MOS6502-OP-ADC-INDY-001.
    /// FR-MOS6502-OP-ADC-ZP-001, TEST-MOS6502-OP-ADC-ZP-001.
    /// FR-MOS6502-OP-ADC-ZPX-001, TEST-MOS6502-OP-ADC-ZPX-001.
    /// FR-MOS6502-OP-SBC-ABS-001, TEST-MOS6502-OP-SBC-ABS-001.
    /// FR-MOS6502-OP-SBC-ABSX-001, TEST-MOS6502-OP-SBC-ABSX-001.
    /// FR-MOS6502-OP-SBC-ABSY-001, TEST-MOS6502-OP-SBC-ABSY-001.
    /// FR-MOS6502-OP-SBC-IMM-001, TEST-MOS6502-OP-SBC-IMM-001.
    /// FR-MOS6502-OP-SBC-INDX-001, TEST-MOS6502-OP-SBC-INDX-001.
    /// FR-MOS6502-OP-SBC-INDY-001, TEST-MOS6502-OP-SBC-INDY-001.
    /// FR-MOS6502-OP-SBC-ZP-001, TEST-MOS6502-OP-SBC-ZP-001.
    /// FR-MOS6502-OP-SBC-ZPX-001, TEST-MOS6502-OP-SBC-ZPX-001.
    /// FR-MOS6502-OP-SBC-IMMEB-001, TEST-MOS6502-OP-SBC-IMMEB-001.
    /// FR-MOS6502-OP-ARR-IMM-001, TEST-MOS6502-OP-ARR-IMM-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(ArithmeticCases))]
    public void Arithmetic_on_shared_board_matches_pinned_Vice(byte opcode, string path, int index, string board, bool packed)
    {
        var expected = ExpectedArithmetic(opcode, path, index, board, packed);
        if (!string.Equals(board, "1541", StringComparison.Ordinal))
        {
            CheckNop(expected, ObserveSourceBoard(expected, board, packed));
            return;
        }

        var callbackClocks = new List<long>();
        var actual = ObserveSourceBoard(expected, board, packed, cpu =>
        {
            var start = cpu.ExecutedCycles;
            var discard = cpu.DiscardDriveOverflowEdge;
            Assert.NotNull(discard);
            cpu.DiscardDriveOverflowEdge = () =>
            {
                callbackClocks.Add(cpu.ExecutedCycles - start);
                discard();
            };
        });
        CheckNop(expected, actual);
        if ((expected.Completed.P & 0x40) == 0)
            Assert.Equal(expected.ClosingClocks.Length, Assert.Single(callbackClocks));
        else
            Assert.Empty(callbackClocks);
    }

    private static Observation ExpectedArithmetic(byte opcode, string path, int index, string board, bool packed)
    {
        var vector = ArithmeticOpcodes().Single(item => item.Opcode == opcode).Vectors[index];
        var source = Expected(path, packed ? "packed" : "mapped", vector.Operand, packed ? (ushort)0xE120 : Start);
        if (string.Equals(board, "1541", StringComparison.Ordinal))
            source = WithDriveTransferClocks(path, source);

        var first = source.Transfers[0];
        Transfer[] transfers = [first with { Data = (first.Data & 0xFFFF00) | opcode }, .. source.Transfers.Skip(1)];
        var opening = source.ClosingClocks[0] with { A = vector.A, P = vector.P };
        return new(transfers, Enumerable.Repeat(opening, source.ClosingClocks.Length).ToArray(),
            opening with { A = vector.Result, P = vector.Flags, Pc = source.Completed.Pc });
    }
}
