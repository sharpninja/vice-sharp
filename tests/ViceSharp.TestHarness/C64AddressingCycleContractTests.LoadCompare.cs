using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Exercise the LDA, LDX, LDY, CMP, CPX and CPY bytes.
    /// Source anchors are the 6510dtvcore.c LD, CP and GET_* macros.
    /// ac-fetch, ac-operand-1 through ac-operand-3 as applicable,
    /// ac-load/ac-flags or ac-compare, and ac-successor.
    /// FR-MOS6510-OP-LDY-IMM-001 and TEST-MOS6510-OP-LDY-IMM-001.
    /// FR-MOS6510-OP-LDA-INDX-001 and TEST-MOS6510-OP-LDA-INDX-001.
    /// FR-MOS6510-OP-LDY-ZP-001 and TEST-MOS6510-OP-LDY-ZP-001.
    /// FR-MOS6510-OP-LDA-ZP-001 and TEST-MOS6510-OP-LDA-ZP-001.
    /// FR-MOS6510-OP-LDX-ZP-001 and TEST-MOS6510-OP-LDX-ZP-001.
    /// FR-MOS6510-OP-LDA-INDY-001 and TEST-MOS6510-OP-LDA-INDY-001.
    /// FR-MOS6510-OP-LDY-ZPX-001 and TEST-MOS6510-OP-LDY-ZPX-001.
    /// FR-MOS6510-OP-LDA-ZPX-001 and TEST-MOS6510-OP-LDA-ZPX-001.
    /// FR-MOS6510-OP-LDX-ZPY-001 and TEST-MOS6510-OP-LDX-ZPY-001.
    /// FR-MOS6510-OP-CPY-IMM-001 and TEST-MOS6510-OP-CPY-IMM-001.
    /// FR-MOS6510-OP-CMP-INDX-001 and TEST-MOS6510-OP-CMP-INDX-001.
    /// FR-MOS6510-OP-CPY-ZP-001 and TEST-MOS6510-OP-CPY-ZP-001.
    /// FR-MOS6510-OP-CMP-ZP-001 and TEST-MOS6510-OP-CMP-ZP-001.
    /// FR-MOS6510-OP-CMP-IMM-001 and TEST-MOS6510-OP-CMP-IMM-001.
    /// FR-MOS6510-OP-CMP-INDY-001 and TEST-MOS6510-OP-CMP-INDY-001.
    /// FR-MOS6510-OP-CMP-ZPX-001 and TEST-MOS6510-OP-CMP-ZPX-001.
    /// FR-MOS6510-OP-CPX-IMM-001 and TEST-MOS6510-OP-CPX-IMM-001.
    /// FR-MOS6510-OP-CPX-ZP-001 and TEST-MOS6510-OP-CPX-ZP-001.
    /// FR-MOS6510-OP-LDX-IMM-001 and TEST-MOS6510-OP-LDX-IMM-001.
    /// FR-MOS6510-OP-LDA-IMM-001 and TEST-MOS6510-OP-LDA-IMM-001.
    /// FR-MOS6510-OP-LDY-ABS-001 and TEST-MOS6510-OP-LDY-ABS-001.
    /// FR-MOS6510-OP-LDA-ABS-001 and TEST-MOS6510-OP-LDA-ABS-001.
    /// FR-MOS6510-OP-LDX-ABS-001 and TEST-MOS6510-OP-LDX-ABS-001.
    /// FR-MOS6510-OP-LDA-ABSY-001 and TEST-MOS6510-OP-LDA-ABSY-001.
    /// FR-MOS6510-OP-LDY-ABSX-001 and TEST-MOS6510-OP-LDY-ABSX-001.
    /// FR-MOS6510-OP-LDA-ABSX-001 and TEST-MOS6510-OP-LDA-ABSX-001.
    /// FR-MOS6510-OP-LDX-ABSY-001 and TEST-MOS6510-OP-LDX-ABSY-001.
    /// FR-MOS6510-OP-CPY-ABS-001 and TEST-MOS6510-OP-CPY-ABS-001.
    /// FR-MOS6510-OP-CMP-ABS-001 and TEST-MOS6510-OP-CMP-ABS-001.
    /// FR-MOS6510-OP-CMP-ABSY-001 and TEST-MOS6510-OP-CMP-ABSY-001.
    /// FR-MOS6510-OP-CMP-ABSX-001 and TEST-MOS6510-OP-CMP-ABSX-001.
    /// FR-MOS6510-OP-CPX-ABS-001 and TEST-MOS6510-OP-CPX-ABS-001.
    /// </summary>
    /// <value>The original ordered source-derived theory inputs.</value>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    public static TheoryData<byte, string, string, bool, byte, byte, ushort, byte?> LoadComparePaths
    {
        get
        {
            var data = new TheoryData<byte, string, string, bool, byte, byte, ushort, byte?>();
            AddLoad(0xA0, "Y", "imm");
            AddLoad(0xA1, "A", "indx", "indx-wrap", "indx-high-wrap");
            AddLoad(0xA4, "Y", "zp");
            AddLoad(0xA5, "A", "zp");
            AddLoad(0xA6, "X", "zp");
            AddLoad(0xB1, "A", "indy", "indy-cross", "indy-wrap", "indy-high-wrap");
            AddLoad(0xB4, "Y", "zpx", "zpx-wrap");
            AddLoad(0xB5, "A", "zpx", "zpx-wrap");
            AddLoad(0xB6, "X", "zpy", "zpy-wrap");
            AddCompare(0xC0, "Y", 0x05, "imm");
            AddCompare(0xC1, "A", 0x65, "indx", "indx-wrap", "indx-high-wrap");
            AddCompare(0xC4, "Y", 0x05, "zp");
            AddCompare(0xC5, "A", 0x65, "zp");
            AddCompare(0xC9, "A", 0x65, "imm");
            AddCompare(0xD1, "A", 0x65, "indy", "indy-cross", "indy-wrap", "indy-high-wrap");
            AddCompare(0xD5, "A", 0x65, "zpx", "zpx-wrap");
            AddCompare(0xE0, "X", 0x03, "imm");
            AddCompare(0xE4, "X", 0x03, "zp");
            string[] absX = ["absx", "absx-cross", "absx-wrap", "absx-zero"];
            string[] absY = ["absy", "absy-cross", "absy-wrap", "absy-zero"];
            AddLoadWithPcWrap(0xA2, "X", "imm");
            AddLoadWithPcWrap(0xA9, "A", "imm");
            AddLoadWithPcWrap(0xAC, "Y", "abs");
            AddLoadWithPcWrap(0xAD, "A", "abs");
            AddLoadWithPcWrap(0xAE, "X", "abs");
            AddLoadWithPcWrap(0xB9, "A", absY);
            AddLoadWithPcWrap(0xBC, "Y", absX);
            AddLoadWithPcWrap(0xBD, "A", absX);
            AddLoadWithPcWrap(0xBE, "X", absY);
            AddAbsoluteCompare(0xCC, "Y", 0x05, "abs");
            AddAbsoluteCompare(0xCD, "A", 0x65, "abs");
            AddAbsoluteCompare(0xD9, "A", 0x65, absY);
            AddAbsoluteCompare(0xDD, "A", 0x65, absX);
            AddAbsoluteCompare(0xEC, "X", 0x03, "abs");
            return data;

            void AddLoad(byte opcode, string register, params string[] paths)
            {
                AppendLoadCompareAddLoadRows(data, opcode, register, paths);
            }

            void AddCompare(byte opcode, string register, byte value, params string[] paths)
            {
                AppendLoadCompareAddCompareRows(data, opcode, register, value, paths);
            }

            void AddLoadWithPcWrap(byte opcode, string register, params string[] paths)
            {
                AppendLoadCompareAddLoadWithPcWrapRows(data, opcode, register, paths, AddLoad);
            }

            void AddAbsoluteCompare(byte opcode, string register, byte value, params string[] paths)
            {
                AppendLoadCompareAddAbsoluteCompareRows(data, opcode, register, value, paths, AddCompare);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Use case: Check load and compare through an independent address script.
    /// Acceptance: Reject incorrect bus order, destination timing and flags.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="register">The source-derived selected register.</param>
    /// <param name="compare">Whether this case models a comparison rather than a load.</param>
    /// <param name="operand">The fixture operand byte.</param>
    /// <param name="flags">The expected status byte.</param>
    /// <param name="pc">The fixture opcode address.</param>
    /// <param name="comparedValue">The optional register value selected for comparison.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(LoadComparePaths))]
    public void LoadCompare_source_assertions_reject_wrong_mocks(byte opcode, string path, string register,
        bool compare, byte operand, byte flags, ushort pc, byte? comparedValue)
    {
        var start = LoadCompareStart(path, register, pc, comparedValue);
        var expected = LoadCompareOracle(opcode, path, register, compare, operand, flags, start);
        var mock = ScriptLoadCompare(path, register, compare, start, expected);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var gate = mock[i];
            var transfer = gate.Transfer;
            AssertRejected(expected, mock, i, gate with { Clock = gate.Clock + 1 });
            AssertRejected(expected, mock, i, gate with { Transfer = transfer with { Address = (ushort)(transfer.Address ^ 0x100) } });
            AssertRejected(expected, mock, i, gate with { Transfer = transfer with { Access = transfer.Access == Read ? DummyRead : Read } });
            AssertRejected(expected, mock, i, gate with { Transfer = transfer with { Data = (byte)(transfer.Data ^ 1) } });
        }
        var dataGate = mock[^2];
        AssertRejected(expected, mock, mock.Length - 2, dataGate with { Cpu = mock[^1].Cpu });
        if (!compare && !global::System.String.Equals(path, "imm", global::System.StringComparison.Ordinal))
            AssertRejected(expected, mock, mock.Length - 2, dataGate with { Cpu = start });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = mock[^1].Cpu with { P = (byte)(mock[^1].Cpu.P ^ 0xC3) } });
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Calculate read addresses, load visibility, and compare flags independently of the running CPU.</summary>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="register">The source-derived selected register.</param>
    /// <param name="compare">Whether this case models a comparison rather than a load.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="expected">The independent source-derived expected rows.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Gate[] ScriptLoadCompare(string path, string register, bool compare, Registers start, Gate[] expected)
    {
        var (mock, value) = ScriptReadPath(path, start, expected);
        var end = start;
        if (compare)
        {
            var source = register switch { "X" => end.X, "Y" => end.Y, _ => end.A };
            var difference = (source - value + 256) % 256;
            var status = end.P & 0x7C;
            if (source >= value)
                status |= 1;
            if (difference == 0)
                status |= 2;
            if (difference >= 128)
                status |= 0x80;
            end = end with { P = (byte)status };
        }
        else
        {
            end = WithTransferredValue(end, register, value);
            if (!global::System.String.Equals(path, "imm", global::System.StringComparison.Ordinal))
                mock[^2] = mock[^2] with { Cpu = end };
            var status = (byte)((end.P & 0x7D) | (value == 0 ? 2 : value >= 128 ? 0x80 : 0));
            end = end with { P = status };
        }
        mock[^1] = mock[^1] with { Cpu = end with { Pc = mock[^1].Transfer.Address } };
        return mock;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TEST-VICE-001 ac-04.
    /// Use case: Bind the load and compare fixtures to the clocked CPU.
    /// Acceptance: Match the ordered reads and the closing register state.
    /// </summary>
    [Theory]
    [MemberData(nameof(LoadComparePaths))]
    public void LoadCompare_clocked_sequences_match_source(byte opcode, string path, string register,
        bool compare, byte operand, byte flags, ushort pc, byte? comparedValue)
    {
        var start = LoadCompareStart(path, register, pc, comparedValue);
        var expected = LoadCompareOracle(opcode, path, register, compare, operand, flags, start);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-LDA-ABSX-001 ac-page and FR-MOS6510-OP-CMP-ABS-001 ac-compare.
    /// Supply wrap, zero-index and unsigned compare boundary registers.
    /// </summary>
    private static Registers LoadCompareStart(string path, string register, ushort pc, byte? comparedValue)
    {
        var start = path switch
        {
            "absx-zero" => LogicStart with { Pc = pc, X = 0 },
            "absy-zero" => LogicStart with { Pc = pc, Y = 0 },
            _ => LogicStart with { Pc = pc }
        };
        return comparedValue is byte value ? WithTransferredValue(start, register, value) : start;
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Reads occur on the shared GET_*
    /// addressing clocks. LD assigns its destination at the memory-read
    /// gate and CP changes only C/N/Z after its operand gate.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="register">The source-derived selected register.</param>
    /// <param name="compare">Whether this case models a comparison rather than a load.</param>
    /// <param name="operand">The fixture operand byte.</param>
    /// <param name="flags">The expected status byte.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Gate[] LoadCompareOracle(byte opcode, string path, string register,
        bool compare, byte operand, byte flags, Registers start)
    {
        var end = compare ? start : WithTransferredValue(start, register, operand);
        var dataGate = compare || global::System.String.Equals(path, "imm", global::System.StringComparison.Ordinal) ? start : end;
        return ReadPathOracle(opcode, path, operand, start, dataGate, end with { P = flags });
    }

    /// <summary>Appends the original load/compare data rows without changing order or values.</summary>
    /// <param name="register">The destination or compared register.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="paths">The original addressing paths.</param>
    /// <param name="data">The existing ordered theory-data collection.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendLoadCompareAddLoadRows(TheoryData<byte, string, string, bool, byte, byte, ushort, byte?> data, byte opcode, string register, params string[] paths)
    {
        foreach (var path in paths)
        {
            data.Add(opcode, path, register, false, 0x00, 0x6F, LogicStartPc, null);
            data.Add(opcode, path, register, false, 0x7F, 0x6D, LogicStartPc, null);
            data.Add(opcode, path, register, false, 0x80, 0xED, LogicStartPc, null);
        }
    }

    /// <summary>Appends the original load/compare data rows without changing order or values.</summary>
    /// <param name="register">The destination or compared register.</param>
    /// <param name="value">The original compared register value.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="paths">The original addressing paths.</param>
    /// <param name="data">The existing ordered theory-data collection.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendLoadCompareAddCompareRows(TheoryData<byte, string, string, bool, byte, byte, ushort, byte?> data, byte opcode, string register, byte value, params string[] paths)
    {
        foreach (var path in paths)
        {
            data.Add(opcode, path, register, true, 0x00, 0x6D, LogicStartPc, null);
            data.Add(opcode, path, register, true, value, 0x6F, LogicStartPc, null);
            data.Add(opcode, path, register, true, (byte)(value + 1), 0xEC, LogicStartPc, null);
            data.Add(opcode, path, register, true, 0xFF, 0x6C, LogicStartPc, null);
        }
    }

    /// <summary>Appends the original load/compare data rows without changing order or values.</summary>
    /// <param name="AddCompare">The original local comparison-row callback retaining its captured theory data.</param>
    /// <param name="register">The destination or compared register.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="data">The existing ordered theory-data collection.</param>
    /// <param name="value">The original compared register value.</param>
    /// <param name="paths">The original addressing paths.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendLoadCompareAddAbsoluteCompareRows(TheoryData<byte, string, string, bool, byte, byte, ushort, byte?> data, byte opcode, string register, byte value, string[] paths, Action<byte, string, byte, string[]> AddCompare)
    {
        AddCompare(opcode, register, value, paths);
        data.Add(opcode, paths[0], register, true, 0x00, 0xED, LogicStartPc, 0x80);
        data.Add(opcode, paths[0], register, true, 0xFF, 0xEC, LogicStartPc, 0x7F);
        data.Add(opcode, paths[0], register, true, value, 0x6F, 0xFFFF, null);
    }

    /// <summary>Appends the original load/compare data rows without changing order or values.</summary>
    /// <param name="register">The destination or compared register.</param>
    /// <param name="AddLoad">The original local load-row callback retaining its captured theory data.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="paths">The original addressing paths.</param>
    /// <param name="data">The existing ordered theory-data collection.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendLoadCompareAddLoadWithPcWrapRows(TheoryData<byte, string, string, bool, byte, byte, ushort, byte?> data, byte opcode, string register, string[] paths, Action<byte, string, string[]> AddLoad)
    {
        AddLoad(opcode, register, paths);
        data.Add(opcode, paths[0], register, false, 0x00, 0x6F, 0xFFFF, null);
    }

}
