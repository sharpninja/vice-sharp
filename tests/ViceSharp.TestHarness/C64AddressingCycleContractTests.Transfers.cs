using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Cover each register-only transfer and the zero, negative and
    /// positive input classes. Only TXS preserves all status bits.
    /// ac-fetch, ac-transfer, ac-flags, ac-successor.
    /// FR-MOS6510-OP-TXA-IMP-001 and TEST-MOS6510-OP-TXA-IMP-001.
    /// FR-MOS6510-OP-TYA-IMP-001 and TEST-MOS6510-OP-TYA-IMP-001.
    /// FR-MOS6510-OP-TXS-IMP-001 and TEST-MOS6510-OP-TXS-IMP-001.
    /// FR-MOS6510-OP-TAY-IMP-001 and TEST-MOS6510-OP-TAY-IMP-001.
    /// FR-MOS6510-OP-TAX-IMP-001 and TEST-MOS6510-OP-TAX-IMP-001.
    /// FR-MOS6510-OP-TSX-IMP-001 and TEST-MOS6510-OP-TSX-IMP-001.
    /// </summary>
    /// <value>The original ordered source-derived theory inputs.</value>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    public static TheoryData<byte, string, string, byte, byte> TransferPaths
    {
        get
        {
            var cases = new TheoryData<byte, string, string, byte, byte>();
            (byte Code, string From, string To)[] transfers =
            [
                (0x8A, "X", "A"), (0x98, "Y", "A"), (0x9A, "X", "S"),
                (0xA8, "A", "Y"), (0xAA, "A", "X"), (0xBA, "S", "X")
            ];
            foreach (var (code, from, to) in transfers)
            {
                cases.Add(code, from, to, 0x00, global::System.String.Equals(to, "S", global::System.StringComparison.Ordinal) ? (byte)0xED : (byte)0x6F);
                cases.Add(code, from, to, 0x7F, global::System.String.Equals(to, "S", global::System.StringComparison.Ordinal) ? (byte)0xED : (byte)0x6D);
                cases.Add(code, from, to, 0x80, 0xED);
            }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Run implied transfers against a register-file test double.
    /// Acceptance: Reject the wrong destination, status or update clock.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="from">The source register name.</param>
    /// <param name="to">The destination register name.</param>
    /// <param name="input">The original input byte.</param>
    /// <param name="status">The initial status byte.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(TransferPaths))]
    public void Transfer_source_assertions_reject_wrong_mocks(byte opcode, string from, string to,
        byte input, byte status)
    {
        var (start, expected) = TransferOracle(opcode, from, to, input, status);
        var mockFile = new Dictionary<string, byte>(global::System.StringComparer.Ordinal)
        {
            ["A"] = start.A, ["X"] = start.X, ["Y"] = start.Y, ["S"] = start.S
        };
        mockFile[to] = mockFile[from];
        var mockFlags = start.P;
        if (!global::System.String.Equals(to, "S", global::System.StringComparison.Ordinal))
        {
            mockFlags &= 0x7D;
            if (mockFile[to] == 0)
                mockFlags |= 2;
            if (mockFile[to] >= 128)
                mockFlags |= 0x80;
        }
        var bus = PrepareReadBus(expected);
        var next = new Registers(0x8001, mockFile["A"], mockFile["X"], mockFile["Y"], mockFile["S"], mockFlags);
        Gate[] mock =
        [
            Row(7, Read, start.Pc, bus.Read(start.Pc), start),
            Row(8, Read, next.Pc, bus.Read(next.Pc), start),
            Row(9, Read, next.Pc, bus.Read(next.Pc), next)
        ];
        Assert.Equal(expected, mock);
        AssertRejected(expected, mock, 1, mock[1] with { Cpu = next });
        AssertRejected(expected, mock, 1, mock[1] with { Transfer = mock[1].Transfer with { Access = DummyRead } });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = start with { Pc = next.Pc } });
        AssertRejected(expected, mock, 2, mock[2] with { Cpu = next with { P = (byte)(mockFlags ^ 0x83) } });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Use case: Bind the implied transfer tests to the clocked CPU.
    /// Acceptance: Match all three gates with an independent bus tap.
    /// </summary>
    [Theory]
    [MemberData(nameof(TransferPaths))]
    public void Transfer_clocked_sequences_match_source(byte opcode, string from, string to,
        byte input, byte status)
    {
        var (start, expected) = TransferOracle(opcode, from, to, input, status);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// 6510dtvcore.c TAX, TAY, TSX, TXA, TXS and TYA apply the
    /// result and advance PC after the second fetch gate.
    /// </summary>
    private static (Registers Start, Gate[] Expected) TransferOracle(byte opcode, string from,
        string to, byte input, byte status)
    {
        var initial = new Registers(0x8000, 0x45, 3, 5, 0xF8, 0xED);
        var start = WithTransferredValue(initial, from, input);
        var end = WithTransferredValue(start, to, input) with { Pc = 0x8001, P = status };
        return (start,
        [
            Row(7, Read, 0x8000, opcode, start),
            Row(8, Read, 0x8001, 0xEA, start),
            Row(9, Read, 0x8001, 0xEA, end)
        ]);
    }

    private static Registers WithTransferredValue(Registers registers, string name, byte input) => name switch
    {
        "A" => registers with { A = input },
        "X" => registers with { X = input },
        "Y" => registers with { Y = input },
        "S" => registers with { S = input },
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };
}
