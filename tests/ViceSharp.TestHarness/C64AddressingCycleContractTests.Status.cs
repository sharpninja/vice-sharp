using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Independent witnesses for clearing and setting individual flags.
    /// ac-fetch, ac-flag and ac-successor.
    /// FR-MOS6510-OP-CLC-IMP-001 and TEST-MOS6510-OP-CLC-IMP-001.
    /// FR-MOS6510-OP-SEC-IMP-001 and TEST-MOS6510-OP-SEC-IMP-001.
    /// FR-MOS6510-OP-CLV-IMP-001 and TEST-MOS6510-OP-CLV-IMP-001.
    /// FR-MOS6510-OP-CLD-IMP-001 and TEST-MOS6510-OP-CLD-IMP-001.
    /// FR-MOS6510-OP-SED-IMP-001 and TEST-MOS6510-OP-SED-IMP-001.
    /// </summary>
    public static TheoryData<byte, byte, byte> SimpleStatusPaths => new()
    {
        { 0x18, 0xFF, 0xFE }, { 0x18, 0xA4, 0xA4 },
        { 0x38, 0xA4, 0xA5 }, { 0x38, 0xFF, 0xFF },
        { 0xB8, 0xFF, 0xBF }, { 0xB8, 0xA4, 0xA4 },
        { 0xD8, 0xFF, 0xF7 }, { 0xD8, 0xA4, 0xA4 },
        { 0xF8, 0xA4, 0xAC }, { 0xF8, 0xFF, 0xFF }
    };

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check C, D and V controls against a register mock.
    /// Acceptance: Preserve all unrelated bits and change the selected
    /// bit only after the second closing fetch gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(SimpleStatusPaths))]
    public void Status_source_assertions_reject_wrong_mocks(byte opcode, byte initial, byte next)
    {
        var (start, expected) = StatusOracle(opcode, initial, next);
        var mask = opcode switch
        {
            0x18 or 0x38 => 1,
            0xD8 or 0xF8 => 8,
            0xB8 => 64,
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        var set = opcode is 0x38 or 0xF8;
        var index = (int)Math.Log2(mask);
        var flags = new System.Collections.BitArray(new[] { initial }) { [index] = set };
        var staged = new byte[1];
        flags.CopyTo(staged, 0);
        var bus = PrepareReadBus(expected);
        var committed = start with { Pc = 0x8001, P = staged[0] };
        Gate[] mock =
        [
            Row(7, Read, 0x8000, bus.Read(0x8000), start),
            Row(8, Read, 0x8001, bus.Read(0x8001), start),
            Row(9, Read, 0x8001, bus.Read(0x8001), committed)
        ];
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 1, mock[1] with { Cpu = committed });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = committed with { P = (byte)(staged[0] ^ mask) } });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = committed with { P = (byte)(staged[0] ^ 4) } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute single-flag instructions on the clocked CPU.
    /// Acceptance: Match the two fetch rows and the committed successor.
    /// </summary>
    [Theory]
    [MemberData(nameof(SimpleStatusPaths))]
    public void Status_clocked_sequences_match_source(byte opcode, byte initial, byte next)
    {
        var (start, expected) = StatusOracle(opcode, initial, next);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. BIT takes N and V from the
    /// observed operand and Z from the masked accumulator result.
    /// ac-fetch, ac-operand, ac-bit-flags and ac-successor.
    /// FR-MOS6510-OP-BIT-ZP-001 and TEST-MOS6510-OP-BIT-ZP-001.
    /// FR-MOS6510-OP-BIT-ABS-001 and TEST-MOS6510-OP-BIT-ABS-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte> BitPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte>();
            foreach (var (opcode, path) in new (byte, string)[] { (0x24, "zp"), (0x2C, "abs") })
            {
                data.Add(opcode, path, 0x00, 0xC0, 0x3D, 0xFF);
                data.Add(opcode, path, 0x40, 0x40, 0xBD, 0x7D);
                data.Add(opcode, path, 0x01, 0x80, 0x7F, 0xBF);
                data.Add(opcode, path, 0x01, 0x01, 0xFF, 0x3D);
                data.Add(opcode, path, 0x80, 0x80, 0x3C, 0xBC);
                data.Add(opcode, path, 0x80, 0x40, 0x3C, 0x7E);
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Run independent BIT memory and flag controls.
    /// Acceptance: Require one data read with unchanged operand-gate
    /// state and verify N, V and Z independently at the successor.
    /// </summary>
    [Theory]
    [MemberData(nameof(BitPaths))]
    public void Bit_source_assertions_reject_wrong_mocks(byte opcode, string path, byte a, byte operand,
        byte initial, byte next)
    {
        var start = LogicStart with { A = a, P = initial };
        var expected = ReadPathOracle(opcode, path, operand, start, start, start with { P = next });
        var (mock, data) = ScriptReadPath(path, start, expected);
        var p = (initial & 0x3D) + 128 * (data / 128) + 64 * (data / 64 % 2) + ((a & data) == 0 ? 2 : 0);
        var committed = start with { Pc = mock[^1].Transfer.Address, P = (byte)p };
        mock[^1] = mock[^1] with { Cpu = committed };
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Cpu = committed });
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Transfer = mock[^2].Transfer with { Access = DummyRead } });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = committed with { A = (byte)(a ^ 1) } });
        foreach (var bit in new[] { 1, 2, 64, 128 })
            AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = committed with { P = (byte)(p ^ bit) } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute both BIT addressing forms on the clocked CPU.
    /// Acceptance: Match the separate operand read and successor flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(BitPaths))]
    public void Bit_clocked_sequences_match_source(byte opcode, string path, byte a, byte operand,
        byte initial, byte next)
    {
        var start = LogicStart with { A = a, P = initial };
        var expected = ReadPathOracle(opcode, path, operand, start, start, start with { P = next });
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    private static (Registers Start, Gate[] Expected) StatusOracle(byte opcode, byte initial, byte next)
    {
        var start = LogicStart with { P = initial };
        return (start,
        [
            Row(7, Read, 0x8000, opcode, start),
            Row(8, Read, 0x8001, 0xEA, start),
            Row(9, Read, 0x8001, 0xEA, start with { Pc = 0x8001, P = next })
        ]);
    }
}
