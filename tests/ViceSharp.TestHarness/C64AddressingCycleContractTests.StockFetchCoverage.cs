using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Enumerate all x64sc
    /// fetch widths at an ordinary page boundary and the last direct start.
    /// </summary>
    public static TheoryData<byte, int, ushort, int> StockSourceFetchCases
    {
        get
        {
            var cases = new TheoryData<byte, int, ushort, int>();
            for (var opcode = 0; opcode < 256; opcode++)
            {
                var width = PinnedFetchWidth(opcode);
                cases.Add((byte)opcode, width, 0x80FE, 0);
                cases.Add((byte)opcode, width, 0xFFFC, 0);
                for (var slot = 1; slot <= width; slot++)
                    cases.Add((byte)opcode, width, 0xFFFC, slot);
            }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05.
    /// Use case: Bind each direct-fetch width and held slot to the actual staged CPU.
    /// Acceptance: Preserve the clocked stock packet, avoid mapped transfers,
    /// and consume the source-defined width with stable closing registers.
    /// </summary>
    [Theory]
    [MemberData(nameof(StockSourceFetchCases))]
    public void StockFetchCoverage_clocked_sequences_match_source(byte opcode, int width, ushort pc, int holdSlot)
    {
        var start = Start with { Pc = pc };
        var ram = new SimpleRam();
        ram.Write(pc, opcode);
        ram.Write((ushort)(pc + 1), 0x31);
        ram.Write((ushort)(pc + 2), 0xD2);
        ram.Write((ushort)(pc + 3), 0xA6);
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        uint? captured = null;
        bus.ConnectPackedInstructionReader(ram, address => address == pc, address =>
        {
            Assert.Null(captured);
            captured = (uint)(ram.Peek(address) | (ram.Peek((ushort)(address + 1)) << 8) |
                (ram.Peek((ushort)(address + 2)) << 16));
            return captured.Value;
        });

        var mappedTransfer = false;
        var cpu = new Mos6502(new C64CpuBusCapture(bus, _ => mappedTransfer = true))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (holdSlot != 0)
            clock.Register(new MappedFetchHold(clock, 6 + holdSlot));
        var execution = new Mos6502.CycleExecution(cpu);
        clock.RegisterStagedCpu(execution);

        var expected = StockFetchOracle(opcode, width, start, holdSlot);
        var observed = new List<StockFetchGate>();
        for (var i = 0; i < expected.Count; i++)
        {
            captured = null;
            mappedTransfer = false;
            clock.Step();
            var registers = new Registers(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            observed.Add(new(clock.TotalCycles, captured, mappedTransfer, execution.CaptureReplayState().Fetch.Ready, registers));
            if (holdSlot > 0 && clock.TotalCycles == 6 + holdSlot)
            {
                ram.Write((ushort)(pc + 1), 0xCE);
                ram.Write((ushort)(pc + 2), 0x2D);
            }
        }

        var fetch = execution.CaptureReplayState().Fetch;
        AssertStockFetch(expected, observed, width, fetch.Opcode, fetch.Low, fetch.High);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05.
    /// Use case: Capture an x86-64 stock packet under the pinned fetch table.
    /// Acceptance: Hold each slot independently, sample the granted opcode
    /// clock once, preserve registers, and reject live mapped reads or wrong width.
    /// </summary>
    [Theory]
    [MemberData(nameof(StockSourceFetchCases))]
    public void StockFetchCoverage_source_assertions_reject_wrong_mocks(byte opcode, int width, ushort pc, int holdSlot)
    {
        var source = new byte[] { opcode, 0x31, 0xD2 };
        byte[]? packet = null;
        var start = Start with { Pc = pc };
        long clock = 7;
        var result = new List<StockFetchGate>();
        for (var slot = 1; slot <= width; slot++)
        {
            if (slot == holdSlot)
            {
                result.Add(new(clock++, null, false, false, start));
                source[1] ^= 0xFF;
                source[2] ^= 0xFF;
            }
            uint? capture = null;
            if (slot == 1)
            {
                packet = source.ToArray();
                capture = (uint)(packet[0] | packet[1] << 8 | packet[2] << 16);
            }
            result.Add(new(clock++, capture, false, slot == width, start));
        }
        var expected = StockFetchOracle(opcode, width, start, holdSlot);
        AssertStockFetch(expected, result, width, packet![0], packet[1], width == 3 ? packet[2] : (byte)0);

        Assert.ThrowsAny<XunitException>(() => AssertStockFetch(expected, result.Skip(1), width, opcode,
            packet[1], width == 3 ? packet[2] : (byte)0));
        var wrong = result.ToArray();
        wrong[^1] = wrong[^1] with { MappedTransfer = true };
        Assert.ThrowsAny<XunitException>(() => AssertStockFetch(expected, wrong, width, opcode, packet[1],
            width == 3 ? packet[2] : (byte)0));
        wrong[^1] = result[^1] with { Ready = false };
        Assert.ThrowsAny<XunitException>(() => AssertStockFetch(expected, wrong, width, opcode, packet[1],
            width == 3 ? packet[2] : (byte)0));
        wrong[^1] = result[^1] with { Captured = 0xFFFFFF };
        Assert.ThrowsAny<XunitException>(() => AssertStockFetch(expected, wrong, width, opcode, packet[1],
            width == 3 ? packet[2] : (byte)0));
        Assert.ThrowsAny<XunitException>(() => AssertStockFetch(expected, result, width, opcode, (byte)(packet[1] ^ 1),
            width == 3 ? packet[2] : (byte)0));
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Distinguish direct capture from a mapped transfer.</summary>
    private sealed record StockFetchGate(long Clock, uint? Captured, bool MappedTransfer, bool Ready, Registers Cpu);

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Pin packed FETCH_OPCODE grant, hold, and width gates.</summary>
    private static IReadOnlyList<StockFetchGate> StockFetchOracle(byte opcode, int width, Registers start, int holdSlot)
    {
        var gates = new List<StockFetchGate>
        {
            new(holdSlot == 1 ? 8 : 7, opcode | (holdSlot == 1 ? 0x2DCE00u : 0xD23100u), false, false, start),
            new(holdSlot is 1 or 2 ? 9 : 8, null, false, width == 2, start)
        };
        if (width == 3)
            gates.Add(new(holdSlot == 0 ? 9 : 10, null, false, true, start));
        if (holdSlot > 0)
            gates.Insert(holdSlot - 1, new(6 + holdSlot, null, false, false, start));
        return gates;
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Keep the requested operand bytes from the initial capture.</summary>
    private static void AssertStockFetch(IReadOnlyList<StockFetchGate> expected, IEnumerable<StockFetchGate> actual,
        int width, byte opcode, byte low, byte high)
    {
        Assert.Equal(expected, actual);
        var packet = Assert.Single(expected, gate => gate.Captured.HasValue).Captured!.Value;
        Assert.Equal((byte)packet, opcode);
        Assert.Equal((byte)(packet >> 8), low);
        Assert.Equal(width == 3 ? (byte)(packet >> 16) : (byte)0, high);
    }
}
