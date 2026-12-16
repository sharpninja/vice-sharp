using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, TR-CYCLE-001 ac-04, TEST-VICE-001 ac-04.
/// Absolute and indexed load, compare and store fixtures from pinned
/// x64sc cc67418cba58e71d8e70fd353e9de47199ad2075. VICE LD, CP, ST and
/// GET/SET_ABS macros define the order within each captured bus clock.
/// </summary>
public sealed partial class C64AddressingCycleContractTests
{
    // Opcode, base, index, operation, native effective address, transfer data,
    // native dummy address and data, then terminal A/X/Y/P. The base and
    // boundary cohorts agree on MOS6569R3 and MOS8565.
    private const string NativeCases = """
        8C 9040 - SY 9040 05 ---- 00 45030525
        8D 9040 - SA 9040 45 ---- 00 45030525
        8E 9040 - SX 9040 03 ---- 00 45030525
        99 9040 Y SA 9045 45 9045 68 45030525
        9D 9040 X SA 9043 45 9043 96 45030525
        9D 90FE X SA 9101 45 9001 00 45030525
        AC 9040 - LY 9040 04 ---- 00 45030425
        AD 9040 - LA 9040 04 ---- 00 04030525
        AE 9040 - LX 9040 04 ---- 00 45040525
        B9 9040 Y LA 9045 68 ---- 00 68030525
        BC 9040 X LY 9043 96 ---- 00 450396A5
        BD 9040 X LA 9043 96 ---- 00 960305A5
        BD 90FE X LA 9101 EA 9001 00 EA0305A5
        BE 9040 Y LX 9045 68 ---- 00 45680525
        CC 9040 - CY 9040 04 ---- 00 45030525
        CD 9040 - CA 9040 04 ---- 00 45030525
        D9 9040 Y CA 9045 68 ---- 00 450305A4
        DD 9040 X CA 9043 96 ---- 00 450305A4
        EC 9040 - CX 9040 04 ---- 00 450305A4
        """;

