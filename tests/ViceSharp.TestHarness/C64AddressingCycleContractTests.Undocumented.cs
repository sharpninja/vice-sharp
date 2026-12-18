using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Pinned LAX commits X at the data gate and A afterwards. LAS
    /// commits A, X and S together after its read.
    /// ac-fetch, ac-address, ac-registers and ac-successor.
    /// FR-MOS6510-OP-LAX-INDX-001 and TEST-MOS6510-OP-LAX-INDX-001.
    /// FR-MOS6510-OP-LAX-ZP-001 and TEST-MOS6510-OP-LAX-ZP-001.
    /// FR-MOS6510-OP-LAX-ABS-001 and TEST-MOS6510-OP-LAX-ABS-001.
    /// FR-MOS6510-OP-LAX-INDY-001 and TEST-MOS6510-OP-LAX-INDY-001.
    /// FR-MOS6510-OP-LAX-ZPY-001 and TEST-MOS6510-OP-LAX-ZPY-001.
    /// FR-MOS6510-OP-LAS-ABSY-001 and TEST-MOS6510-OP-LAS-ABSY-001.
    /// FR-MOS6510-OP-LAX-ABSY-001 and TEST-MOS6510-OP-LAX-ABSY-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte> UndocumentedLoadPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte>();
            Add(0xA3, "indx", "indx-wrap", "indx-high-wrap");
            Add(0xA7, "zp");
            Add(0xAF, "abs");
            Add(0xB3, "indy", "indy-cross", "indy-wrap", "indy-high-wrap");
            Add(0xB7, "zpy", "zpy-wrap");
            Add(0xBF, "absy", "absy-cross", "absy-wrap");
            foreach (var path in new[] { "absy", "absy-cross", "absy-wrap" })
            {
                data.Add(0xBB, path, 0x01, 0x00, 0x6F);
                data.Add(0xBB, path, 0x3F, 0x38, 0x6D);
                data.Add(0xBB, path, 0xF0, 0xF0, 0xED);
            }
            return data;

            void Add(byte opcode, params string[] paths)
            {
                foreach (var path in paths)
                {
                    data.Add(opcode, path, 0x00, 0x00, 0x6F);
                    data.Add(opcode, path, 0x7F, 0x7F, 0x6D);
                    data.Add(opcode, path, 0x80, 0x80, 0xED);
                }
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check the two undocumented loads using the scripted bus.
    /// Acceptance: Reject a wrong intermediate X or an early A/S or flag change.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedLoadPaths))]
    public void UndocumentedLoad_source_assertions_reject_wrong_mocks(byte opcode, string path,
        byte operand, byte result, byte status)
    {
        var expected = UndocumentedLoadOracle(opcode, path, operand, result, status);
        var (mock, value) = ScriptReadPath(path, LogicStart, expected);
        var las = opcode == 0xBB;
        var loaded = las ? (byte)(LogicStart.S & value) : value;
        if (!las)
            mock[^2] = mock[^2] with { Cpu = LogicStart with { X = loaded } };
        var p = (byte)((LogicStart.P & 0x7D) | (loaded == 0 ? 2 : loaded >= 128 ? 0x80 : 0));
        var final = LogicStart with { A = loaded, X = loaded, S = las ? loaded : LogicStart.S,
            P = p, Pc = mock[^1].Transfer.Address };
        mock[^1] = mock[^1] with { Cpu = final };
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Cpu = final });
        var data = mock[^2].Transfer;
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Transfer = data with { Data = (byte)(data.Data ^ 1) } });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = final with { S = (byte)(final.S ^ 1) } });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = final with { X = (byte)(final.X ^ 1) } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute LAX and LAS on the clocked CPU.
    /// Acceptance: Match every physical transfer and register change.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedLoadPaths))]
    public void UndocumentedLoad_clocked_sequences_match_source(byte opcode, string path,
        byte operand, byte result, byte status)
    {
        var expected = UndocumentedLoadOracle(opcode, path, operand, result, status);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), LogicStart, expected.Length));
    }

    private static Gate[] UndocumentedLoadOracle(byte opcode, string path, byte operand, byte result, byte status)
    {
        var las = opcode == 0xBB;
        var closingRead = las ? LogicStart : LogicStart with { X = result };
        var final = LogicStart with { A = result, X = result, S = las ? result : LogicStart.S, P = status };
        return ReadPathOracle(opcode, path, operand, LogicStart, closingRead, final);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-03 and TR-CYCLE-001 ac-04.
    /// Pin independent immediate cases, including all decimal ARR
    /// correction predicates and its different flag sources.
    /// ac-fetch, ac-immediate, ac-result or ARR's mode criteria, and ac-successor.
    /// FR-MOS6510-OP-ANC-IMM0B-001 and TEST-MOS6510-OP-ANC-IMM0B-001.
    /// FR-MOS6510-OP-ANC-IMM2B-001 and TEST-MOS6510-OP-ANC-IMM2B-001.
    /// FR-MOS6510-OP-ASR-IMM-001 and TEST-MOS6510-OP-ASR-IMM-001.
    /// FR-MOS6510-OP-ARR-IMM-001 and TEST-MOS6510-OP-ARR-IMM-001.
    /// FR-MOS6510-OP-SBX-IMM-001 and TEST-MOS6510-OP-SBX-IMM-001.
    /// </summary>
    public static TheoryData<byte, byte, byte, byte, byte, byte, byte> UndocumentedImmediatePaths
    {
        get
        {
            var data = new TheoryData<byte, byte, byte, byte, byte, byte, byte>();
            foreach (byte opcode in new byte[] { 0x0B, 0x2B })
            {
                data.Add(opcode, 0xFF, 0x80, 0x6D, 0x80, 3, 0xED);
                data.Add(opcode, 0xAA, 0x55, 0xED, 0x00, 3, 0x6E);
                data.Add(opcode, 0xFE, 0x7F, 0x6D, 0x7E, 3, 0x6C);
            }
            data.Add(0x4B, 0xFF, 0x01, 0x6C, 0x00, 3, 0x6F);
            data.Add(0x4B, 0xFF, 0xFE, 0xED, 0x7F, 3, 0x6C);
            data.Add(0x4B, 0xFF, 0x81, 0x6C, 0x40, 3, 0x6D);
            data.Add(0xCB, 0xFF, 0x03, 0xED, 0xFF, 0x00, 0x6F);
            data.Add(0xCB, 0x03, 0x04, 0x6C, 0x03, 0xFF, 0xEC);
            data.Add(0xCB, 0x03, 0xFF, 0x6D, 0x03, 0x04, 0x6C);
            data.Add(0xCB, 0xFF, 0x00, 0x6C, 0xFF, 0x03, 0x6D);
            data.Add(0x6B, 0xFF, 0x60, 0x24, 0x30, 3, 0x64);
            data.Add(0x6B, 0x80, 0xFF, 0x25, 0xC0, 3, 0xE5);
            data.Add(0x6B, 0x01, 0x01, 0x24, 0x00, 3, 0x26);
            data.Add(0x6B, 0xFF, 0xC0, 0x24, 0x60, 3, 0x25);
            data.Add(0x6B, 0xFF, 0x04, 0x2C, 0x02, 3, 0x2C);
            data.Add(0x6B, 0x06, 0xFF, 0x2C, 0x09, 3, 0x2C);
            data.Add(0x6B, 0xFF, 0x50, 0x2C, 0x88, 3, 0x6D);
            data.Add(0x6B, 0xFF, 0x66, 0x2C, 0x99, 3, 0x6D);
            data.Add(0x6B, 0xFF, 0x00, 0x2D, 0x80, 3, 0xAC);
            data.Add(0x6B, 0x00, 0xFF, 0x2C, 0x00, 3, 0x2E);
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check undocumented immediate arithmetic against an
    /// independent model with fixed source witnesses.
    /// Acceptance: Preserve the operand gate and reject wrong A, X or flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedImmediatePaths))]
    public void UndocumentedImmediate_source_assertions_reject_wrong_mocks(byte opcode, byte a,
        byte operand, byte p, byte nextA, byte nextX, byte nextP)
    {
        var start = LogicStart with { A = a, P = p };
        var expected = ReadPathOracle(opcode, "imm", operand, start, start, start with { A = nextA, X = nextX, P = nextP });
        var (mock, value) = ScriptReadPath("imm", start, expected);
        var final = ModelUndocumentedImmediate(opcode, value, start) with { Pc = 0x8002 };
        mock[^1] = mock[^1] with { Cpu = final };
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 1, mock[1] with { Cpu = final });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = final with { A = (byte)(final.A ^ 1) } });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = final with { X = (byte)(final.X ^ 1) } });
        foreach (var bit in new[] { 1, 2, 8, 64, 128 })
            AssertRejected(expected, mock, 2, mock[2] with { Cpu = final with { P = (byte)(final.P ^ bit) } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute the immediate opcode fixtures on the clocked CPU.
    /// Acceptance: Match the operand gate and final arithmetic state
    /// for binary, decimal and flag boundary cases.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedImmediatePaths))]
    public void UndocumentedImmediate_clocked_sequences_match_source(byte opcode, byte a,
        byte operand, byte p, byte nextA, byte nextX, byte nextP)
    {
        var start = LogicStart with { A = a, P = p };
        var expected = ReadPathOracle(opcode, "imm", operand, start, start, start with { A = nextA, X = nextX, P = nextP });
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    private static Registers ModelUndocumentedImmediate(byte opcode, byte operand, Registers cpu)
    {
        var masked = cpu.A & operand;
        switch (opcode)
        {
            case 0x0B:
            case 0x2B:
                return cpu with { A = (byte)masked, P = CombinedFlags(cpu.P, masked >= 128, masked) };
            case 0x4B:
                return cpu with { A = (byte)(masked / 2), P = CombinedFlags(cpu.P, masked % 2 == 1, masked / 2) };
            case 0xCB:
                var difference = (cpu.A & cpu.X) - operand;
                var x = (difference + 256) % 256;
                return cpu with { X = (byte)x, P = CombinedFlags(cpu.P, difference >= 0, x) };
            case 0x6B:
                var rotated = masked / 2 + cpu.P % 2 * 128;
                var result = rotated;
                bool carry;
                bool overflow;
                if ((cpu.P & 8) == 0)
                {
                    carry = rotated / 64 % 2 == 1;
                    overflow = carry != (rotated / 32 % 2 == 1);
                }
                else
                {
                    var low = masked % 16;
                    var high = masked / 16;
                    carry = high + high % 2 > 5;
                    overflow = rotated / 64 % 2 != masked / 64 % 2;
                    if (low + low % 2 > 5)
                        result = rotated / 16 * 16 + (rotated + 6) % 16;
                    if (carry)
                        result = (result + 96) % 256;
                }
                var flags = CombinedFlags((byte)(cpu.P & 0xBF), carry, rotated);
                return cpu with { A = (byte)result, P = overflow ? (byte)(flags | 64) : flags };
            default: throw new ArgumentOutOfRangeException(nameof(opcode));
        }
    }
}
