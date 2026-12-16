using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>Retains the existing C64InterruptOpcodeContractTests contract declaration and behavior.</summary>
/// <remarks>2026-12-12: FR-MOS6510-OP-CLI-IMP-001 (ac-fetch, ac-marker, ac-hold, ac-successor); FR-MOS6510-OP-SEI-IMP-001 (ac-fetch, ac-marker, ac-hold, ac-successor); TEST-MOS6510-OP-CLI-IMP-001; TEST-MOS6510-OP-SEI-IMP-001; TR-CYCLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed partial class C64InterruptOpcodeContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
    /// ac-marker/ac-hold. Represent VICE's active IRQ transition marker.
    /// </summary>
    private enum IrqInfo : byte { None, Enables, Disables }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
    /// ac-fetch/ac-marker/ac-hold.
    /// TEST-MOS6510-OP-CLI-IMP-001 and TEST-MOS6510-OP-SEI-IMP-001.
    /// Exercise both I inputs, operand and successor hold timing, PC wrap,
    /// and the direct packet while preserving both CPU fetch clocks.
    /// </summary>
    public static TheoryData<byte, bool, string, bool> IrqFlagPaths
    {
        get
        {
            var cases = new TheoryData<byte, bool, string, bool>();
            foreach (byte opcode in new byte[] { 0x58, 0x78 })
                foreach (bool irqMasked in new[] { false, true })
                    foreach (var path in new[] { "none", "opcode", "operand", "operand-mandatory", "successor", "successor-mandatory", "both", "wrap" })
                    {
                        cases.Add(opcode, irqMasked, path, false);
                        if (!string.Equals(path, "wrap", global::System.StringComparison.Ordinal))
                            cases.Add(opcode, irqMasked, path, true);
                    }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 ac-marker and FR-MOS6510-OP-SEI-IMP-001 ac-hold.
    /// Sample the old opcode's IRQ marker at bus access and the installed
    /// opcode and marker again at the end of the clock.
    /// </summary>
    private sealed record IrqFlagGate(long Clock, Mos6502.BusCycleTransfer? Transfer, ushort Pc, byte P,
        byte LastOpcode, IrqInfo AtRead, IrqInfo AtClose, bool SuppressHoldCredit,
        (ushort Address, uint Bytes)? Packet = null);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Check the two interrupt-flag opcodes with an independent fetch model.
    /// Acceptance: Reject an early I update, a stale marker, or incorrect IRQ credit during a hold.
    /// </summary>
    [Theory]
    [MemberData(nameof(IrqFlagPaths))]
    public void Irq_flag_source_assertions_reject_wrong_mocks(byte opcode, bool irqMasked, string path, bool packed)
    {
        var mapped = IrqFlagOracle(opcode, irqMasked, path);
        var expected = packed ? PackFlagOracle(mapped, opcode) : mapped;
        var (bus, _) = PrepareFlagBus(mapped);
        var mock = ModelIrqFlag(opcode, irqMasked, path, bus, packed);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var row = mock[i];
            var wrong = mock.ToArray();
            wrong[i] = row with { Clock = row.Clock + 1, Pc = (ushort)(row.Pc ^ 1) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { P = (byte)(row.P ^ 0x04) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { AtRead = row.AtRead == IrqInfo.None ? IrqInfo.Enables : IrqInfo.None };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { AtClose = row.AtClose == IrqInfo.None ? IrqInfo.Disables : IrqInfo.None };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { LastOpcode = 0xFF, SuppressHoldCredit = !row.SuppressHoldCredit };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { Transfer = row.Transfer.HasValue ? null : new(Read, row.Pc, 0xEA) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (row.Packet.HasValue)
            {
                wrong[i] = row with { Packet = null };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
    /// ac-marker/ac-hold/ac-successor.
    /// Use case: Observe CLI and SEI in the clocked CPU on both sides of bus ownership.
    /// Acceptance: Match the physical reads, I transitions and IRQ markers at each gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(IrqFlagPaths))]
    public void Irq_flag_source_gates_match_clocked_cpu(byte opcode, bool irqMasked, string path, bool packed)
    {
        var mapped = IrqFlagOracle(opcode, irqMasked, path);
        var expected = packed ? PackFlagOracle(mapped, opcode) : mapped;
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var (bus, ram) = PrepareFlagBus(mapped);
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = expected[0].Pc, P = expected[0].P, A = 0x46, X = 0x27, Y = 0x84, S = 0xF7
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var holds = FlagHoldClocks(path);
        clock.Register(new InterruptReadHold(clock, gate => holds.Contains((int)gate),
            path.EndsWith("-mandatory", StringComparison.Ordinal)));
        var atRead = IrqInfo.None;
        Mos6502.CycleExecution? staged = null;
        (ushort Address, uint Bytes)? packet = null;
        if (packed)
        {
            bus.ConnectPackedInstructionReader(ram, address => address == mapped[0].Pc || address == mapped[^1].Pc,
                address =>
                {
                    Assert.Null(packet);
                    var data = ReadInterruptPacket(ram.Peek, address);
                    packet = (address, data);
                    atRead = CurrentInfo(staged!);
                    return data;
                });
        }
        staged = new(cpu, transfer =>
        {
            atRead = CurrentInfo(staged!);
            typed.Add(transfer);
        });
        clock.Register(staged);

        List<IrqFlagGate> actual = [];
        for (var i = 0; i < expected.Length; i++)
        {
            atRead = IrqInfo.None;
            packet = null;
            clock.Step();
            actual.Add(new(clock.TotalCycles, ConfirmInterruptBus(typed, physical), cpu.PC, cpu.P,
                staged.LastOpcode, atRead, CurrentInfo(staged), staged.SuppressHeldIrqCredit, packet));
            Assert.Equal((0x46, 0x27, 0x84, 0xF7), ((int)cpu.A, (int)cpu.X, (int)cpu.Y, (int)cpu.S));
        }
        Assert.Equal(expected, actual);

        IrqInfo CurrentInfo(Mos6502.CycleExecution execution) =>
            cpu.LastOpcodeEnablesIrq ? IrqInfo.Enables :
            execution.LastOpcodeDisablesIrq ? IrqInfo.Disables : IrqInfo.None;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001 ac-successor. Keep marker timing at each independent packed fetch.</summary>
    private static IrqFlagGate[] PackFlagOracle(IrqFlagGate[] mapped, byte opcode)
    {
        var result = mapped.ToArray();
        var reads = Enumerable.Range(0, mapped.Length).Where(i => mapped[i].Transfer.HasValue).ToArray();
        result[reads[0]] = result[reads[0]] with { Transfer = null, Packet = (mapped[0].Pc, 0x5DEA00u | opcode) };
        result[reads[1]] = result[reads[1]] with { Transfer = null, AtRead = IrqInfo.None };
        result[reads[2]] = result[reads[2]] with { Transfer = null, Packet = (mapped[^1].Pc, 0xB65DEAu) };
        return result;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-CLI-IMP-001 ac-successor. Seed distinct surrounding instruction packet bytes.</summary>
    private static (BasicBus Bus, SimpleRam Ram) PrepareFlagBus(IrqFlagGate[] mapped)
    {
        var (bus, ram) = PrepareInterruptRam(mapped.Select(row => row.Transfer));
        ram.Write(unchecked((ushort)(mapped[^1].Pc + 1)), 0x5D);
        ram.Write(unchecked((ushort)(mapped[^1].Pc + 2)), 0xB6);
        return (bus, ram);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
    /// ac-fetch/ac-marker/ac-hold/ac-successor. Supply fixed flag and bus
    /// expectations for the first fetch, second read and successor boundary.
    /// </summary>
    /// <param name="opcode">The existing opcode input.</param>
    /// <param name="irqMasked">The existing irqMasked input.</param>
    /// <param name="path">The existing path input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-MOS6510-OP-CLI-IMP-001 (ac-fetch, ac-marker, ac-hold, ac-successor); FR-MOS6510-OP-SEI-IMP-001 (ac-fetch, ac-marker, ac-hold, ac-successor). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static IrqFlagGate[] IrqFlagOracle(byte opcode, bool irqMasked, string path)
    {
        var cli = opcode == 0x58;
        ushort pc = string.Equals(path, "wrap", global::System.StringComparison.Ordinal) ? (ushort)0xFFFF : (ushort)0x8000;
        ushort next = string.Equals(path, "wrap", global::System.StringComparison.Ordinal) ? (ushort)0x0000 : (ushort)0x8001;
        var inputP = irqMasked ? (byte)0xEF : (byte)0xEB;
        var outputP = cli ? (byte)0xEB : (byte)0xEF;
        var holdsOperand = path is "operand" or "operand-mandatory" or "both";
        var holdsSuccessor = path is "successor" or "successor-mandatory" or "both";
        var earlyMarker = cli && holdsOperand ? IrqInfo.Enables : IrqInfo.None;
        var successorMarker = cli && (holdsSuccessor || (irqMasked && !holdsOperand))
            ? IrqInfo.Enables
            : !cli && !irqMasked ? IrqInfo.Disables : IrqInfo.None;
        long gate = 7;
        List<IrqFlagGate> rows = [];
        if (string.Equals(path, "opcode", global::System.StringComparison.Ordinal))
            rows.Add(new(gate++, null, pc, inputP, 0, IrqInfo.None, IrqInfo.None, false));
        rows.Add(new(gate++, new(Read, pc, opcode), pc, inputP, opcode, IrqInfo.None, IrqInfo.None, !cli));
        if (holdsOperand)
            rows.Add(new(gate++, null, pc, inputP, opcode, IrqInfo.None, earlyMarker, !cli));
        rows.Add(new(gate++, new(Read, next, 0xEA), pc, inputP, opcode, earlyMarker, earlyMarker, !cli));
        if (holdsSuccessor)
            rows.Add(new(gate++, null, next, outputP, opcode, IrqInfo.None, successorMarker, !cli));
        rows.Add(new(gate, new(Read, next, 0xEA), next, outputP, 0xEA, successorMarker, IrqInfo.None, false));
        return [.. rows];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Independent sequential model of
    /// FETCH_OPCODE, CLI, SEI and maincpu_steal_cycles.
    /// </summary>
    /// <param name="opcode">The existing opcode input.</param>
    /// <param name="irqMasked">The existing irqMasked input.</param>
    /// <param name="path">The existing path input.</param>
    /// <param name="bus">The existing bus input.</param>
    /// <param name="packed">The existing packed input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static IrqFlagGate[] ModelIrqFlag(byte opcode, bool irqMasked, string path, IBus bus, bool packed)
    {
        var pc = string.Equals(path, "wrap", global::System.StringComparison.Ordinal) ? (ushort)ushort.MaxValue : (ushort)32768;
        var p = (byte)(0xEB | (irqMasked ? 4 : 0));
        byte lastOpcode = 0;
        var irqInfo = IrqInfo.None;
        var holds = FlagHoldClocks(path);
        List<IrqFlagGate> rows = [];
        byte ReadBus(ushort address, bool startsOpcode)
        {
            var clock = 7 + rows.Count;
            if (holds.Contains(clock))
            {
                if (lastOpcode == 0x58)
                    irqInfo = IrqInfo.Enables;
                rows.Add(new(clock++, null, pc, p, lastOpcode, IrqInfo.None, irqInfo, lastOpcode == 0x78));
            }
            var oldInfo = startsOpcode || !packed ? irqInfo : IrqInfo.None;
            var packet = startsOpcode && packed ? ((ushort, uint)?)(address, ReadInterruptPacket(bus.Peek, address)) : null;
            var value = packet.HasValue ? (byte)packet.Value.Item2 : bus.Read(address);
            if (startsOpcode)
            {
                lastOpcode = value;
                irqInfo = IrqInfo.None;
            }
            rows.Add(new(clock, packed ? null : new(Read, address, value),
                pc, p, lastOpcode, oldInfo, irqInfo, lastOpcode == 0x78, packet));
            return value;
        }

        var instruction = ReadBus(pc, true);
        Assert.Equal(opcode, instruction);
        var followingAddress = unchecked((ushort)(pc + 1));
        ReadBus(followingAddress, false);
        var wasDisabled = (p & 4) != 0;
        if (instruction == 0x58)
        {
            irqInfo = wasDisabled && irqInfo == IrqInfo.None ? IrqInfo.Enables : IrqInfo.None;
            p &= 0xFB;
        }
        else
        {
            irqInfo = wasDisabled ? IrqInfo.None : IrqInfo.Disables;
            p |= 4;
        }
        pc = followingAddress;
        ReadBus(pc, true);
        return [.. rows];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02. Map hold requests to absolute
    /// clock gates, including displacement of the second hold.
    /// </summary>
    private static int[] FlagHoldClocks(string path) => path switch
    {
        "opcode" => [7],
        "operand" or "operand-mandatory" => [8],
        "successor" or "successor-mandatory" => [9],
        "both" => [8, 10],
        _ => []
    };
}
