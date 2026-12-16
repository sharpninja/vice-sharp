using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02/ac-03 and TR-CYCLE-001 ac-04.
    /// Check arithmetic witnesses on every ADC and SBC address path,
    /// including the immediate USBC alias and indexed address wraps.
    /// ac-fetch, ac-operand-1/ac-operand-2 as applicable, ac-completion,
    /// ac-binary, ac-decimal-low, ac-decimal-result and the ADC/SBC flag criteria.
    /// FR-MOS6510-OP-ADC-INDX-001 and TEST-MOS6510-OP-ADC-INDX-001.
    /// FR-MOS6510-OP-ADC-ZP-001 and TEST-MOS6510-OP-ADC-ZP-001.
    /// FR-MOS6510-OP-ADC-IMM-001 and TEST-MOS6510-OP-ADC-IMM-001.
    /// FR-MOS6510-OP-ADC-ABS-001 and TEST-MOS6510-OP-ADC-ABS-001.
    /// FR-MOS6510-OP-ADC-INDY-001 and TEST-MOS6510-OP-ADC-INDY-001.
    /// FR-MOS6510-OP-ADC-ZPX-001 and TEST-MOS6510-OP-ADC-ZPX-001.
    /// FR-MOS6510-OP-ADC-ABSY-001 and TEST-MOS6510-OP-ADC-ABSY-001.
    /// FR-MOS6510-OP-ADC-ABSX-001 and TEST-MOS6510-OP-ADC-ABSX-001.
    /// FR-MOS6510-OP-SBC-INDX-001 and TEST-MOS6510-OP-SBC-INDX-001.
    /// FR-MOS6510-OP-SBC-ZP-001 and TEST-MOS6510-OP-SBC-ZP-001.
    /// FR-MOS6510-OP-SBC-IMME9-001 and TEST-MOS6510-OP-SBC-IMME9-001.
    /// FR-MOS6510-OP-SBC-IMMEB-001 and TEST-MOS6510-OP-SBC-IMMEB-001.
    /// FR-MOS6510-OP-SBC-ABS-001 and TEST-MOS6510-OP-SBC-ABS-001.
    /// FR-MOS6510-OP-SBC-INDY-001 and TEST-MOS6510-OP-SBC-INDY-001.
    /// FR-MOS6510-OP-SBC-ZPX-001 and TEST-MOS6510-OP-SBC-ZPX-001.
    /// FR-MOS6510-OP-SBC-ABSY-001 and TEST-MOS6510-OP-SBC-ABSY-001.
    /// FR-MOS6510-OP-SBC-ABSX-001 and TEST-MOS6510-OP-SBC-ABSX-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte, byte> ArithmeticPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte, byte>();
            (byte Code, string Path)[] reads =
            [
                (0x69, "imm"), (0x65, "zp"), (0x75, "zpx"), (0x75, "zpx-wrap"),
                (0x6D, "abs"),
                (0x7D, "absx"), (0x7D, "absx-cross"), (0x7D, "absx-wrap"),
                (0x79, "absy"), (0x79, "absy-cross"), (0x79, "absy-wrap"),
                (0x61, "indx"), (0x61, "indx-wrap"), (0x61, "indx-high-wrap"),
                (0x71, "indy"), (0x71, "indy-cross"), (0x71, "indy-wrap"), (0x71, "indy-high-wrap")
            ];
            foreach (var (code, path) in reads)
            {
                data.Add(code, path, 0x7F, 0x01, 0x24, 0x80, 0xE4);
                data.Add(code, path, 0xFF, 0x00, 0x25, 0x00, 0x27);
                data.Add(code, path, 0x00, 0x0A, 0x2C, 0x10, 0x2C);
                data.Add(code, path, 0x99, 0x01, 0x2C, 0x00, 0xAD);
                AddSubtract((byte)(code + 0x80), path);
            }
            AddSubtract(0xEB, "imm");
            return data;

            void AddSubtract(byte opcode, string path)
            {
                data.Add(opcode, path, 0x80, 0x01, 0x25, 0x7F, 0x65);
                data.Add(opcode, path, 0x00, 0x00, 0x24, 0xFF, 0xA4);
                data.Add(opcode, path, 0x00, 0x00, 0x2C, 0x99, 0xAC);
                data.Add(opcode, path, 0x00, 0x0B, 0x2D, 0x9F, 0xAC);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03 and TR-CYCLE-001 ac-04.
    /// Use case: Verify arithmetic using an independent address and ALU model.
    /// Acceptance: Accept the pinned cases and reject wrong bus and flag samples.
    /// </summary>
    [Theory]
    [MemberData(nameof(ArithmeticPaths))]
    public void Arithmetic_source_assertions_reject_wrong_mocks(byte opcode, string path, byte a,
        byte operand, byte flags, byte expectedA, byte expectedP)
    {
        var start = LogicStart with { A = a, P = flags };
        var expected = ReadPathOracle(opcode, path, operand, start, start, start with { A = expectedA, P = expectedP });
        var (mock, observedOperand) = ScriptReadPath(path, start, expected);
        var (actualA, actualP) = ModelArithmetic(a, observedOperand, flags, subtract: opcode >= 0xE0);
        mock[^1] = mock[^1] with { Cpu = start with { Pc = mock[^1].Transfer.Address, A = actualA, P = actualP } };
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Cpu = mock[^1].Cpu });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = mock[^1].Cpu with { A = (byte)(actualA ^ 1) } });
        foreach (var bit in new[] { 0x01, 0x02, 0x08, 0x40, 0x80 })
            AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = mock[^1].Cpu with { P = (byte)(actualP ^ bit) } });
        for (var i = 0; i < mock.Length; i++)
        {
            var data = mock[i].Transfer;
            AssertRejected(expected, mock, i, mock[i] with { Transfer = data with { Address = (ushort)(data.Address ^ 0x100) } });
            AssertRejected(expected, mock, i, mock[i] with { Transfer = data with { Data = (byte)(data.Data ^ 1) } });
            if (data.Access == DummyRead)
                AssertRejected(expected, mock, i, mock[i] with { Transfer = data with { Access = Read } });
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute the same arithmetic fixtures on the clocked CPU.
    /// Acceptance: Match the source-derived data, flags and transfer order.
    /// </summary>
    [Theory]
    [MemberData(nameof(ArithmeticPaths))]
    public void Arithmetic_clocked_sequences_match_source(byte opcode, string path, byte a,
        byte operand, byte flags, byte expectedA, byte expectedP)
    {
        var start = LogicStart with { A = a, P = flags };
        var expected = ReadPathOracle(opcode, path, operand, start, start, start with { A = expectedA, P = expectedP });
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03. Each case contains 16,384
    /// state tuples for eight accumulator values and all other inputs.
    /// </summary>
    public static IEnumerable<object[]> ArithmeticShards =>
        Enumerable.Range(0, 32).Select(index => new object[] { index * 8 });

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03 and ac-exhaustive-shared-alu.
    /// Use case: Run absolute,Y ADC/SBC across all arithmetic inputs.
    /// Acceptance: Match all 32 model shards, including invalid BCD cases.
    /// </summary>
    [Theory]
    [MemberData(nameof(ArithmeticShards))]
    public void Arithmetic_clocked_exhaustive_matrix_matches_source(int start) =>
        Assert.Equal(PackMockArithmeticShard(start), PackClockedArithmeticShard(start));

    private static byte[] PackClockedArithmeticShard(int start)
    {
        var ram = new SimpleRam();
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        ram.LoadRom(0x8000, [0x79, 0x00, 0x43, 0xEA]);
        var cpu = new Mos6502(bus);
        return PackArithmeticShard(start, (a, operand, p, subtract) =>
        {
            ram.Write(0x8000, subtract ? (byte)0xF9 : (byte)0x79);
            ram.Write(0x4300, operand);
            cpu.PC = 0x8000;
            cpu.A = a;
            cpu.Y = 0;
            cpu.P = p;
            var engine = new Mos6502.CycleExecution(cpu);
            for (var cycle = 0; cycle < 5; cycle++)
                engine.Tick();
            return (cpu.A, cpu.P);
        });
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03. Integer and digit arithmetic
    /// model of the pinned NMOS ADC/SBC macros. Its exhaustive output is
    /// independently checked against the retained native RAM matrices.
    /// </summary>
    private static (byte A, byte P) ModelArithmetic(byte a, byte operand, byte p, bool subtract)
    {
        var carry = p % 2;
        var borrow = 1 - carry;
        var binary = subtract ? a - operand - borrow : a + operand + carry;
        var decimalMode = (p & 8) != 0;
        var result = binary;
        var flagValue = binary;
        var carryOut = subtract ? binary >= 0 : binary >= 256;
        if (decimalMode)
        {
            if (subtract)
            {
                var units = a % 16 - operand % 16 - borrow;
                var tens = a / 16 - operand / 16;
                if (units < 0)
                {
                    units += 10;
                    tens--;
                }
                if (tens < 0)
                    tens += 10;
                result = tens * 16 + (units + 16) % 16;
            }
            else
            {
                var units = a % 16 + operand % 16 + carry;
                var tens = a / 16 + operand / 16;
                if (units >= 10)
                {
                    units += 6;
                    tens++;
                }
                flagValue = tens * 16 + units % 16;
                carryOut = tens >= 10;
                result = flagValue + (carryOut ? 96 : 0);
            }
        }
        var aNegative = a >= 128;
        var operandNegative = operand >= 128;
        var negative = unchecked((byte)flagValue) >= 128;
        var overflow = (subtract ? aNegative != operandNegative : aNegative == operandNegative) &&
            aNegative != negative;
        var status = (p & 0x3C) | (carryOut ? 1 : 0) | (binary % 256 == 0 ? 2 : 0) |
            (overflow ? 0x40 : 0) | (negative ? 0x80 : 0);
        return (unchecked((byte)result), (byte)status);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-03. Pack eight accumulators
    /// in the retained stock VICE RAM order, including PHP's set B bit.
    /// </summary>
    private static byte[] PackMockArithmeticShard(int start) => PackArithmeticShard(start, ModelArithmetic);

    private static byte[] PackArithmeticShard(int start, Func<byte, byte, byte, bool, (byte A, byte P)> evaluate)
    {
        var data = new byte[32768];
        var offset = 0;
        for (var a = start; a < start + 8; a++)
        {
            for (var operation = 0; operation < 2; operation++)
            {
                for (var mode = 0; mode < 2; mode++)
                {
                    for (var carry = 0; carry < 2; carry++)
                    {
                        for (var operand = 0; operand < 256; operand++)
                        {
                            var (result, flags) = evaluate((byte)a, (byte)operand, (byte)(0x24 | mode * 8 | carry),
                                operation == 1);
                            data[offset + operand] = result;
                            data[offset + 256 + operand] = (byte)(flags | 0x10);
                        }
                        offset += 512;
                    }
                }
            }
        }
        return data;
    }
}
