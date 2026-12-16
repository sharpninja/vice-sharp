using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-04 and TR-CYCLE-001 ac-02/ac-04.
    /// Check data and return-address stack opcodes, including wrapping
    /// both the stack index and the instruction address.
    /// ac-fetch, ac-hold, ac-successor and each stack or return criterion.
    /// 2026-11-26, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
    /// C64HardwareInterruptEntryTests verifies the IRQ transition on the system clock.
    /// FR-MOS6510-OP-PHP-IMP-001 and TEST-MOS6510-OP-PHP-IMP-001.
    /// FR-MOS6510-OP-JSR-ABS-001 and TEST-MOS6510-OP-JSR-ABS-001.
    /// FR-MOS6510-OP-PLP-IMP-001 and TEST-MOS6510-OP-PLP-IMP-001.
    /// FR-MOS6510-OP-RTI-IMP-001 and TEST-MOS6510-OP-RTI-IMP-001.
    /// FR-MOS6510-OP-PHA-IMP-001 and TEST-MOS6510-OP-PHA-IMP-001.
    /// FR-MOS6510-OP-RTS-IMP-001 and TEST-MOS6510-OP-RTS-IMP-001.
    /// FR-MOS6510-OP-PLA-IMP-001 and TEST-MOS6510-OP-PLA-IMP-001.
    /// </summary>
    public static TheoryData<byte, byte, byte, byte, byte, ushort, ushort> StackPaths => new()
    {
        { 0x08, 0xF8, 0x00, 0x65, 0x00, 0, 0x8000 },
        { 0x08, 0x00, 0xEF, 0x65, 0x00, 0, 0xFFFF },
        { 0x48, 0xF8, 0x35, 0x00, 0x00, 0, 0x8000 },
        { 0x48, 0x00, 0x35, 0xFA, 0x00, 0, 0x8000 },
        { 0x68, 0xF8, 0xED, 0x65, 0x00, 0, 0x8000 },
        { 0x68, 0xFF, 0x6F, 0x65, 0x80, 0, 0xFFFF },
        { 0x68, 0xF8, 0xED, 0x65, 0x7F, 0, 0x8000 },
        { 0x28, 0xF8, 0x25, 0x65, 0x00, 0, 0x8000 },
        { 0x28, 0xFF, 0x21, 0x65, 0xFF, 0, 0x8000 },
        { 0x28, 0xF8, 0x25, 0x65, 0xD6, 0, 0x8000 },
        { 0x28, 0xF8, 0x21, 0x65, 0x40, 0, 0x8000 },
        { 0x40, 0xF8, 0x25, 0x65, 0x00, 0x9218, 0x8000 },
        { 0x40, 0xFF, 0x21, 0x65, 0xD6, 0x0000, 0x8000 },
        { 0x40, 0xFD, 0x25, 0x65, 0xE2, 0xFFFF, 0x8000 },
        { 0x60, 0xF8, 0x25, 0x65, 0x00, 0x9218, 0x8000 },
        { 0x60, 0xFE, 0x25, 0x65, 0x00, 0xFFFF, 0x8000 },
        { 0x60, 0xFF, 0x25, 0x65, 0x00, 0x0432, 0x8000 },
        { 0x20, 0xF8, 0x25, 0x65, 0x00, 0x9218, 0x8000 },
        { 0x20, 0x00, 0x25, 0x65, 0x00, 0x9218, 0xFFFE }
    };

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Validate the stack fixtures against a separate bus model.
    /// Acceptance: Reject mistimed or missing bus rows, SP, PC, A or P
    /// changes on the wrong clock, and incorrect read/write hold rules.
    /// </summary>
    [Theory]
    [MemberData(nameof(StackPaths))]
    public void Stack_source_assertions_reject_wrong_mocks(byte opcode, byte sp, byte flags,
        byte a, byte stackData, ushort target, ushort pc)
    {
        var start = new Registers(pc, a, 3, 5, sp, flags);
        var expected = StackOracle(opcode, start, stackData, target);
        var (bus, _) = PrepareStoreBus(expected);
        var (mock, held) = ModelStack(opcode, start, bus);
        Assert.Equal(expected, mock);
        AssertStoreHold(expected, held);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var row = mock[i];
            AssertRejected(expected, mock, i, row with { Clock = row.Clock + 1 });
            AssertRejected(expected, mock, i, row with { Transfer = row.Transfer with { Address = (ushort)(row.Transfer.Address ^ 0x100) } });
            AssertRejected(expected, mock, i, row with { Transfer = row.Transfer with { Data = (byte)(row.Transfer.Data ^ 1) } });
            AssertRejected(expected, mock, i, row with { Transfer = row.Transfer with { Access = row.Transfer.Access == Read ? DummyRead : Read } });
            AssertRejected(expected, mock, i, row with { Cpu = row.Cpu with { S = (byte)(row.Cpu.S ^ 1) } });
            AssertRejected(expected, mock, i, row with { Cpu = row.Cpu with { Pc = (ushort)(row.Cpu.Pc ^ 1) } });
            AssertRejected(expected, mock, i, row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ 0x20) } });
            AssertRejected(expected, mock, i, row with { Cpu = row.Cpu with { A = (byte)(row.Cpu.A ^ 1) } });
            var wrongHold = (bool[])held.Clone();
            wrongHold[i] = !wrongHold[i];
            Assert.ThrowsAny<XunitException>(() => AssertStoreHold(expected, wrongHold));
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the source stack cases to the clocked CPU.
    /// Acceptance: Match bus rows, stored bytes, visible registers, and
    /// the scheduler's read and write hold eligibility.
    /// </summary>
    [Theory]
    [MemberData(nameof(StackPaths))]
    public void Stack_clocked_sequences_match_source(byte opcode, byte sp, byte flags,
        byte a, byte stackData, ushort target, ushort pc)
    {
        var start = new Registers(pc, a, 3, 5, sp, flags);
        var expected = StackOracle(opcode, start, stackData, target);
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
        foreach (var gate in expected.Where(row => row.Transfer.Access == Write))
            Assert.Equal(gate.Transfer.Data, ram.Peek(gate.Transfer.Address));
    }

    /// <summary>Builds the independent ordered stack-operation oracle rows.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="stackData">The original fixture stack byte.</param>
    /// <param name="target">The original target address.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Gate[] StackOracle(byte opcode, Registers start, byte stackData, ushort target)
    {
        var pc = start.Pc;
        var following = unchecked((ushort)(pc + 1));
        var low = (byte)target;
        var high = (byte)(target >> 8);
        var peek = StackAddress(start.S, 0);
        var pull1 = StackAddress(start.S, 1);
        var pull2 = StackAddress(start.S, 2);
        var pull3 = StackAddress(start.S, 3);
        var poppedOnce = start with { S = (byte)pull1 };
        var poppedTwice = start with { S = (byte)pull2 };
        var pulledP = (byte)(stackData | 0x20);
        List<Gate> rows =
        [
            Row(7, Read, pc, opcode, start),
            Row(8, Read, following, opcode == 0x20 ? low : (byte)0xEA, start)
        ];
        switch (opcode)
        {
            case 0x08:
            case 0x48:
                var stackByte = opcode == 0x08 ? (byte)(start.P | 0x30) : start.A;
                var pushed = start with { S = unchecked((byte)(start.S - 1)) };
                rows.Add(Row(9, Write, peek, stackByte, pushed));
                rows.Add(Row(10, Read, following, 0xEA, pushed with { Pc = following }));
                break;
            case 0x28:
            case 0x68:
                rows.Add(Row(9, DummyRead, peek, 0x51, start));
                if (opcode == 0x28)
                {
                    rows.Add(Row(10, Read, pull1, stackData, poppedOnce));
                    rows.Add(Row(11, Read, following, 0xEA, poppedOnce with { Pc = following, P = pulledP }));
                }
                else
                {
                    var pulledA = poppedOnce with { A = stackData };
                    var status = (byte)((start.P & 0x7D) | (stackData & 0x80) | (stackData == 0 ? 2 : 0));
                    rows.Add(Row(10, Read, pull1, stackData, pulledA));
                    rows.Add(Row(11, Read, following, 0xEA, pulledA with { Pc = following, P = status }));
                }
                break;
            case 0x40:
                AppendStackRtiOracleRows(rows, peek, start, pull1, stackData, poppedOnce, pull2, low, poppedTwice, pulledP, pull3, high, target);
                break;
            case 0x60:
                rows.Add(Row(9, DummyRead, peek, 0x51, start));
                rows.Add(Row(10, Read, pull1, low, poppedOnce));
                rows.Add(Row(11, Read, pull2, high, poppedTwice));
                rows.Add(Row(12, Read, target, 0x31, poppedTwice));
                var successor = unchecked((ushort)(target + 1));
                rows.Add(Row(13, Read, successor, 0xEA, poppedTwice with { Pc = successor }));
                break;
            case 0x20:
                AppendStackJsrOracleRows(rows, pc, start, peek, high, target);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(opcode));
        }
        return [.. rows];
    }

    private static ushort StackAddress(byte sp, int offset) => (ushort)(0x100 | ((sp + offset) & 0xFF));

    /// <summary>Runs the independent scripted stack-operation bus model.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="start">The original initial register fixture.</param>
    /// <param name="bus">The existing test bus.</param>
    /// <returns>The original ordered rows and bus-ownership flags.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Gate[] Rows, bool[] Hold) ModelStack(byte opcode, Registers start, BasicBus bus)
    {
        var state = start;
        var next = unchecked((ushort)(start.Pc + 1));
        List<Gate> rows = [];
        List<bool> hold = [];
        byte Sample(ushort address, bool dummy = false)
        {
            var value = bus.Read(address);
            rows.Add(Row(7 + rows.Count, dummy ? DummyRead : Read, address, value, state));
            hold.Add(true);
            return value;
        }

        void Push(byte value)
        {
            var address = (ushort)(256 + state.S);
            state = state with { S = (byte)((state.S + 255) % 256) };
            bus.Write(address, value);
            rows.Add(Row(7 + rows.Count, Write, address, value, state));
            hold.Add(false);
        }

        byte Pull(bool accumulator = false)
        {
            state = state with { S = (byte)((state.S + 1) % 256) };
            var address = (ushort)(256 + state.S);
            var value = bus.Read(address);
            if (accumulator)
                state = state with { A = value };
            rows.Add(Row(7 + rows.Count, Read, address, value, state));
            hold.Add(true);
            return value;
        }

        Sample(start.Pc);
        var fetchByte = Sample(next);
        if (opcode is 0x08 or 0x48)
        {
            Push(opcode == 0x08 ? (byte)(start.P | 0x30) : start.A);
        }
        else
        {
            Sample((ushort)(256 + state.S), dummy: true);
            ModelStackPullOrJump(opcode, start, ref state, ref next, fetchByte, Pull, Sample, Push);
        }
        state = state with { Pc = next };
        Sample(next);
        return ([.. rows], [.. hold]);
    }

    /// <summary>Appends the unchanged JSR stack oracle rows.</summary>
    /// <param name="pc">The opcode address.</param>
    /// <param name="rows">The original ordered oracle rows.</param>
    /// <param name="target">The branch destination.</param>
    /// <param name="high">The target high byte.</param>
    /// <param name="peek">The current stack address.</param>
    /// <param name="start">The initial registers.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendStackJsrOracleRows(List<Gate> rows, ushort pc, Registers start, ushort peek, byte high, ushort target)
    {
        rows.Add(Row(9, DummyRead, peek, 0x51, start));
        var stackedPc = unchecked((ushort)(pc + 2));
        var highPush = start with { Pc = stackedPc, S = unchecked((byte)(start.S - 1)) };
        var lowPush = highPush with { S = unchecked((byte)(start.S - 2)) };
        rows.Add(Row(10, Write, peek, (byte)(stackedPc >> 8), highPush));
        rows.Add(Row(11, Write, StackAddress(start.S, -1), (byte)stackedPc, lowPush));
        rows.Add(Row(12, Read, stackedPc, high, lowPush));
        rows.Add(Row(13, Read, target, 0xEA, lowPush with { Pc = target }));
    }

    /// <summary>Appends the unchanged RTI stack oracle rows.</summary>
    /// <param name="low">The destination low byte.</param>
    /// <param name="peek">The current stack address.</param>
    /// <param name="pull1">The first pull address.</param>
    /// <param name="start">The initial registers.</param>
    /// <param name="pulledP">The pulled status byte.</param>
    /// <param name="target">The destination address.</param>
    /// <param name="poppedTwice">The registers after two pulls.</param>
    /// <param name="rows">The ordered oracle rows.</param>
    /// <param name="pull3">The third pull address.</param>
    /// <param name="poppedOnce">The registers after one pull.</param>
    /// <param name="pull2">The second pull address.</param>
    /// <param name="high">The destination high byte.</param>
    /// <param name="stackData">The fixture stack data.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendStackRtiOracleRows(List<Gate> rows, ushort peek, Registers start, ushort pull1, byte stackData, Registers poppedOnce, ushort pull2, byte low, Registers poppedTwice, byte pulledP, ushort pull3, byte high, ushort target)
    {
        rows.Add(Row(9, DummyRead, peek, 0x51, start));
        rows.Add(Row(10, Read, pull1, stackData, poppedOnce));
        rows.Add(Row(11, Read, pull2, low, poppedTwice with { P = pulledP }));
        var rti = start with { S = (byte)pull3, P = pulledP };
        rows.Add(Row(12, Read, pull3, high, rti));
        rows.Add(Row(13, Read, target, 0xEA, rti with { Pc = target }));
    }

    /// <summary>Runs the original stack pull and jump script through its unchanged local callbacks.</summary>
    /// <param name="Push">The original captured stack-write callback.</param>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="fetchByte">The fetched operand byte.</param>
    /// <param name="Sample">The original captured read callback.</param>
    /// <param name="start">The initial registers.</param>
    /// <param name="next">The original successor address cell.</param>
    /// <param name="state">The original register cell, updated in place.</param>
    /// <param name="Pull">The original captured stack-pull callback.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void ModelStackPullOrJump(byte opcode, Registers start, ref Registers state, ref ushort next, byte fetchByte, Func<bool, byte> Pull, Func<ushort, bool, byte> Sample, Action<byte> Push)
    {
        switch (opcode)
        {
            case 0x28:
                var pulledStatus = Pull(false);
                state = state with { P = (byte)(pulledStatus | 0x20) };
                break;
            case 0x68:
                var data = Pull(true);
                var p = (byte)((start.P & 0x7D) + (data >= 128 ? 128 : 0) + (data == 0 ? 2 : 0));
                state = state with { P = p };
                break;
            case 0x40:
                var status = Pull(false);
                state = state with { P = (byte)(status | 0x20) };
                next = (ushort)(Pull(false) + 256 * Pull(false));
                break;
            case 0x60:
                var address = (ushort)(Pull(false) + 256 * Pull(false));
                Sample(address, false);
                next = unchecked((ushort)(address + 1));
                break;
            case 0x20:
                var stackedPc = unchecked((ushort)(next + 1));
                state = state with { Pc = stackedPc };
                Push((byte)(stackedPc / 256));
                Push((byte)(stackedPc % 256));
                next = (ushort)(fetchByte + 256 * Sample(stackedPc, false));
                break;
        }
    }

}
