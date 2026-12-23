using ViceSharp.Abstractions;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record BrkObservation(Observation Cpu, (int Clock, ushort Target, int Closed)[] Jumps,
        int? PendingNmiStamp, bool IrqLineAsserted);

    /// <summary>2026-12-19. Cover stacked PC/status, address wrapping and each clock-aged interrupt boundary.</summary>
    public static IEnumerable<object[]> BrkSourceCases()
    {
        for (var variant = 0; variant < 4; variant++)
        {
            foreach (var signal in new[] { "none", "mature-irq", "young-irq" })
                yield return [variant, "1541", false, signal];

            foreach (var board in new[] { "vic20", "vic20ntsc" })
            foreach (var signal in new[] { "none", "young-nmi", "mature-nmi", "older-nmi" })
            {
                yield return [variant, board, false, signal];
                if (variant < 2)
                    yield return [variant, board, true, signal];
            }
        }
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-BRK-IMP-001 ac-mock-controls.
    /// Verify the same assertions reject a damaged stack frame, wrong transfer
    /// ordering, early handler PC and lost or unconsumed interrupt edges.
    /// </summary>
    [Theory]
    [MemberData(nameof(BrkSourceCases))]
    public void Brk_source_comparator_rejects_wrong_stack_and_vector(int variant, string board, bool packed, string signal)
    {
        var expected = ExpectedBrk(variant, board, packed, signal);
        var cpu = expected.Cpu;
        CheckBrk(expected, new(new([.. cpu.Transfers], [.. cpu.ClosingClocks], cpu.Completed),
            [.. expected.Jumps], expected.PendingNmiStamp, expected.IrqLineAsserted));
        var firstPush = packed ? 1 : 2;
        var push = cpu.Transfers[firstPush];
        var lastRead = cpu.Transfers[^1];
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, lastRead] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.Take(firstPush), cpu.Transfers[firstPush + 1],
            push, .. cpu.Transfers.Skip(firstPush + 2)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.Take(firstPush),
            push with { Data = push.Data ^ 1 }, .. cpu.Transfers.Skip(firstPush + 1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            lastRead with { Address = (ushort)(lastRead.Address ^ 4) }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            lastRead with { Clock = lastRead.Clock + 1 }] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [cpu.Completed, .. cpu.ClosingClocks.Skip(1)] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 4) } } });
        Reject(expected with { Jumps = [] });
        Reject(expected with { PendingNmiStamp = expected.PendingNmiStamp is null ? 4 : null });
        Reject(expected with { IrqLineAsserted = !expected.IrqLineAsserted });
        return;

        void Reject(BrkObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckBrk(expected, wrong));
    }

    /// <summary>2026-12-19. Compare exact BRK source clock and interrupt observations.</summary>
    private static void CheckBrk(BrkObservation expected, BrkObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.Jumps, actual.Jumps);
        Assert.Equal(expected.PendingNmiStamp, actual.PendingNmiStamp);
        Assert.Equal(expected.IrqLineAsserted, actual.IrqLineAsserted);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 and TEST-MOS6502-OP-BRK-IMP-001.
    /// ac-brk-stack-and-status, ac-brk-clock-order, ac-brk-vector-arbitration
    /// and ac-shared-binding. Exercise live board IRQ and NMI inputs.
    /// </summary>
    [Theory]
    [MemberData(nameof(BrkSourceCases))]
    public void Brk_on_shared_board_matches_pinned_Vice(int variant, string board, bool packed, string signal)
    {
        var expected = ExpectedBrk(variant, board, packed, signal);
        var jumps = new List<(int, ushort, int)>();
        var pulse = new LiveNmiFixtureSource();
        var closed = 0;
        var origin = 0L;
        SystemClock? clock = null;
        InterruptLine? activeIrq = null;
        var injection = signal switch
        {
            "older-nmi" or "mature-irq" => 3,
            "mature-nmi" => 4,
            "young-nmi" or "young-irq" => 5,
            _ => 0
        };
        var actual = ObserveSourceBoard(expected.Cpu, board, packed,
            sampleJump: (cycle, target) => jumps.Add((cycle, target, closed)),
            afterCpuTick: (machine, ticks) =>
            {
                closed = ticks;
                clock = Assert.IsType<SystemClock>(machine.Clock);
                origin = clock.TotalCycles - ticks;
                if (ticks == injection)
                    activeIrq = InjectBrkSignal(machine, pulse, signal, origin + injection - 1);
            });
        Assert.NotNull(clock);
        var pending = clock.CaptureInterruptTiming().VicNmiAssertionClock;
        CheckBrk(expected, new(actual, [.. jumps], pending is { } stamp ? checked((int)((long)stamp - origin)) : null,
            activeIrq?.IsAsserted == true));
    }

    /// <summary>2026-12-19, ac-brk-vector-arbitration. A VIC-20 pulse can end before the vector selection clock.</summary>
    private static InterruptLine? InjectBrkSignal(IMachine machine, IInterruptSource pulse, string signal, long stamp)
    {
        var role = signal is "mature-irq" or "young-irq" ? DeviceRole.DriveVia : DeviceRole.Via1;
        var source = Assert.IsAssignableFrom<IInterruptSource>(machine.Devices.GetByRole(role));
        var line = Assert.IsType<InterruptLine>(Assert.Single(source.ConnectedLines));
        line.Assert(pulse, stamp);
        if (signal is "mature-irq" or "young-irq")
        {
            Assert.Equal(InterruptType.Irq, line.Type);
            return line;
        }

        Assert.Equal(InterruptType.Nmi, line.Type);
        line.Release(pulse, stamp);
        return null;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-BRK-IMP-001 ac-brk-stack-and-status,
    /// ac-brk-clock-order and ac-brk-vector-arbitration. Independent reads
    /// of 6510dtvcore.c:314-349,1009-1017 and 6510core.c:998-1038.
    /// </summary>
    private static BrkObservation ExpectedBrk(int variant, string board, bool packed, string signal)
    {
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var pc = variant switch { 2 => (ushort)0xFFFF, 3 => (ushort)0x01FD, _ => packed ? (ushort)0xE120 : Start };
        var s = variant == 1 ? (byte)0 : InitialS;
        var p = variant switch { 0 => (byte)0xED, 1 => (byte)0x6B, 2 => (byte)0xB0, _ => (byte)0x24 };
        State opening = new(pc, InitialA, 2, 3, s, p);
        var returnPc = unchecked((ushort)(pc + 2));
        var stacked = opening with { Pc = returnPc, P = (byte)(p | 0x30) };
        var vectoring = stacked with { S = unchecked((byte)(s - 3)), P = (byte)(stacked.P | 4) };
        var vector = signal is "mature-nmi" or "older-nmi" ? (ushort)0xFFFA : (ushort)0xFFFE;
        var target = vector == 0xFFFA ? (ushort)0x5432 : (ushort)0x4619;
        var completed = vectoring with { Pc = target };
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, 0xC75700)]
            : [new(1, Access.MappedFetch, pc, 0), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), 0x57)];
        Transfer[] body =
        [
            new(3, Access.Write, (ushort)(0x0100 + s), (uint)(returnPc >> 8)),
            new(drive ? 3 : 4, Access.Write, (ushort)(0x0100 + unchecked((byte)(s - 1))), (uint)(returnPc & 0xFF)),
            new(5, Access.Write, (ushort)(0x0100 + unchecked((byte)(s - 2))), stacked.P),
            new(6, Access.Read, vector, (uint)(target & 0xFF)),
            new(drive ? 6 : 7, Access.Read, (ushort)(vector + 1), (uint)(target >> 8))
        ];
        var firstStack = stacked with { S = unchecked((byte)(s - (drive ? 2 : 1))) };
        var secondStack = stacked with { S = unchecked((byte)(s - 2)) };
        var thirdStack = stacked with { S = vectoring.S };
        State[] closing = [opening, opening, firstStack, secondStack, thirdStack,
            drive ? completed : vectoring, drive ? completed : vectoring];
        return new(new([.. fetch, .. body], closing, completed), [(drive ? 6 : 7, target, drive ? 5 : 7)],
            string.Equals(signal, "young-nmi", StringComparison.Ordinal) ? 4 : null,
            signal is "mature-irq" or "young-irq");
    }
}
