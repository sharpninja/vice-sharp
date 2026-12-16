using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private const ushort LogicStartPc = 0x8000;
    private static readonly Registers LogicStart = new(LogicStartPc, 0x65, 3, 5, 0xF8, 0xED);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Enumerate ORA, AND and EOR's eight source-pinned GET paths, including
    /// pointer, zero-page and effective-address wraps, plus N/Z outcomes.
    /// ac-fetch, ac-operand-1 through ac-operand-3 as applicable,
    /// ac-registers, ac-successor, ac-mock-controls, ac-bound-source-cases.
    /// FR-MOS6510-OP-ORA-IMM-001 and TEST-MOS6510-OP-ORA-IMM-001.
    /// FR-MOS6510-OP-ORA-ZP-001 and TEST-MOS6510-OP-ORA-ZP-001.
    /// FR-MOS6510-OP-ORA-ZPX-001 and TEST-MOS6510-OP-ORA-ZPX-001.
    /// FR-MOS6510-OP-ORA-ABS-001 and TEST-MOS6510-OP-ORA-ABS-001.
    /// FR-MOS6510-OP-ORA-ABSX-001 and TEST-MOS6510-OP-ORA-ABSX-001.
    /// FR-MOS6510-OP-ORA-ABSY-001 and TEST-MOS6510-OP-ORA-ABSY-001.
    /// FR-MOS6510-OP-ORA-INDX-001 and TEST-MOS6510-OP-ORA-INDX-001.
    /// FR-MOS6510-OP-ORA-INDY-001 and TEST-MOS6510-OP-ORA-INDY-001.
    /// FR-MOS6510-OP-AND-IMM-001 and TEST-MOS6510-OP-AND-IMM-001.
    /// FR-MOS6510-OP-AND-ZP-001 and TEST-MOS6510-OP-AND-ZP-001.
    /// FR-MOS6510-OP-AND-ZPX-001 and TEST-MOS6510-OP-AND-ZPX-001.
    /// FR-MOS6510-OP-AND-ABS-001 and TEST-MOS6510-OP-AND-ABS-001.
    /// FR-MOS6510-OP-AND-ABSX-001 and TEST-MOS6510-OP-AND-ABSX-001.
    /// FR-MOS6510-OP-AND-ABSY-001 and TEST-MOS6510-OP-AND-ABSY-001.
    /// FR-MOS6510-OP-AND-INDX-001 and TEST-MOS6510-OP-AND-INDX-001.
    /// FR-MOS6510-OP-AND-INDY-001 and TEST-MOS6510-OP-AND-INDY-001.
    /// FR-MOS6510-OP-EOR-IMM-001 and TEST-MOS6510-OP-EOR-IMM-001.
    /// FR-MOS6510-OP-EOR-ZP-001 and TEST-MOS6510-OP-EOR-ZP-001.
    /// FR-MOS6510-OP-EOR-ZPX-001 and TEST-MOS6510-OP-EOR-ZPX-001.
    /// FR-MOS6510-OP-EOR-ABS-001 and TEST-MOS6510-OP-EOR-ABS-001.
    /// FR-MOS6510-OP-EOR-ABSX-001 and TEST-MOS6510-OP-EOR-ABSX-001.
    /// FR-MOS6510-OP-EOR-ABSY-001 and TEST-MOS6510-OP-EOR-ABSY-001.
    /// FR-MOS6510-OP-EOR-INDX-001 and TEST-MOS6510-OP-EOR-INDX-001.
    /// FR-MOS6510-OP-EOR-INDY-001 and TEST-MOS6510-OP-EOR-INDY-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte> LogicPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte>();
            (byte Code, string Path)[] reads =
            [
                (0x09, "imm"), (0x05, "zp"), (0x15, "zpx"), (0x15, "zpx-wrap"),
                (0x0D, "abs"),
                (0x1D, "absx"), (0x1D, "absx-cross"), (0x1D, "absx-wrap"),
                (0x19, "absy"), (0x19, "absy-cross"), (0x19, "absy-wrap"),
                (0x01, "indx"), (0x01, "indx-wrap"), (0x01, "indx-high-wrap"),
                (0x11, "indy"), (0x11, "indy-cross"), (0x11, "indy-wrap"), (0x11, "indy-high-wrap")
            ];
            foreach (var (code, path) in reads)
            {
                data.Add(code, path, 0x65, 0xF0, 0xF5);
                data.Add((byte)(code + 0x20), path, 0x65, 0xF0, 0x60);
                data.Add((byte)(code + 0x40), path, 0x65, 0xF0, 0x95);
            }
            data.Add(0x09, "imm", 0x00, 0x00, 0x00);
            data.Add(0x29, "imm", 0x80, 0x01, 0x00);
            data.Add(0x49, "imm", 0xA5, 0xA5, 0x00);
            data.Add(0x09, "imm", 0x11, 0x02, 0x13);
            data.Add(0x29, "imm", 0xF0, 0x81, 0x80);
            data.Add(0x49, "imm", 0x81, 0x80, 0x01);
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check logic paths against an independent scripted CPU.
    /// Acceptance: Reject incorrect clocks, accesses, flags and registers.
    /// </summary>
    [Theory]
    [MemberData(nameof(LogicPaths))]
    public void Logic_source_assertions_reject_wrong_mocks(byte opcode, string path, byte accumulator,
        byte operand, byte result)
    {
        var (start, expected) = LogicOracle(opcode, path, accumulator, operand, result);
        var mock = ScriptLogic(opcode, path, start, expected);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var gate = mock[i];
            AssertRejected(expected, mock, i, gate with { Clock = gate.Clock + 1 });
            AssertRejected(expected, mock, i, gate with { Transfer = gate.Transfer with { Address = (ushort)(gate.Transfer.Address ^ 0x0100) } });
            AssertRejected(expected, mock, i, gate with { Transfer = gate.Transfer with { Data = (byte)(gate.Transfer.Data ^ 1) } });
            var wrongKind = gate.Transfer.Access == DummyRead ? Read : DummyRead;
            AssertRejected(expected, mock, i, gate with { Transfer = gate.Transfer with { Access = wrongKind } });
            AssertRejected(expected, mock, i, gate with { Cpu = gate.Cpu with { A = (byte)(gate.Cpu.A ^ 1) } });
            AssertRejected(expected, mock, i, gate with { Cpu = gate.Cpu with { P = (byte)(gate.Cpu.P ^ 0x41) } });
            AssertRejected(expected, mock, i, gate with { Cpu = gate.Cpu with { Pc = (ushort)(gate.Cpu.Pc + 1) } });
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TEST-VICE-001 ac-04.
    /// Use case: Bind the logic fixtures to the clocked CPU and bus tap.
    /// Acceptance: Match every transfer and state from fetch to successor.
    /// </summary>
    [Theory]
    [MemberData(nameof(LogicPaths))]
    public void Logic_clocked_sequences_match_source(byte opcode, string path, byte accumulator,
        byte operand, byte result)
    {
        var (start, expected) = LogicOracle(opcode, path, accumulator, operand, result);
        Assert.Equal(expected, Capture(PrepareReadBus(expected), start, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-02 and TR-CYCLE-001 ac-04.
    /// Transcribe the 6510dtvcore.c GET_* reads into fixed ordered fixtures.
    /// A starred address is a dummy read and O is the final operand data.
    /// </summary>
    private static (Registers Start, Gate[] Expected) LogicOracle(byte opcode, string path, byte accumulator,
        byte operand, byte result)
    {
        var start = LogicStart with { A = accumulator };
        var status = result == 0 ? (byte)0x6F : result >= 0x80 ? (byte)0xED : (byte)0x6D;
        return (start, ReadPathOracle(opcode, path, operand, start, start, start with { A = result, P = status }));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. The read-addressing contract
    /// is shared by logical, load and compare instructions. A load
    /// can expose its destination on the final data gate.
    /// 2026-11-26, FR-MOS6510-OP-LDA-ABSX-001 ac-fetch/ac-page.
    /// The fixture's instruction addresses are offsets from the supplied PC.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="operand">The fixture operand byte.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="operandClose">The optional register expectation at operand completion.</param>
    /// <param name="successor">The optional successor program counter.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Gate[] ReadPathOracle(byte opcode, string path, byte operand, Registers start,
        Registers operandClose, Registers successor)
    {
        var script = path switch
        {
            "imm" => "8001:O 8002:EA",
            "zp" => "8001:20 0020:O 8002:EA",
            "zpx" => "8001:20 *0020:71 0023:O 8002:EA",
            "zpx-wrap" => "8001:FE *00FE:71 0001:O 8002:EA",
            "zpy" => "8001:20 *0020:71 0025:O 8002:EA",
            "zpy-wrap" => "8001:FC *00FC:71 0001:O 8002:EA",
            "abs" => "8001:20 8002:43 4320:O 8003:EA",
            "absx" => "8001:20 8002:43 4323:O 8003:EA",
            "absx-zero" => "8001:20 8002:43 4320:O 8003:EA",
            "absx-cross" => "8001:FE 8002:43 *4301:71 4401:O 8003:EA",
            "absx-wrap" => "8001:FE 8002:FF *FF01:71 0001:O 8003:EA",
            "absy" => "8001:20 8002:43 4325:O 8003:EA",
            "absy-zero" => "8001:20 8002:43 4320:O 8003:EA",
            "absy-cross" => "8001:FC 8002:43 *4301:71 4401:O 8003:EA",
            "absy-wrap" => "8001:FC 8002:FF *FF01:71 0001:O 8003:EA",
            "indx" => "8001:20 *0020:71 0023:81 0024:43 4381:O 8002:EA",
            "indx-wrap" => "8001:FE *00FE:71 0001:81 0002:43 4381:O 8002:EA",
            "indx-high-wrap" => "8001:FC *00FC:71 00FF:81 0000:43 4381:O 8002:EA",
            "indy" => "8001:20 0020:80 0021:43 4385:O 8002:EA",
            "indy-cross" => "8001:20 0020:FC 0021:43 *4301:71 4401:O 8002:EA",
            "indy-wrap" => "8001:20 0020:FC 0021:FF *FF01:71 0001:O 8002:EA",
            "indy-high-wrap" => "8001:FF 00FF:80 0000:43 4385:O 8002:EA",
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
        List<Gate> rows = [Row(7, Read, start.Pc, opcode, start)];
        var transfers = script.Split(' ');
        for (var i = 0; i < transfers.Length; i++)
        {
            var fields = transfers[i].Split(':');
            var dummy = fields[0][0] == '*';
            var address = Convert.ToUInt16(fields[0].TrimStart('*'), 16);
            if (address is >= LogicStartPc and <= LogicStartPc + 3)
                address = unchecked((ushort)(start.Pc + address - LogicStartPc));
            var data = global::System.String.Equals(fields[1], "O", global::System.StringComparison.Ordinal) ? operand : Convert.ToByte(fields[1], 16);
            var registers = i == transfers.Length - 1 ? successor with { Pc = address } :
                i == transfers.Length - 2 ? operandClose : start;
            rows.Add(Row(8 + i, dummy ? DummyRead : Read, address, data, registers));
        }
        return [.. rows];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Run a separate address and ALU
    /// test double against RAM initialized with the fixed fixture bytes.
    /// Sample only after each emitted bus access.
    /// </summary>
    private static Gate[] ScriptLogic(byte opcode, string path, Registers start, Gate[] fixture)
    {
        var (rows, operand) = ScriptReadPath(path, start, fixture);
        byte result = 0;
        for (var bit = 1; bit <= 128; bit *= 2)
        {
            var leftSet = (start.A & bit) != 0;
            var rightSet = (operand & bit) != 0;
            var set = (opcode >> 5) switch
            {
                0 => leftSet || rightSet,
                1 => leftSet && rightSet,
                2 => leftSet != rightSet,
                _ => throw new ArgumentOutOfRangeException(nameof(opcode))
            };
            if (set)
                result |= (byte)bit;
        }
        var status = (byte)((start.P & 0x7D) | (result & 0x80) | (result == 0 ? 2 : 0));
        rows[^1] = rows[^1] with { Cpu = start with { Pc = rows[^1].Transfer.Address, A = result, P = status } };
        return rows;
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Model read addresses independently
    /// of the fixed expected rows while using their initial bus bytes.
    /// 2026-11-26, FR-MOS6510-OP-LDA-ABSX-001 ac-fetch/ac-page.
    /// Compute instruction fetch offsets and wrap independently from the fixed gate rows.
    /// </summary>
    private static (Gate[] Gates, byte Operand) ScriptReadPath(string path, Registers start, Gate[] fixture)
    {
        var bus = PrepareReadBus(fixture);
        List<Gate> rows = [];
        byte Sample(ushort address, bool dummy = false)
        {
            var value = bus.Read(address);
            rows.Add(Row(7 + rows.Count, dummy ? DummyRead : Read, address, value, start));
            return value;
        }

        Sample(start.Pc);
        var instructionOffset = 1;
        var low = Sample(unchecked((ushort)(start.Pc + instructionOffset++)));
        byte operand;
        switch (path.Split('-')[0])
        {
            case "imm":
                operand = low;
                break;
            case "zp":
                operand = Sample(low);
                break;
            case "zpx":
            case "zpy":
                Sample(low, dummy: true);
                var zeroIndex = path.StartsWith("zpx", StringComparison.Ordinal) ? start.X : start.Y;
                operand = Sample((byte)((low + zeroIndex) % 256));
                break;
            case "indx":
                Sample(low, dummy: true);
                var pointer = (byte)((low + start.X) % 256);
                var lo = Sample(pointer);
                var hi = Sample((byte)((pointer + 1) % 256));
                operand = Sample((ushort)(hi * 256 + lo));
                break;
            default:
                int baseAddress;
                int index;
                if (path.StartsWith("indy", StringComparison.Ordinal))
                {
                    var pointerLow = Sample(low);
                    var pointerHigh = Sample((byte)((low + 1) % 256));
                    baseAddress = pointerHigh * 256 + pointerLow;
                    index = start.Y;
                }
                else
                {
                    baseAddress = Sample(unchecked((ushort)(start.Pc + instructionOffset++))) * 256 + low;
                    index = path.StartsWith("absx", StringComparison.Ordinal) ? start.X :
                        path.StartsWith("absy", StringComparison.Ordinal) ? start.Y : 0;
                }
                var sum = baseAddress + index;
                if (sum / 256 != baseAddress / 256)
                    Sample((ushort)(sum % 256 + baseAddress / 256 * 256), dummy: true);
                operand = Sample((ushort)(sum % 65536));
                break;
        }

        Sample(unchecked((ushort)(start.Pc + instructionOffset)));
        return ([.. rows], operand);
    }
}