    private static readonly Registers Start = new(0x8000, 0x45, 3, 5, 0xF8, 0x25);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. The 17 absolute opcodes and
    /// two page-cross witnesses in the retained native cohorts.
    /// </summary>
    public static IEnumerable<object[]> Cases =>
        NativeCases.Split('\n').Select(row => new object[] { row.Trim() });

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check the pinned absolute cases with a scripted bus.
    /// Acceptance: Reject mistimed or altered registers and transfers.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Absolute_clock_assertions_reject_wrong_mock_transfers(string row)
    {
        var item = Parse(row);
        var expected = Pinned(item);
        var actual = Script(item);
        Assert.Equal(expected, actual);
        Reject(2, actual[2] with { Transfer = actual[^2].Transfer });
        Reject(actual.Length - 2, actual[^2] with { Clock = actual[^2].Clock + 1 });
        Reject(actual.Length - 2, actual[^2] with { Cpu = actual[^2].Cpu with { Pc = 0x0000 } });
        Reject(actual.Length - 1, actual[^1] with { Cpu = actual[^1].Cpu with { P = (byte)(actual[^1].Cpu.P ^ 1) } });
        if (item.DummyAddress.HasValue)
            Reject(3, actual[3] with { Transfer = actual[3].Transfer with { Access = Read } });
        if (item.Operation[0] == 'L')
            Reject(actual.Length - 2, actual[^2] with { Cpu = Start });

        void Reject(int index, Gate wrong)
        {
            var altered = (Gate[])actual.Clone();
            altered[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, altered));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Run the absolute cases against the clocked CPU.
    /// Acceptance: Match the exact bus transfer, clock and visible state.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Absolute_clocked_transfers_match_pinned_native_cases(string row)
    {
        var item = Parse(row);
        var expected = Pinned(item);
        var ram = new SimpleRam();
        ram.LoadRom(Start.Pc, [item.Opcode, (byte)item.Base, (byte)(item.Base >> 8), 0xEA]);
        if (item.Operation[0] != 'S')
            ram.Write(item.Target, item.Data);
        if (item.DummyAddress is ushort dummy)
            ram.Write(dummy, item.DummyData);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        Assert.Equal(expected, Capture(bus, Start, expected.Length));
        Assert.Equal(item.Data, ram.Peek(item.Target));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check RTS with paired c64 and c64c debugger samples.
    /// Acceptance: Require the dummy stack read, both pulls and a read
    /// at the pulled address before the successor address increment.
    /// </summary>
    [Fact]
    public void Rts_clock_assertions_reject_wrong_mock_stack_order()
    {
        var expected = ReturnWindow();
        var initial = ReturnStart;
        var low = (byte)0x34;
        var high = (byte)0x12;
        var address = (ushort)((high << 8) | low);
        Gate[] mock =
        [
            Row(7, Read, initial.Pc, 0x60, initial),
            Row(8, Read, (ushort)(initial.Pc + 1), 0, initial),
            Row(9, DummyRead, (ushort)(0x0100 | initial.S), 0, initial),
            Row(10, Read, (ushort)(0x0100 | (initial.S + 1)), low, initial with { S = 0xF8 }),
            Row(11, Read, (ushort)(0x0100 | (initial.S + 2)), high, initial with { S = 0xF9 }),
            Row(12, Read, address, 0, initial with { S = 0xF9 }),
            Row(13, Read, (ushort)(address + 1), 0, initial with { S = 0xF9, Pc = (ushort)(address + 1) })
        ];
        Assert.Equal(expected, mock);
        Reject(2, mock[2] with { Transfer = mock[2].Transfer with { Access = Read } });
        Reject(3, mock[3] with { Transfer = mock[4].Transfer });
        Reject(4, mock[4] with { Cpu = mock[3].Cpu });
        Reject(5, mock[5] with { Transfer = mock[6].Transfer });
        Reject(5, mock[5] with { Cpu = mock[6].Cpu });

        void Reject(int index, Gate wrong)
        {
            var altered = (Gate[])mock.Clone();
            altered[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, altered));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Run the R9 return sequence on the clocked CPU.
    /// Acceptance: Match each pull and the successor address read on its own clock.
    /// </summary>
    [Fact]
    public void Rts_clocked_transfers_match_the_pinned_stack_window() =>
        VerifyRtsStackWindow();

    /// <summary>2026-11-28, FR-MOS6510-TIMING-001 ac-05. Share the original stack-pull case and exact source gates.</summary>
    internal static void VerifyRtsStackWindow()
    {
        var ram = new SimpleRam();
        ram.Write(0x8000, 0x60);
        ram.Write(0x01F8, 0x34);
        ram.Write(0x01F9, 0x12);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        Assert.Equal(ReturnWindow(), Capture(bus, ReturnStart, 7));
    }

    private static readonly Registers ReturnStart = new(0x8000, 0, 0, 0, 0xF7, 0x26);

    private static Gate[] ReturnWindow() =>
    [
        Row(7, Read, 0x8000, 0x60, ReturnStart),
        Row(8, Read, 0x8001, 0x00, ReturnStart),
        Row(9, DummyRead, 0x01F7, 0x00, ReturnStart),
        Row(10, Read, 0x01F8, 0x34, ReturnStart with { S = 0xF8 }),
        Row(11, Read, 0x01F9, 0x12, ReturnStart with { S = 0xF9 }),
        Row(12, Read, 0x1234, 0x00, ReturnStart with { S = 0xF9 }),
        Row(13, Read, 0x1235, 0x00, ReturnStart with { S = 0xF9, Pc = 0x1235 })
    ];

    private static Gate[] Pinned(AbsoluteCase item)
    {
        List<Gate> expected = [.. Fetch(item)];
        var store = item.Operation[0] == 'S';
        var loaded = item.Operation[0] == 'L';
        var state = store ? Start with { Pc = 0x8003 } : loaded ? item.Terminal with { Pc = Start.Pc, P = Start.P } : Start;
        if (item.DummyAddress is ushort dummy)
            expected.Add(Row(10, DummyRead, dummy, item.DummyData, store ? state : Start));
        expected.Add(Row(7 + expected.Count, store ? Write : Read, item.Target, item.Data, state));
        expected.Add(Row(7 + expected.Count, Read, 0x8003, 0xEA, item.Terminal));
        return [.. expected];
    }

    private static Gate[] Script(AbsoluteCase item)
    {
        var store = item.Operation[0] == 'S';
        var index = item.Index == 'X' ? Start.X : item.Index == 'Y' ? Start.Y : 0;
        var address = (ushort)(item.Base + index);
        var state = store ? Start with { Pc = 0x8003 } : Start;
        List<Gate> mock = [.. Fetch(item)];
        if (item.Index != '-' && (store || address / 256 != item.Base / 256))
            mock.Add(Row(10, DummyRead, (ushort)((item.Base / 256 * 256) + address % 256), item.DummyData, state));
        var reg = item.Operation[1] == 'A' ? Start.A : item.Operation[1] == 'X' ? Start.X : Start.Y;
        var value = store ? reg : item.Data;
        if (item.Operation[0] == 'L')
        {
            state = item.Operation[1] switch
            {
                'A' => state with { A = value },
                'X' => state with { X = value },
                _ => state with { Y = value }
            };
        }
        mock.Add(Row(7 + mock.Count, store ? Write : Read, address, value, state));
        var p = state.P;
        if (!store)
        {
            if (item.Operation[0] == 'C')
            {
                p = (byte)((p & 0xFE) | (reg >= value ? 1 : 0));
                value = unchecked((byte)(reg - value));
            }
            p = (byte)((p & 0x7D) | (value & 0x80) | (value == 0 ? 2 : 0));
        }
        mock.Add(Row(7 + mock.Count, Read, 0x8003, 0xEA, state with { Pc = 0x8003, P = p }));
        return [.. mock];
    }

    private static Gate[] Fetch(AbsoluteCase item) =>
    [
        Row(7, Read, 0x8000, item.Opcode, Start),
        Row(8, Read, 0x8001, (byte)item.Base, Start),
        Row(9, Read, 0x8002, (byte)(item.Base >> 8), Start)
    ];

    /// <summary>
    /// 2026-11-26, TEST-VICE-001 ac-04. Compare the staged CPU bus
    /// classification with an independent tap before sampling each gate.
    /// </summary>
    private static Gate[] Capture(IBus bus, Registers start, int cycles,
        Action<Mos6502.CycleExecution, int>? beforeTick = null)
    {
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        { PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var device = new Mos6502.CycleExecution(cpu, typed.Add);
        clock.Register(device);
        List<Gate> observed = [];
        for (var i = 0; i < cycles; i++)
        {
            beforeTick?.Invoke(device, i);
            clock.Step();
            var access = Assert.Single(typed);
            Assert.Equal(new C64CpuBusTransfer(access.Access is Write or DummyWrite, access.Address, access.Data),
                Assert.Single(physical));
            observed.Add(new(clock.TotalCycles, access, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
            physical.Clear();
            typed.Clear();
        }
        return [.. observed];
    }

    private static Gate Row(long clock, Mos6502.BusCycleAccess access, ushort address, byte data, Registers registers) =>
        new(clock, new(access, address, data), registers);

    /// <summary>Parses the original absolute-addressing case row.</summary>
    /// <param name="row">The original source-derived absolute-addressing case row.</param>
    /// <returns>The parsed original absolute-addressing fixture.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static AbsoluteCase Parse(string row)
    {
        var fields = row.Split(' ');
        var registers = Convert.FromHexString(fields[8]);
        return new(Convert.ToByte(fields[0], 16), Convert.ToUInt16(fields[1], 16), fields[2][0], fields[3],
            Convert.ToUInt16(fields[4], 16), Convert.ToByte(fields[5], 16),
            global::System.String.Equals(fields[6], "----", global::System.StringComparison.Ordinal) ? null : Convert.ToUInt16(fields[6], 16), Convert.ToByte(fields[7], 16),
            new(0x8003, registers[0], registers[1], registers[2], Start.S, registers[3]));
    }

    private sealed record Registers(ushort Pc, byte A, byte X, byte Y, byte S, byte P);
    private sealed record Gate(long Clock, Mos6502.BusCycleTransfer Transfer, Registers Cpu);
    private sealed record AbsoluteCase(byte Opcode, ushort Base, char Index, string Operation, ushort Target,
        byte Data, ushort? DummyAddress, byte DummyData, Registers Terminal);
}
