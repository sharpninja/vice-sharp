using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    /// <summary>
    /// 2026-12-18. NMOS NOP aliases in pinned VICE 6510dtvcore.c:1895-2008,
    /// 2334-2340 and 6510core.c:2507-2630,2992-2998,3392-3394.
    /// </summary>
    private static readonly (byte[] Opcodes, string[] Cases)[] NopLeaves =
    [
        ([0x1A, 0x3A, 0x5A, 0x7A, 0xDA, 0xEA, 0xFA], ["implied"]),
        ([0x80, 0x82, 0x89, 0xC2, 0xE2], ["immediate"]),
        ([0x04, 0x44, 0x64], ["zero-first", "zero-last"]),
        ([0x14, 0x34, 0x54, 0x74, 0xD4, 0xF4], ["zero-index-zero", "zero-index", "zero-wrap"]),
        ([0x0C], ["absolute"]),
        ([0x1C, 0x3C, 0x5C, 0x7C, 0xDC, 0xFC], ["absolute-index-zero", "absolute-index", "absolute-cross", "absolute-wrap"])
    ];

    /// <summary>2026-12-18. Supply one row per NOP alias, address leaf, and board fetch view.</summary>
    public static IEnumerable<object[]> NopCases()
    {
        foreach (var (opcodes, cases) in NopLeaves)
        foreach (var opcode in opcodes)
        foreach (var leaf in cases)
        {
            yield return [opcode, leaf, "vic20", false];
            yield return [opcode, leaf, "vic20ntsc", false];
            yield return [opcode, leaf, "1541", false];
            yield return [opcode, leaf, "vic20", true];
            yield return [opcode, leaf, "vic20ntsc", true];
        }
    }

    /// <summary>
    /// 2026-12-18. Prove the source NOP assertions reject incorrect bus
    /// transfer identity, timing, clocks spent without a read, and register changes.
    /// TEST-MOS6502-OP-NOP-IMP1A-001, TEST-MOS6502-OP-NOP-IMP3A-001,
    /// TEST-MOS6502-OP-NOP-IMP5A-001, TEST-MOS6502-OP-NOP-IMP7A-001,
    /// TEST-MOS6502-OP-NOP-IMPDA-001, TEST-MOS6502-OP-NOP-IMP-001,
    /// TEST-MOS6502-OP-NOP-IMPFA-001, TEST-MOS6502-OP-NOP-IMM80-001,
    /// TEST-MOS6502-OP-NOP-IMM82-001, TEST-MOS6502-OP-NOP-IMM89-001,
    /// TEST-MOS6502-OP-NOP-IMMC2-001, TEST-MOS6502-OP-NOP-IMME2-001,
    /// TEST-MOS6502-OP-NOP-ZP04-001, TEST-MOS6502-OP-NOP-ZP44-001,
    /// TEST-MOS6502-OP-NOP-ZP64-001, TEST-MOS6502-OP-NOP-ZPX14-001,
    /// TEST-MOS6502-OP-NOP-ZPX34-001, TEST-MOS6502-OP-NOP-ZPX54-001,
    /// TEST-MOS6502-OP-NOP-ZPX74-001, TEST-MOS6502-OP-NOP-ZPXD4-001,
    /// TEST-MOS6502-OP-NOP-ZPXF4-001, TEST-MOS6502-OP-NOP-ABS0C-001,
    /// TEST-MOS6502-OP-NOP-ABSX1C-001, TEST-MOS6502-OP-NOP-ABSX3C-001,
    /// TEST-MOS6502-OP-NOP-ABSX5C-001, TEST-MOS6502-OP-NOP-ABSX7C-001,
    /// TEST-MOS6502-OP-NOP-ABSXDC-001, TEST-MOS6502-OP-NOP-ABSXFC-001.
    /// </summary>
    [Theory]
    [MemberData(nameof(NopCases))]
    public void Nop_source_comparator_rejects_wrong_bus_and_state(byte opcode, string path, string board, bool packed)
    {
        var expected = ExpectedNop(opcode, path, board, packed);
        var first = expected.Transfers[0];
        CheckNop(expected, expected with { Transfers = [.. expected.Transfers], ClosingClocks = [.. expected.ClosingClocks] });
        Reject(expected with { Transfers = [.. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, new(expected.ClosingClocks.Length, Access.Read, 0x0060, 0xFF)] });
        Reject(expected with { Transfers = [first with { Clock = first.Clock + 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Data = first.Data ^ 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Address = (ushort)(first.Address + 1) }, .. expected.Transfers.Skip(1)] });
        var last = expected.Transfers[^1];
        var wrongOperation = last.Kind == Access.DummyRead ? Access.Read : Access.Write;
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1), last with { Kind = wrongOperation }] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1)] });
        Reject(expected with { Completed = expected.Completed with { Pc = (ushort)(expected.Completed.Pc + 1) } });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 0x80) } });
        Reject(expected with { Completed = expected.Completed with { A = (byte)(expected.Completed.A ^ 1) } });
        return;

        void Reject(Observation actual) => Assert.ThrowsAny<XunitException>(() => CheckNop(expected, actual));
    }

    private static void CheckNop(Observation expected, Observation actual)
    {
        Assert.Equal(expected.Transfers.Select(AsPhysicalNopTransfer), actual.Transfers.Select(AsPhysicalNopTransfer));
        Assert.Equal(expected.ClosingClocks, actual.ClosingClocks);
        Assert.Equal(expected.Completed, actual.Completed);
    }

    /// <summary>
    /// 2026-12-18. Bind the source observations to the shared MOS6502
    /// via the VIC-20 PAL, NTSC and 1541 machine builders.
    /// </summary>
    /// <remarks>
    /// FR-MOS6502-OP-NOP-IMP1A-001, FR-MOS6502-OP-NOP-IMP3A-001,
    /// FR-MOS6502-OP-NOP-IMP5A-001, FR-MOS6502-OP-NOP-IMP7A-001,
    /// FR-MOS6502-OP-NOP-IMPDA-001, FR-MOS6502-OP-NOP-IMP-001,
    /// FR-MOS6502-OP-NOP-IMPFA-001, FR-MOS6502-OP-NOP-IMM80-001,
    /// FR-MOS6502-OP-NOP-IMM82-001, FR-MOS6502-OP-NOP-IMM89-001,
    /// FR-MOS6502-OP-NOP-IMMC2-001, FR-MOS6502-OP-NOP-IMME2-001,
    /// FR-MOS6502-OP-NOP-ZP04-001, FR-MOS6502-OP-NOP-ZP44-001,
    /// FR-MOS6502-OP-NOP-ZP64-001, FR-MOS6502-OP-NOP-ZPX14-001,
    /// FR-MOS6502-OP-NOP-ZPX34-001, FR-MOS6502-OP-NOP-ZPX54-001,
    /// FR-MOS6502-OP-NOP-ZPX74-001, FR-MOS6502-OP-NOP-ZPXD4-001,
    /// FR-MOS6502-OP-NOP-ZPXF4-001, FR-MOS6502-OP-NOP-ABS0C-001,
    /// FR-MOS6502-OP-NOP-ABSX1C-001, FR-MOS6502-OP-NOP-ABSX3C-001,
    /// FR-MOS6502-OP-NOP-ABSX5C-001, FR-MOS6502-OP-NOP-ABSX7C-001,
    /// FR-MOS6502-OP-NOP-ABSXDC-001, FR-MOS6502-OP-NOP-ABSXFC-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(NopCases))]
    public void Nop_on_shared_board_CPU_matches_pinned_Vice(byte opcode, string path, string board, bool packed)
    {
        var expected = ExpectedNop(opcode, path, board, packed);
        CheckNop(expected, ObserveSourceBoard(expected, board, packed));
    }

    /// <remarks>2026-12-18, FR-MOS6502-OP-STA-ZP-001 ac-store-clock-order.
    /// Observe the ordered transfers present at each board clock boundary.
    /// 2026-12-19, TEST-MOS6502-OP-BRK-IMP-001 ac-shared-binding. Allow a fixture to drive inputs at closing clocks.</remarks>
    private static Observation ObserveSourceBoard(Observation expected, string board, bool packed,
        Action<Mos6502>? configure = null, Action<int>? sampleTransfers = null, Action<int, ushort>? sampleJump = null,
        Action<IMachine, int>? afterCpuTick = null, bool observeDriveFetchClock = false)
    {
        var opening = expected.ClosingClocks[0];
        List<Transfer> transfers;
        IMachine machine;
        if (packed)
        {
            machine = BuildTranslatedVic20(board, expected, out transfers, sampleJump);
        }
        else
        {
            transfers = [];
            var capture = transfers;
            FetchAudit? audit = null;
            var builder = new ArchitectureBuilder(new FixtureRoms());
            machine = string.Equals(board, "1541", StringComparison.Ordinal)
                ? builder.BuildC1541Machine(new C1541Descriptor(), bus => audit = new FetchAudit(bus, capture, sampleJump))
                : builder.BuildVic20Machine(new Vic20Descriptor(board), bus => audit = new FetchAudit(bus, capture, sampleJump));
            Assert.NotNull(audit);
            audit.Clock = machine.Clock;
            audit.Origin = machine.Clock.TotalCycles;
            if (observeDriveFetchClock)
            {
                var driveClock = Assert.IsType<SystemClock>(machine.Clock);
                audit.SourceCycle = () => checked((long)driveClock.CpuBusSourceClock + 1);
            }
            machine.Bus.RegisterDevice(new MappedMemory(machine.Clock, expected.Transfers, expected.Completed.Pc));
        }

        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        cpu.SetNextInstructionAddress(opening.Pc);
        cpu.A = opening.A;
        cpu.X = opening.X;
        cpu.Y = opening.Y;
        cpu.S = opening.S;
        cpu.P = opening.P;
        if (cpu.UsesVic20InstructionCore)
            StartVic20InstructionFixture(machine);
        configure?.Invoke(cpu);
        var closed = 0;
        var closingClocks = new ClosingClockAudit(cpu, sampleTransfers is null && afterCpuTick is null ? null : () =>
        {
            closed++;
            sampleTransfers?.Invoke(transfers.Count(item => item.Kind is Access.Write or Access.DummyWrite));
            afterCpuTick?.Invoke(machine, closed);
        });
        machine.Clock.Register(closingClocks);
        machine.Clock.Step(expected.ClosingClocks.Length);

        return new Observation([.. transfers], [.. closingClocks.States],
            new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P));
    }

    private static Transfer AsPhysicalNopTransfer(Transfer item) =>
        item.Kind == Access.MappedFetch ? item with { Kind = Access.Read } : item;

    /// <summary>
    /// 2026-12-18. The VICE body macros distinguish a true cycle with
    /// no memory callback, grouped drive indexed reads, and an ordinary
    /// drive ABS read from VIC-20 dummy handling.
    /// </summary>
    private static Observation ExpectedNop(byte opcode, string leaf, string board, bool packed)
    {
        const byte dummyValue = 0xC4;
        var pc = packed ? (ushort)0xE120 : Start;
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var finalZeroClock = drive ? 3 : 4;
        var absoluteRead = drive ? Access.Read : Access.DummyRead;
        var (operand, index, width, clocks, length, body) = leaf switch
        {
            "implied" => (0x31, 0x02, 2, 2, 1, Array.Empty<Transfer>()),
            "immediate" => (0x31, 0x02, 2, 2, 2, Array.Empty<Transfer>()),
            "zero-first" => (0x00, 0x02, 2, 3, 2, drive ? [] : new Transfer[] { new(3, Access.DummyRead, 0x00, dummyValue) }),
            "zero-last" => (0xFF, 0x02, 2, 3, 2, drive ? [] : new Transfer[] { new(3, Access.DummyRead, 0xFF, dummyValue) }),
            "zero-index-zero" => (0x62, 0x00, 2, 4, 2, NopIndexed(3, 0x62, finalZeroClock, 0x62)),
            "zero-index" => (0x62, 0x02, 2, 4, 2, NopIndexed(3, 0x62, finalZeroClock, 0x64)),
            "zero-wrap" => (0xFF, 0x02, 2, 4, 2, NopIndexed(3, 0xFF, finalZeroClock, 0x01)),
            "absolute" => (0x1250, 0x02, 3, 4, 3, new Transfer[] { new(4, absoluteRead, 0x1250, dummyValue) }),
            "absolute-index-zero" => (0x12FF, 0x00, 3, 4, 3, new Transfer[] { new(4, Access.DummyRead, 0x12FF, dummyValue) }),
            "absolute-index" => (0x12FD, 0x02, 3, 4, 3, new Transfer[] { new(4, Access.DummyRead, 0x12FF, dummyValue) }),
            "absolute-cross" => (0x12FE, 0x02, 3, 5, 3, NopIndexed(4, 0x1200, 5, 0x1300)),
            "absolute-wrap" => (0xFFFF, 0x02, 3, 5, 3, NopIndexed(4, 0xFF01, 5, 0x0001)),
            _ => throw new ArgumentOutOfRangeException(nameof(leaf), leaf, null)
        };
        var low = unchecked((byte)operand);
        var high = width == 3 ? (byte)(operand >> 8) : (byte)0x57;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))]
            : width == 3
                ? [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, (ushort)(pc + 1), low),
                    new(3, Access.MappedFetch, (ushort)(pc + 2), high)]
                : [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, (ushort)(pc + 1), low)];
        State opening = new(pc, InitialA, (byte)index, 0x27, InitialS, InitialP);
        return new([.. fetch, .. body], Enumerable.Repeat(opening, clocks).ToArray(),
            opening with { Pc = (ushort)(pc + length) });
    }

    private static Transfer[] NopIndexed(int dummyClock, ushort dummy, int targetClock, ushort target) =>
        [new(dummyClock, Access.DummyRead, dummy, 0xC4), new(targetClock, Access.DummyRead, target, 0xC4)];
}
