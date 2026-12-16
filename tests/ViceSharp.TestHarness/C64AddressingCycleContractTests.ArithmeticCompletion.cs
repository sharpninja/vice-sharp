using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ADC-ABS-001 and FR-MOS6510-OP-SBC-ABS-001
    /// ac-completion and the corresponding 15 ADC/SBC variants. Include all
    /// operand paths, both fetch modes, independently held body and successor
    /// reads, and instruction-PC wrap.
    /// </summary>
    /// <value>The original ordered source-derived theory inputs.</value>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    public static TheoryData<byte, string, byte, byte, byte, byte, byte, string, int> ArithmeticCompletionCases
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte, byte, string, int>();
            foreach (var row in ArithmeticPaths)
            {
                var (opcode, path, a, operand, p, result, flags) = row.Data;
                foreach (var mode in new[] { "mapped", "packed", "wrap" })
                {
                    if (global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) && path.Contains('-', StringComparison.Ordinal))
                        continue;
                    data.Add(opcode, path, a, operand, p, result, flags, mode, 0);
                    var (start, width) = ArithmeticCompletionStart(path, a, p, mode);
                    var pinned = ReadPathOracle(opcode, path, operand, start, start, start);
                    for (var hold = 7 + width; hold <= pinned[^1].Clock; hold++)
                        data.Add(opcode, path, a, operand, (byte)(p ^ 0x14), result, (byte)(flags ^ 0x14), mode, hold);
                }
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ADC-ABS-001 and FR-MOS6510-OP-SBC-ABS-001
    /// ac-completion, FR-MOS6510-TIMING-001 ac-05.
    /// Use case: Check arithmetic through a granted or held successor using the scripted CPU.
    /// Acceptance: Reject an early ALU update, shifted address, wrong preserved status, missing clock,
    /// mapped read instead of capture, or transfer during a hold.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="a">The initial accumulator value.</param>
    /// <param name="operand">The fixture operand byte.</param>
    /// <param name="p">The initial status byte.</param>
    /// <param name="result">The expected result byte.</param>
    /// <param name="flags">The expected status byte.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(ArithmeticCompletionCases))]
    public void ArithmeticCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        byte a, byte operand, byte p, byte result, byte flags, string mode, int holdClock)
    {
        var (start, width) = ArithmeticCompletionStart(path, a, p, mode);
        var pinned = ReadPathOracle(opcode, path, operand, start, start, start with { A = result, P = flags });
        var expected = ReadCompletionOracle(pinned, width, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock);
        var (script, sampledOperand) = ScriptReadPath(path, start, pinned);
        var (actualA, actualP) = ModelArithmetic(a, sampledOperand, p, subtract: opcode >= 0xE0);
        var terminal = start with { Pc = script[^1].Transfer.Address, A = actualA, P = actualP };
        var ram = PrepareReadCompletionRam(pinned);
        List<ReadCompletionGate> mock = [];
        for (var index = 0; index < script.Length; index++)
        {
            var row = script[index];
            var successor = index == script.Length - 1;
            var directlyFetched = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal) && (index < width || successor);
            var cpu = successor ? terminal : start;
            if (row.Clock == holdClock)
                mock.Add(new(row.Clock, null, null, cpu));
            var packet = directlyFetched && (index == 0 || successor)
                ? ((ushort Address, uint Bytes)?)(row.Transfer.Address, ReadSuccessorPacket(ram, row.Transfer.Address)) : null;
            mock.Add(new(row.Clock + (holdClock != 0 && row.Clock >= holdClock ? 1 : 0),
                directlyFetched ? null : row.Transfer, packet, cpu));
        }
        AssertReadCompletion(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Skip(1)));
        var altered = mock.ToArray();
        altered[^1] = altered[^1] with { Cpu = terminal with { P = (byte)(terminal.P ^ 0x10) } };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, altered));
        altered[^1] = mock[^1] with { Cpu = terminal with { Pc = unchecked((ushort)(terminal.Pc + 1)) } };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, altered));
        altered[^1] = mock[^1] with { Packet = null, Bus = null };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, altered));
        altered[^1] = mock[^1];
        altered[width - 1] = altered[width - 1] with { Cpu = terminal };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, altered));
        if (holdClock != 0)
        {
            altered[width - 1] = mock[width - 1];
            var held = holdClock - 7;
            altered[held] = altered[held] with { Bus = script[held].Transfer };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, altered));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ADC-ABS-001 and FR-MOS6510-OP-SBC-ABS-001
    /// ac-completion, FR-MOS6510-TIMING-001 ac-05.
    /// Use case: Run the same NMOS arithmetic cases on the staged CPU and shared bus.
    /// Acceptance: Preserve each earlier gate, publish the result at completion, and fetch
    /// from the committed PC on the first granted clock of the chosen path.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="a">The initial accumulator value.</param>
    /// <param name="operand">The fixture operand byte.</param>
    /// <param name="p">The initial status byte.</param>
    /// <param name="result">The expected result byte.</param>
    /// <param name="flags">The expected status byte.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(ArithmeticCompletionCases))]
    public void ArithmeticCompletion_clocked_sequences_match_source(byte opcode, string path,
        byte a, byte operand, byte p, byte result, byte flags, string mode, int holdClock)
    {
        var (start, width) = ArithmeticCompletionStart(path, a, p, mode);
        var pinned = ReadPathOracle(opcode, path, operand, start, start, start with { A = result, P = flags });
        var expected = ReadCompletionOracle(pinned, width, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock);
        var actual = CaptureReadCompletion(pinned, start, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock, expected.Length);
        AssertReadCompletion(expected, actual);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Capture bus activity, packed fetches, and registers through the successor.
    /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-LXA-IMM-001 ac-rdy/ac-successor.
    /// Observe the opcode marker after the clock, including a mandatory hold on either fetch.
    /// </summary>
    private static List<ReadCompletionGate> CaptureReadCompletion(Gate[] pinned, Registers start, bool packed,
        int holdClock, int count, bool mandatory = false, Action<Mos6502.CycleExecution>? afterGate = null)
    {
        var ram = PrepareReadCompletionRam(pinned);
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        (ushort Address, uint Bytes)? capture = null;
        if (packed)
        {
            bus.ConnectPackedInstructionReader(ram, address => address == start.Pc || address == pinned[^1].Transfer.Address,
                address =>
                {
                    Assert.Null(capture);
                    var packet = ReadSuccessorPacket(ram, address);
                    capture = (address, packet);
                    return packet;
                });
        }
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (holdClock != 0)
            clock.Register(new HeldOpcodeStealer(clock, holdClock, mandatory));
        var engine = new Mos6502.CycleExecution(cpu, typed.Add);
        clock.RegisterStagedCpu(engine);
        List<ReadCompletionGate> actual = [];
        for (var index = 0; index < count; index++)
        {
            capture = null;
            typed.Clear();
            physical.Clear();
            clock.Step();
            Mos6502.BusCycleTransfer? transfer = null;
            if (typed.Count != 0)
            {
                transfer = Assert.Single(typed);
                var write = transfer.Value.Access is Mos6502.BusCycleAccess.Write or Mos6502.BusCycleAccess.DummyWrite;
                Assert.Equal(new C64CpuBusTransfer(write, transfer.Value.Address, transfer.Value.Data), Assert.Single(physical));
                if (write)
                    Assert.Equal(transfer.Value.Data, ram.Peek(transfer.Value.Address));
            }
            else
                Assert.Empty(physical);
            actual.Add(new(clock.TotalCycles, transfer, capture, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
            afterGate?.Invoke(engine);
        }
        return actual;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ADC-ABS-001 ac-completion. Keep the closing state and mapped or packed access in one observation.</summary>
    private sealed record ReadCompletionGate(long Clock, Mos6502.BusCycleTransfer? Bus,
        (ushort Address, uint Bytes)? Packet, Registers Cpu);

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Start wrap cases so the successor address is exactly zero.</summary>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="a">The initial accumulator value.</param>
    /// <param name="p">The initial status byte.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <returns>The original initial registers and instruction width.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Registers Start, int Width) ArithmeticCompletionStart(string path, byte a, byte p, string mode)
    {
        var width = path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - width) : LogicStart.Pc;
        return (LogicStart with { Pc = pc, A = a, P = p }, width);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ADC-ABS-001 ac-completion. Use known fixture bytes and a distinct successor packet.</summary>
    private static SimpleRam PrepareReadCompletionRam(Gate[] pinned)
    {
        var ram = new SimpleRam();
        foreach (var row in pinned)
            if (row.Transfer.Access is Mos6502.BusCycleAccess.Read or Mos6502.BusCycleAccess.DummyRead)
                ram.Write(row.Transfer.Address, row.Transfer.Data);
        var successor = pinned[^1].Transfer.Address;
        ram.Write((ushort)(successor + 1), 0x5D);
        ram.Write((ushort)(successor + 2), 0xB6);
        return ram;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Project the same VICE source gates through each fetch mode and optional hold.
    /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 ac-rdy. A withheld first fetch keeps the original CPU state.
    /// </summary>
    private static ReadCompletionGate[] ReadCompletionOracle(Gate[] pinned, int width, bool packed, int holdClock,
        bool advanceBeforeBody = false)
    {
        var rows = pinned.Select(row => new ReadCompletionGate(row.Clock, row.Transfer, null, row.Cpu)).ToList();
        if (packed)
        {
            var overlapsSuccessor = pinned[0].Transfer.Address + 1 == pinned[^1].Transfer.Address;
            var third = width == 3 ? pinned[2].Transfer.Data : overlapsSuccessor ? 0x5D : 0xEA;
            var opcodePacket = (uint)(pinned[0].Transfer.Data | pinned[1].Transfer.Data << 8 | third << 16);
            rows[0] = rows[0] with { Bus = null, Packet = (pinned[0].Transfer.Address, opcodePacket) };
            for (var index = 1; index < width; index++)
                rows[index] = rows[index] with { Bus = null };
            rows[^1] = rows[^1] with { Bus = null, Packet = (pinned[^1].Transfer.Address, 0xB65DEAu) };
        }
        if (holdClock != 0)
        {
            var index = holdClock - 7;
            if (rows[index].Bus?.Access is Mos6502.BusCycleAccess.Write or Mos6502.BusCycleAccess.DummyWrite)
                return [.. rows];
            var commitBeforeHold = index == rows.Count - 1 || advanceBeforeBody && index == width;
            var heldCpu = commitBeforeHold || index == 0 ? rows[index].Cpu : rows[index - 1].Cpu;
            var held = rows[index] with { Bus = null, Packet = null, Cpu = heldCpu };
            for (var later = index; later < rows.Count; later++)
                rows[later] = rows[later] with { Clock = rows[later].Clock + 1 };
            rows.Insert(index, held);
        }
        return [.. rows];
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ADC-ABS-001 ac-completion. Use the same full sequence assertion with both providers.</summary>
    private static void AssertReadCompletion(IEnumerable<ReadCompletionGate> expected,
        IEnumerable<ReadCompletionGate> observed) => Assert.Equal(expected, observed);
}
