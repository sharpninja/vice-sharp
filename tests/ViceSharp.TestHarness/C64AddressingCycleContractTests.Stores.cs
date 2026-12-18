using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-02/ac-04.
    /// The 13 documented store forms and the four SAX variants in pinned x64sc.
    /// Exercise same-page, crossing, zero index and wrap paths, along
    /// with both forms of zero-page pointer wrap.
    /// ac-fetch, ac-pc, ac-address-1 through ac-address-3 as applicable,
    /// ac-write and ac-bus-hold.
    /// SAX uses ac-fetch, ac-address, ac-store and ac-successor.
    /// FR-MOS6510-OP-SAX-INDX-001 and TEST-MOS6510-OP-SAX-INDX-001.
    /// FR-MOS6510-OP-SAX-ZP-001 and TEST-MOS6510-OP-SAX-ZP-001.
    /// FR-MOS6510-OP-SAX-ABS-001 and TEST-MOS6510-OP-SAX-ABS-001.
    /// FR-MOS6510-OP-SAX-ZPY-001 and TEST-MOS6510-OP-SAX-ZPY-001.
    /// FR-MOS6510-OP-STA-INDX-001 and TEST-MOS6510-OP-STA-INDX-001.
    /// FR-MOS6510-OP-STY-ZP-001 and TEST-MOS6510-OP-STY-ZP-001.
    /// FR-MOS6510-OP-STA-ZP-001 and TEST-MOS6510-OP-STA-ZP-001.
    /// FR-MOS6510-OP-STX-ZP-001 and TEST-MOS6510-OP-STX-ZP-001.
    /// FR-MOS6510-OP-STY-ABS-001 and TEST-MOS6510-OP-STY-ABS-001.
    /// FR-MOS6510-OP-STA-ABS-001 and TEST-MOS6510-OP-STA-ABS-001.
    /// FR-MOS6510-OP-STX-ABS-001 and TEST-MOS6510-OP-STX-ABS-001.
    /// FR-MOS6510-OP-STA-INDY-001 and TEST-MOS6510-OP-STA-INDY-001.
    /// FR-MOS6510-OP-STY-ZPX-001 and TEST-MOS6510-OP-STY-ZPX-001.
    /// FR-MOS6510-OP-STA-ZPX-001 and TEST-MOS6510-OP-STA-ZPX-001.
    /// FR-MOS6510-OP-STX-ZPY-001 and TEST-MOS6510-OP-STX-ZPY-001.
    /// FR-MOS6510-OP-STA-ABSY-001 and TEST-MOS6510-OP-STA-ABSY-001.
    /// FR-MOS6510-OP-STA-ABSX-001 and TEST-MOS6510-OP-STA-ABSX-001.
    /// </summary>
    public static TheoryData<byte, string, string> StorePaths
    {
        get
        {
            var data = new TheoryData<byte, string, string>();
            Add(0x81, "A", "indx", "indx-wrap", "indx-high-wrap");
            Add(0x84, "Y", "zp");
            Add(0x85, "A", "zp");
            Add(0x86, "X", "zp");
            Add(0x8C, "Y", "abs");
            Add(0x8D, "A", "abs");
            Add(0x8E, "X", "abs");
            Add(0x91, "A", "indy", "indy-zero", "indy-cross", "indy-wrap", "indy-high-wrap");
            Add(0x94, "Y", "zpx", "zpx-wrap");
            Add(0x95, "A", "zpx", "zpx-wrap");
            Add(0x96, "X", "zpy", "zpy-wrap");
            Add(0x99, "A", "absy", "absy-zero", "absy-cross", "absy-wrap");
            Add(0x9D, "A", "absx", "absx-zero", "absx-cross", "absx-wrap");
            Add(0x83, "AX", "indx", "indx-wrap", "indx-high-wrap");
            Add(0x87, "AX", "zp");
            Add(0x8F, "AX", "abs");
            Add(0x97, "AX", "zpy", "zpy-wrap");
            return data;

            void Add(byte opcode, string register, params string[] paths)
            {
                foreach (var path in paths)
                    data.Add(opcode, path, register);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Check stores against an independent scripted bus.
    /// Acceptance: Reject wrong PC timing, dummy kinds, destinations and bytes.
    /// </summary>
    [Theory]
    [MemberData(nameof(StorePaths))]
    public void Store_source_assertions_reject_wrong_mocks(byte opcode, string path, string register)
    {
        var (start, expected) = StoreOracle(opcode, path, register);
        var (bus, ram) = PrepareStoreBus(expected);
        var (mock, canHold) = ScriptStore(path, register, start, bus, ram);
        Assert.Equal(expected, mock);
        AssertStoreHold(expected, canHold);
        var wrongWrite = (bool[])canHold.Clone();
        wrongWrite[^2] = true;
        Assert.ThrowsAny<XunitException>(() => AssertStoreHold(expected, wrongWrite));
        var wrongRead = (bool[])canHold.Clone();
        wrongRead[0] = false;
        Assert.ThrowsAny<XunitException>(() => AssertStoreHold(expected, wrongRead));
        Assert.Equal(expected[^2].Transfer.Data, ram.Peek(expected[^2].Transfer.Address));
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock.Where(row => row.Transfer.Access != Write).ToArray()));
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Cpu = start });
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Transfer = mock[^2].Transfer with { Data = 0xFF } });
        AssertRejected(expected, mock, mock.Length - 2, mock[^2] with { Transfer = mock[^2].Transfer with { Address = 0x1000 } });
        AssertRejected(expected, mock, mock.Length - 1, mock[^1] with { Cpu = mock[^1].Cpu with { P = 0x20 } });
        for (var i = 0; i < mock.Length; i++)
        {
            if (mock[i].Transfer.Access == DummyRead)
                AssertRejected(expected, mock, i, mock[i] with { Transfer = mock[i].Transfer with { Access = Read } });
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Run the store fixtures against the clocked CPU bus.
    /// Acceptance: Match the write and both scheduler hold queries.
    /// </summary>
    [Theory]
    [MemberData(nameof(StorePaths))]
    public void Store_clocked_sequences_match_source(byte opcode, string path, string register)
    {
        var (start, expected) = StoreOracle(opcode, path, register);
        var (bus, ram) = PrepareStoreBus(expected);
        List<bool> conditionalHold = [];
        List<bool> forcedHold = [];
        var actual = Capture(bus, start, expected.Length, (cpu, _) =>
        {
            conditionalHold.Add(cpu.CanStealCurrentCycle);
            forcedHold.Add(cpu.CanForceStealCurrentCycle);
        });
        Assert.Equal(expected, actual);
        AssertStoreHold(expected, conditionalHold);
        AssertStoreHold(expected, forcedHold);
        Assert.Equal(expected[^2].Transfer.Data, ram.Peek(expected[^2].Transfer.Address));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. ST advances PC before
    /// SET_* performs its address accesses. The final data is a write.
    /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc.
    /// Wrap the original instruction PC and preserve a second set of input flags and data.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="register">The source-derived selected register.</param>
    /// <param name="pc">The fixture opcode address.</param>
    /// <param name="alternateInput">The optional original alternate register input.</param>
    /// <returns>The original initial registers and associated oracle observations.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Registers Start, Gate[] Expected) StoreOracle(byte opcode, string path, string register,
        ushort pc = LogicStartPc, bool alternateInput = false)
    {
        var script = path switch
        {
            "zp" => "8001:20 !0020 8002:EA",
            "zpx" => "8001:20 *0020:71 !0023 8002:EA",
            "zpx-wrap" => "8001:FE *00FE:71 !0001 8002:EA",
            "zpy" => "8001:20 *0020:71 !0025 8002:EA",
            "zpy-wrap" => "8001:FC *00FC:71 !0001 8002:EA",
            "abs" => "8001:20 8002:43 !4320 8003:EA",
            "absx" => "8001:20 8002:43 *4323:71 !4323 8003:EA",
            "absx-zero" => "8001:20 8002:43 *4320:71 !4320 8003:EA",
            "absx-cross" => "8001:FE 8002:43 *4301:71 !4401 8003:EA",
            "absx-wrap" => "8001:FE 8002:FF *FF01:71 !0001 8003:EA",
            "absy" => "8001:20 8002:43 *4325:71 !4325 8003:EA",
            "absy-zero" => "8001:20 8002:43 *4320:71 !4320 8003:EA",
            "absy-cross" => "8001:FC 8002:43 *4301:71 !4401 8003:EA",
            "absy-wrap" => "8001:FC 8002:FF *FF01:71 !0001 8003:EA",
            "indx" => "8001:20 *0020:71 0023:81 0024:43 !4381 8002:EA",
            "indx-wrap" => "8001:FE *00FE:71 0001:81 0002:43 !4381 8002:EA",
            "indx-high-wrap" => "8001:FC *00FC:71 00FF:81 0000:43 !4381 8002:EA",
            "indy" => "8001:20 0020:80 0021:43 *4385:71 !4385 8002:EA",
            "indy-zero" => "8001:20 0020:80 0021:43 *4380:71 !4380 8002:EA",
            "indy-cross" => "8001:20 0020:FC 0021:43 *4301:71 !4401 8002:EA",
            "indy-wrap" => "8001:20 0020:FC 0021:FF *FF01:71 !0001 8002:EA",
            "indy-high-wrap" => "8001:FF 00FF:80 0000:43 *4385:71 !4385 8002:EA",
            _ => throw new ArgumentOutOfRangeException(nameof(path))
        };
        var start = path switch
        {
            "absx-zero" => LogicStart with { X = 0 },
            "absy-zero" or "indy-zero" => LogicStart with { Y = 0 },
            _ => LogicStart
        };
        start = start with { Pc = pc };
        if (alternateInput)
        {
            start = start with { A = (byte)(start.A ^ 0xFF), P = (byte)(start.P ^ 0xDF) };
            if (global::System.String.Equals(register, "X", global::System.StringComparison.Ordinal))
                start = start with { X = (byte)(start.X ^ 0xFF) };
            if (global::System.String.Equals(register, "Y", global::System.StringComparison.Ordinal))
                start = start with { Y = (byte)(start.Y ^ 0xFF) };
        }
        var value = StoreValue(register, start);
        var operandCount = path.StartsWith("abs", StringComparison.Ordinal) ? 2 : 1;
        var next = start with { Pc = (ushort)(start.Pc + operandCount + 1) };
        List<Gate> rows = [Row(7, Read, start.Pc, opcode, start)];
        var transfers = script.Split(' ');
        for (var i = 0; i < transfers.Length; i++)
        {
            var fields = transfers[i].Split(':');
            var access = fields[0][0] switch { '*' => DummyRead, '!' => Write, _ => Read };
            var address = Convert.ToUInt16(fields[0].TrimStart('*', '!'), 16);
            if (address is >= LogicStartPc and <= LogicStartPc + 3)
                address = unchecked((ushort)(pc + address - LogicStartPc));
            var data = access == Write ? value : Convert.ToByte(fields[1], 16);
            rows.Add(Row(8 + i, access, address, data, i < operandCount ? start : next));
        }
        return (start, [.. rows]);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Independently model the SET_*
    /// effective address and bus order against the seeded test RAM.
    /// </summary>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="register">The source-derived selected register.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="bus">The existing test bus.</param>
    /// <param name="ram">The seeded test RAM.</param>
    /// <returns>The original ordered rows and bus-ownership flags.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Gate[] Gates, bool[] CanHold) ScriptStore(string path, string register, Registers start,
        BasicBus bus, SimpleRam ram)
    {
        List<Gate> rows = [];
        List<bool> canHold = [];
        var state = start;
        byte Sample(ushort address, bool dummy = false)
        {
            var value = bus.Read(address);
            rows.Add(Row(7 + rows.Count, dummy ? DummyRead : Read, address, value, state));
            canHold.Add(true);
            return value;
        }

        var mode = path.Split('-')[0];
        Sample(start.Pc);
        var low = Sample((ushort)(start.Pc + 1));
        var address = (int)low;
        var length = 2;
        if (mode.StartsWith("abs", StringComparison.Ordinal))
        {
            address += Sample((ushort)(start.Pc + 2)) * 256;
            length = 3;
        }
        state = state with { Pc = (ushort)(start.Pc + length) };
        switch (mode)
        {
            case "zpx":
            case "zpy":
                Sample(low, dummy: true);
                address = (low + (global::System.String.Equals(mode, "zpx", global::System.StringComparison.Ordinal) ? start.X : start.Y)) % 256;
                break;
            case "indx":
                Sample(low, dummy: true);
                var pointer = (low + start.X) % 256;
                address = Sample((ushort)pointer) + 256 * Sample((ushort)((pointer + 1) % 256));
                break;
            case "indy":
                address = Sample(low) + 256 * Sample((ushort)((low + 1) % 256));
                goto case "absy";
            case "absx":
            case "absy":
                var effective = address + (global::System.String.Equals(mode, "absx", global::System.StringComparison.Ordinal) ? start.X : start.Y);
                Sample((ushort)((address / 256 * 256) + effective % 256), dummy: true);
                address = effective % 65536;
                break;
        }
        var data = StoreValue(register, start);
        ram.Write((ushort)address, data);
        rows.Add(Row(7 + rows.Count, Write, (ushort)address, data, state));
        canHold.Add(false);
        Sample(state.Pc);
        return ([.. rows], [.. canHold]);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02. The C64 read helpers check BA.
    /// The final ordinary write is permitted to finish.
    /// </summary>
    private static void AssertStoreHold(Gate[] expected, IEnumerable<bool> canHold) =>
        Assert.Equal(expected.Select(row => row.Transfer.Access != Write), canHold);

    private static byte StoreValue(string register, Registers state) => register switch
    {
        "A" => state.A,
        "X" => state.X,
        "Y" => state.Y,
        "AX" => (byte)(state.A & state.X),
        _ => throw new ArgumentOutOfRangeException(nameof(register))
    };

    private static (BasicBus Bus, SimpleRam Ram) PrepareStoreBus(Gate[] fixture)
    {
        var ram = new SimpleRam();
        foreach (var gate in fixture)
        {
            if (gate.Transfer.Access != Write)
                ram.Write(gate.Transfer.Address, gate.Transfer.Data);
        }
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return (bus, ram);
    }
}
