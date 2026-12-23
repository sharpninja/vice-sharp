using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record StackControlObservation(Observation Cpu, (int Clock, ushort Target, int Closed)[] Jumps,
        int[] OverflowSamples, bool EnablesIrq, bool AdmitsMatureIrq);

    private sealed record StackControlBody(Transfer[] Transfers, State[] Closing, State Completed,
        (int Clock, ushort Target, int Closed)[] Jumps);

    /// <summary>2026-12-18. Cross the nine audited control and stack bytes with PC and stack wrapping.</summary>
    public static IEnumerable<object[]> StackControlCases()
    {
        byte[] opcodes = [0x08, 0x20, 0x28, 0x40, 0x48, 0x4C, 0x60, 0x68, 0x6C];
        foreach (var opcode in opcodes)
        for (var variant = 0; variant <= (opcode == 0x20 ? 5 : 4); variant++)
        {
            yield return [opcode, variant, "1541", false];
            yield return [opcode, variant, "vic20", false];
            yield return [opcode, variant, "vic20ntsc", false];
            if (variant < 4)
            {
                yield return [opcode, variant, "vic20", true];
                yield return [opcode, variant, "vic20ntsc", true];
            }
        }
    }

    /// <summary>
    /// 2026-12-18. Prove the fixture rejects wrong transfers, stack data,
    /// closing-register values, jump publication and interrupt effects.
    /// </summary>
    [Theory]
    [MemberData(nameof(StackControlCases))]
    public void Stack_control_comparator_rejects_wrong_observations(byte opcode, int variant, string board, bool packed)
    {
        var expected = ExpectedStackControl(opcode, variant, board, packed);
        CheckStackControl(expected, expected with { Jumps = [.. expected.Jumps] });
        var cpu = expected.Cpu;
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, cpu.Transfers[^1]] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            cpu.Transfers[^1] with { Data = cpu.Transfers[^1].Data ^ 1 }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            cpu.Transfers[^1] with { Address = (ushort)(cpu.Transfers[^1].Address ^ 0x100) }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            cpu.Transfers[^1] with { Clock = cpu.Transfers[^1].Clock + 1 }] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [.. cpu.ClosingClocks.SkipLast(1),
            cpu.ClosingClocks[^1] with { Pc = (ushort)(cpu.ClosingClocks[^1].Pc ^ 1) }] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { S = (byte)(cpu.Completed.S ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 1) } } });
        Reject(expected with { Jumps = expected.Jumps.Length == 0 ? [(3, cpu.Completed.Pc, 2)] : [] });
        if (expected.Jumps is [var jump])
            Reject(expected with { Jumps = [(jump.Clock, jump.Target, jump.Closed + 1)] });
        Reject(expected with { OverflowSamples = expected.OverflowSamples.Length == 0 ? [2] : [1] });
        Reject(expected with { EnablesIrq = !expected.EnablesIrq });
        Reject(expected with { AdmitsMatureIrq = !expected.AdmitsMatureIrq });
        return;

        void Reject(StackControlObservation proposed) =>
            Assert.ThrowsAny<XunitException>(() => CheckStackControl(expected, proposed));
    }

    /// <summary>2026-12-18. Observe stack/control bus callbacks and IRQ marker behavior on each board.</summary>
    /// <remarks>
    /// FR-MOS6502-OP-PHP-IMP-001, TEST-MOS6502-OP-PHP-IMP-001.
    /// FR-MOS6502-OP-JSR-ABS-001, TEST-MOS6502-OP-JSR-ABS-001.
    /// FR-MOS6502-OP-PLP-IMP-001, TEST-MOS6502-OP-PLP-IMP-001.
    /// FR-MOS6502-OP-RTI-IMP-001, TEST-MOS6502-OP-RTI-IMP-001.
    /// FR-MOS6502-OP-PHA-IMP-001, TEST-MOS6502-OP-PHA-IMP-001.
    /// FR-MOS6502-OP-JMP-ABS-001, TEST-MOS6502-OP-JMP-ABS-001.
    /// FR-MOS6502-OP-RTS-IMP-001, TEST-MOS6502-OP-RTS-IMP-001.
    /// FR-MOS6502-OP-PLA-IMP-001, TEST-MOS6502-OP-PLA-IMP-001.
    /// FR-MOS6502-OP-JMP-IND-001, TEST-MOS6502-OP-JMP-IND-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(StackControlCases))]
    public void Stack_control_on_shared_board_matches_pinned_Vice(byte opcode, int variant, string board, bool packed)
    {
        var expected = ExpectedStackControl(opcode, variant, board, packed);
        var jumps = new List<(int, ushort, int)>();
        var soSamples = new List<int>();
        var closed = 0;
        Mos6502? observedCpu = null;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, cpu =>
        {
            observedCpu = cpu;
            if (cpu.SampleDriveOverflowInput is { } sample)
                cpu.SampleDriveOverflowInput = () =>
                {
                    soSamples.Add(closed);
                    sample();
                    if ((variant & 1) != 0)
                        cpu.P |= 0x40;
                };
        }, _ => closed++, (clock, target) => jumps.Add((clock, target, closed)));
        Assert.NotNull(observedCpu);
        var enables = observedCpu.LastOpcodeEnablesIrq;
        if (opcode == 0x28)
            observedCpu.Irq();
        CheckStackControl(expected, new(actual, [.. jumps], [.. soSamples], enables,
            observedCpu.DebugInterruptSequenceRemaining != 0));
    }

    private static void CheckStackControl(StackControlObservation expected, StackControlObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.Jumps, actual.Jumps);
        Assert.Equal(expected.OverflowSamples, actual.OverflowSamples);
        Assert.Equal(expected.EnablesIrq, actual.EnablesIrq);
        Assert.Equal(expected.AdmitsMatureIrq, actual.AdmitsMatureIrq);
    }

    private static StackControlObservation ExpectedStackControl(byte opcode, int variant, string board, bool packed)
    {
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var pc = variant switch { 4 => (ushort)0xFFFF, 5 => (ushort)0x01FD, _ => packed ? (ushort)0xE120 : Start };
        var sp = variant switch { 1 => (byte)0, 2 => (byte)0xFE, _ => (byte)0xFF };
        var status = variant switch { 0 => (byte)0x2D, 2 => (byte)0x21, 3 => (byte)0x25, _ => (byte)0x20 };
        var pulled = variant switch { 0 => (byte)0x80, 1 => (byte)0x14, 2 => (byte)0x02, 3 => (byte)0xFF, _ => (byte)0 };
        var pointer = variant switch { 1 => (ushort)0x12FF, 3 => (ushort)0xFFFF, _ => (ushort)0x1250 };
        State opening = new(pc, InitialA, 2, 3, sp, status);
        var width = opcode is 0x4C or 0x6C ? 3 : 2;
        var low = opcode == 0x20 ? (byte)0x34 : width == 3 ? (byte)(pointer & 0xFF) : (byte)0x57;
        var high = opcode == 0x20 ? (byte)0x04 : width == 3 ? (byte)(pointer >> 8) : (byte)0xC7;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))]
            : width == 3
                ? [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low),
                    new(3, Access.MappedFetch, unchecked((ushort)(pc + 2)), high)]
                : [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), low)];

        var edge = drive && opcode == 0x08 && (variant & 1) != 0;
        var body = opcode switch
        {
            0x4C or 0x6C => ExpectedJumpBody(opcode, opening, pointer),
            0x20 => ExpectedCallBody(opening, drive, low, high, variant == 5),
            0x40 or 0x60 => ExpectedReturnBody(opcode, opening, drive, pulled, variant == 1 ? (ushort)0xFFFF : (ushort)0x1754),
            _ => ExpectedStackBody(opcode, opening, drive, pulled, edge)
        };

        var plp = opcode == 0x28;
        var oldI = (status & 4) != 0;
        var newI = (pulled & 4) != 0;
        Observation cpu = new([.. fetch, .. body.Transfers], body.Closing, body.Completed);
        return new(cpu, body.Jumps, drive && opcode == 0x08 ? [2] : [],
            plp && oldI && !newI, plp && (!newI || !oldI));
    }

    private static StackControlBody ExpectedJumpBody(byte opcode, State opening, ushort pointer)
    {
        var direct = opcode == 0x4C;
        var target = direct ? pointer : (ushort)0x7483;
        var clocks = direct ? 3 : 5;
        Transfer[] body = direct ? [] :
            [new(4, Access.Read, pointer, 0x83),
                new(5, Access.Read, (ushort)((pointer & 0xFF00) | ((pointer + 1) & 0xFF)), 0x74)];
        return new(body, Enumerable.Repeat(opening, clocks).ToArray(),
            opening with { Pc = target }, [(clocks, target, clocks)]);
    }

    private static StackControlBody ExpectedCallBody(State opening, bool drive, byte low, byte high, bool alias)
    {
        var oldSp = opening.S;
        var returnOperand = unchecked((ushort)(opening.Pc + 2));
        var firstPush = (byte)(returnOperand >> 8);
        var secondPush = (byte)(returnOperand & 0xFF);
        var lateHigh = alias ? firstPush : high;
        var target = (ushort)(low | (lateHigh << 8));
        var beforePush = opening with { Pc = returnOperand };
        var afterFirst = beforePush with { S = unchecked((byte)(oldSp - 1)) };
        var afterBoth = beforePush with { S = unchecked((byte)(oldSp - 2)) };
        return new(
            [new(3, Access.DummyRead, ControlStackAddress(oldSp, 0), 0xC7),
                new(drive ? 5 : 4, Access.Write, ControlStackAddress(oldSp, 0), firstPush),
                new(5, Access.Write, ControlStackAddress(oldSp, -1), secondPush),
                new(drive ? 5 : 6, Access.Read, returnOperand, lateHigh)],
            drive ? [opening, opening, opening, beforePush, beforePush, afterBoth]
                : [opening, opening, opening, afterFirst, afterBoth, afterBoth],
            afterBoth with { Pc = target }, [(6, target, 6)]);
    }

    private static StackControlBody ExpectedReturnBody(byte opcode, State opening, bool drive, byte pulled, ushort address)
    {
        var rti = opcode == 0x40;
        var sp = opening.S;
        var low = (byte)(address & 0xFF);
        var high = (byte)(address >> 8);
        var target = rti ? address : unchecked((ushort)(address + 1));
        var afterOne = opening with { S = unchecked((byte)(sp + 1)) };
        var afterTwo = opening with { S = unchecked((byte)(sp + 2)) };
        if (rti)
        {
            var afterStatus = afterOne with { P = (byte)(pulled | 0x20) };
            var afterLow = afterTwo with { P = afterStatus.P };
            var afterHigh = afterStatus with { S = unchecked((byte)(sp + 3)) };
            return new(
                [new(drive ? 6 : 3, Access.DummyRead, ControlStackAddress(sp, 0), 0xC7),
                    new(drive ? 6 : 4, Access.Read, ControlStackAddress(sp, 1), pulled),
                    new(drive ? 6 : 5, Access.Read, ControlStackAddress(sp, 2), low),
                    new(6, Access.Read, ControlStackAddress(sp, 3), high)],
                drive ? Enumerable.Repeat(opening, 6).ToArray() : [opening, opening, opening, afterOne, afterLow, afterHigh],
                afterHigh with { Pc = target }, [(6, target, 6)]);
        }
        return new(
            [new(drive ? 6 : 3, Access.DummyRead, ControlStackAddress(sp, 0), 0xC7),
                new(drive ? 6 : 4, Access.Read, ControlStackAddress(sp, 1), low),
                new(drive ? 6 : 5, Access.Read, ControlStackAddress(sp, 2), high),
                new(6, Access.Read, address, 0xA7)],
            drive ? [opening, opening, opening, opening, opening, afterTwo with { Pc = address }]
                : [opening, opening, opening, afterOne, afterTwo, afterTwo],
            afterTwo with { Pc = target }, [(6, drive ? address : target, drive ? 5 : 6)]);
    }

    private static StackControlBody ExpectedStackBody(byte opcode, State opening, bool drive, byte pulled, bool edge)
    {
        var sp = opening.S;
        var next = unchecked((ushort)(opening.Pc + 1));
        if (opcode is 0x08 or 0x48)
        {
            var afterSample = edge ? opening with { P = (byte)(opening.P | 0x40) } : opening;
            var afterPush = afterSample with { S = unchecked((byte)(sp - 1)) };
            var value = opcode == 0x08 ? (byte)(afterSample.P | 0x30) : afterSample.A;
            return new([new(3, Access.Write, ControlStackAddress(sp, 0), value)],
                [opening, opening, drive ? afterSample : afterPush], afterPush with { Pc = next }, []);
        }

        var stackClock = !drive ? 3 : opcode == 0x28 ? 3 : 4;
        var pullClock = drive && opcode == 0x28 ? 3 : 4;
        var stack = opening with { S = unchecked((byte)(sp + 1)) };
        var afterPull = opcode == 0x68 ? stack with { A = pulled } : stack;
        State[] closing = drive
            ? opcode == 0x28 ? [opening, opening, stack, stack] : [opening, opening, opening, opening]
            : [opening, opening, opening, afterPull];
        var flags = opcode == 0x68 ? WithNz(opening.P, pulled) : (byte)(pulled | 0x20);
        return new([new(stackClock, Access.DummyRead, ControlStackAddress(sp, 0), 0xC7),
                new(pullClock, Access.Read, ControlStackAddress(sp, 1), pulled)],
            closing, afterPull with { Pc = next, P = flags }, []);
    }

    private static ushort ControlStackAddress(byte sp, int delta) => (ushort)(0x100 | unchecked((byte)(sp + delta)));
}
