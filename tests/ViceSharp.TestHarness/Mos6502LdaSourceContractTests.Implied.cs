using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.Vic20.Vic20NativeSnapshotStagingTests;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record ImpliedObservation(Observation Cpu, long[] OverflowEdges, bool EnablesIrq);

    /// <summary>
    /// 2026-12-18. Exercise every source-derived implied register and flag byte
    /// on mapped and translated fetches, including modulo-256 data and PC wrap.
    /// </summary>
    public static IEnumerable<object[]> ImpliedCases()
    {
        byte[] opcodes = [0x18, 0x38, 0x58, 0x78, 0x88, 0x8A, 0x98, 0x9A, 0xA8,
            0xAA, 0xB8, 0xBA, 0xC8, 0xCA, 0xD8, 0xE8, 0xF8];
        byte[] values = [0, 1, 0x7E, 0x7F, 0x80, 0xFF];
        (string Board, bool Packed, bool Wrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true), ("vic20", false, false),
            ("vic20", false, true), ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];
        foreach (var opcode in opcodes)
        foreach (var value in values)
        foreach (var (board, packed, wrap) in profiles)
            yield return [opcode, value, board, packed, wrap];
    }

    /// <summary>2026-12-18. Reject implied-operation timing, register and SO/IRQ mutations.</summary>
    [Theory]
    [MemberData(nameof(ImpliedCases))]
    public void Implied_comparator_rejects_wrong_results(byte opcode, byte value, string board, bool packed, bool wrap)
    {
        var expected = ExpectedImplied(opcode, value, board, packed, wrap);
        CheckImplied(expected, expected with { OverflowEdges = [.. expected.OverflowEdges] });
        var cpu = expected.Cpu;
        Reject(expected with { Cpu = cpu with { Transfers = [cpu.Transfers[0] with { Clock = 3 }, .. cpu.Transfers.Skip(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, new(2, Access.Write, 0, 0)] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [cpu.ClosingClocks[0]] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [cpu.ClosingClocks[0],
            cpu.ClosingClocks[1] with { P = (byte)(cpu.ClosingClocks[1].P ^ 1) }] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Pc = cpu.ClosingClocks[0].Pc } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { A = (byte)(cpu.Completed.A ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { X = (byte)(cpu.Completed.X ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Y = (byte)(cpu.Completed.Y ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { S = (byte)(cpu.Completed.S ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 1) } } });
        Reject(expected with { OverflowEdges = expected.OverflowEdges.Length == 0 ? [2] : [] });
        if (expected.OverflowEdges.Length != 0)
            Reject(expected with { OverflowEdges = [1] });
        Reject(expected with { EnablesIrq = !expected.EnablesIrq });
        return;

        void Reject(ImpliedObservation actual) => Assert.ThrowsAny<XunitException>(() => CheckImplied(expected, actual));
    }

    /// <summary>2026-12-18. Observe implied register and flag operations through the shared machine CPU.</summary>
    /// <remarks>
    /// FR-MOS6502-OP-CLC-IMP-001, TEST-MOS6502-OP-CLC-IMP-001.
    /// FR-MOS6502-OP-CLD-IMP-001, TEST-MOS6502-OP-CLD-IMP-001.
    /// FR-MOS6502-OP-CLI-IMP-001, TEST-MOS6502-OP-CLI-IMP-001.
    /// FR-MOS6502-OP-CLV-IMP-001, TEST-MOS6502-OP-CLV-IMP-001.
    /// FR-MOS6502-OP-DEX-IMP-001, TEST-MOS6502-OP-DEX-IMP-001.
    /// FR-MOS6502-OP-DEY-IMP-001, TEST-MOS6502-OP-DEY-IMP-001.
    /// FR-MOS6502-OP-INX-IMP-001, TEST-MOS6502-OP-INX-IMP-001.
    /// FR-MOS6502-OP-INY-IMP-001, TEST-MOS6502-OP-INY-IMP-001.
    /// FR-MOS6502-OP-SEC-IMP-001, TEST-MOS6502-OP-SEC-IMP-001.
    /// FR-MOS6502-OP-SED-IMP-001, TEST-MOS6502-OP-SED-IMP-001.
    /// FR-MOS6502-OP-SEI-IMP-001, TEST-MOS6502-OP-SEI-IMP-001.
    /// FR-MOS6502-OP-TAX-IMP-001, TEST-MOS6502-OP-TAX-IMP-001.
    /// FR-MOS6502-OP-TAY-IMP-001, TEST-MOS6502-OP-TAY-IMP-001.
    /// FR-MOS6502-OP-TSX-IMP-001, TEST-MOS6502-OP-TSX-IMP-001.
    /// FR-MOS6502-OP-TXA-IMP-001, TEST-MOS6502-OP-TXA-IMP-001.
    /// FR-MOS6502-OP-TXS-IMP-001, TEST-MOS6502-OP-TXS-IMP-001.
    /// FR-MOS6502-OP-TYA-IMP-001, TEST-MOS6502-OP-TYA-IMP-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(ImpliedCases))]
    public void Implied_on_shared_board_matches_pinned_Vice(byte opcode, byte value, string board, bool packed, bool wrap)
    {
        var expected = ExpectedImplied(opcode, value, board, packed, wrap);
        var edges = new List<long>();
        Func<bool>? readIrqEnable = null;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, cpu =>
        {
            var origin = cpu.ExecutedCycles;
            if (cpu.DiscardDriveOverflowEdge is { } discard)
                cpu.DiscardDriveOverflowEdge = () =>
                {
                    edges.Add(cpu.ExecutedCycles - origin);
                    discard();
                };
            readIrqEnable = () => cpu.LastOpcodeEnablesIrq;
        });
        Assert.NotNull(readIrqEnable);
        CheckImplied(expected, new(actual, [.. edges], readIrqEnable()));
    }

    private static void CheckImplied(ImpliedObservation expected, ImpliedObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.OverflowEdges, actual.OverflowEdges);
        Assert.Equal(expected.EnablesIrq, actual.EnablesIrq);
    }

    private static ImpliedObservation ExpectedImplied(byte opcode, byte value, string board, bool packed, bool wrap)
    {
        var fetch = ExpectedNop(opcode, "implied", board, packed);
        if (wrap)
            fetch = fetch with
            {
                Transfers = [fetch.Transfers[0] with { Address = 0xFFFF }, fetch.Transfers[1] with { Address = 0 }],
                Completed = fetch.Completed with { Pc = 0 }
            };

        var inputP = (byte)((value & 1) == 0 ? 0x20 : 0xEF);
        State opening = new(wrap ? (ushort)0xFFFF : fetch.ClosingClocks[0].Pc,
            0x3C, 0x49, 0x17, 0x32, inputP);
        opening = opcode switch
        {
            0xAA or 0xA8 => opening with { A = value },
            0xE8 or 0xCA or 0x8A or 0x9A => opening with { X = value },
            0xC8 or 0x88 or 0x98 => opening with { Y = value },
            0xBA => opening with { S = value },
            _ => opening
        };
        var completed = opening with { Pc = fetch.Completed.Pc };
        var up = unchecked((byte)(value + 1));
        var down = unchecked((byte)(value - 1));
        completed = opcode switch
        {
            0x18 => completed with { P = (byte)(inputP & ~0x01) },
            0x38 => completed with { P = (byte)(inputP | 0x01) },
            0x58 => completed with { P = (byte)(inputP & ~0x04) },
            0x78 => completed with { P = (byte)(inputP | 0x04) },
            0xD8 => completed with { P = (byte)(inputP & ~0x08) },
            0xF8 => completed with { P = (byte)(inputP | 0x08) },
            0xB8 => completed with { P = (byte)(inputP & ~0x40) },
            0x9A => completed with { S = value },
            0xE8 => completed with { X = up, P = WithNz(inputP, up) },
            0xCA => completed with { X = down, P = WithNz(inputP, down) },
            0xC8 => completed with { Y = up, P = WithNz(inputP, up) },
            0x88 => completed with { Y = down, P = WithNz(inputP, down) },
            0xAA or 0xBA => completed with { X = value, P = WithNz(inputP, value) },
            0xA8 => completed with { Y = value, P = WithNz(inputP, value) },
            0x8A or 0x98 => completed with { A = value, P = WithNz(inputP, value) },
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        long[] edges = opcode == 0xB8 && string.Equals(board, "1541", StringComparison.Ordinal) ? [2] : [];
        return new(fetch with { ClosingClocks = [opening, opening], Completed = completed },
            edges, opcode == 0x58 && (inputP & 0x04) != 0);
    }

    private static byte WithNz(byte status, byte result) =>
        (byte)((status & ~0x82) | (result & 0x80) | (result == 0 ? 2 : 0));

    /// <summary>2026-12-18. Pinned VICE tests old I and the IRQ age at the instruction boundary.</summary>
    public static TheoryData<byte, bool, bool, int> ImpliedIrqCases() => new()
    {
        { 0x58, true, false, 4 }, { 0x58, true, true, 4 },
        { 0x58, false, false, 2 }, { 0x58, false, true, 2 },
        { 0x78, true, false, 0 }, { 0x78, true, true, 0 },
        { 0x78, false, false, 2 }, { 0x78, false, true, 2 }
    };

    /// <summary>
    /// 2026-12-18. TEST-MOS6502-OP-CLI-IMP-001 and TEST-MOS6502-OP-SEI-IMP-001,
    /// ac-irq-admission. The comparison rejects both early and late admission.
    /// </summary>
    [Theory]
    [InlineData(0x58, true, 4)]
    [InlineData(0x58, false, 2)]
    [InlineData(0x78, true, 0)]
    [InlineData(0x78, false, 2)]
    public void Implied_irq_comparator_rejects_wrong_boundary(byte opcode, bool masked, int clock)
    {
        CheckImpliedIrq(opcode, masked, clock);
        Assert.Throws<EqualException>(() => CheckImpliedIrq(opcode, masked, clock + 1));
        if (clock == 4)
            Assert.Throws<EqualException>(() => CheckImpliedIrq(opcode, masked, 2));
    }

    /// <summary>
    /// 2026-12-18. FR-MOS6502-OP-CLI-IMP-001 and FR-MOS6502-OP-SEI-IMP-001,
    /// ac-irq-admission. Assert a pending IRQ before the first fetch and
    /// observe the first boundary where the production clock admits it.
    /// 2026-12-19, ac-vic20-live-via-timer1-interrupt. The VIC-20 admits
    /// the request at the opening source clock and performs the first dummy
    /// read before that cycle's closing sample. Assert both observations.
    /// </summary>
    [Theory]
    [MemberData(nameof(ImpliedIrqCases))]
    public void Implied_irq_admission_matches_pinned_Vice(byte opcode, bool masked, bool drive, int clock)
    {
        var bus = new BasicBus();
        bus.RegisterDevice(new RamDevice(0, 0x07FF, new byte[2048]));
        bus.Write(Start, opcode);
        bus.Write((ushort)(Start + 1), 0xEA);
        bus.Write((ushort)(Start + 2), 0xEA);
        var irq = new InterruptLine(InterruptType.Irq);
        var transfers = new List<CheckpointTransfer>();
        IBus cpuBus = drive ? bus : new CheckpointBusCapture(bus, transfers.Add);
        var cpu = new Mos6502(cpuBus, useDriveInstructionCoreTiming: drive, useSharedInstructionCoreTiming: true)
        {
            PC = Start, S = 0xFF, P = masked ? (byte)0x24 : (byte)0x20
        };
        var systemClock = new SystemClock(ImpliedFixtureFrequency(drive), cpu, irq);
        systemClock.Register(cpu);
        irq.Assert(new ImpliedIrqSource(), 0);
        var firstAdmission = 0;
        for (var step = 1; step <= 6; step++)
        {
            transfers.Clear();
            systemClock.Step();
            if (cpu.DebugInterruptSequenceRemaining == 0)
                continue;
            firstAdmission = step;
            if (!drive)
            {
                var dummy = Assert.Single(transfers);
                Assert.True(dummy.IsDummy);
                Assert.False(dummy.IsWrite);
                Assert.Equal((ushort)(Start + (clock == 4 ? 2 : 1)), dummy.Address);
                firstAdmission = checked((int)systemClock.TotalCycles - 1);
                Assert.True(firstAdmission > 0);
            }
            break;
        }

        Assert.Equal(clock, ExpectedIrqAdmission(opcode, masked));
        CheckImpliedIrq(opcode, masked, firstAdmission);
    }

    private static int ImpliedFixtureFrequency(bool drive) => drive ? 1_000_000 : 1_108_405;

    private static int ExpectedIrqAdmission(byte opcode, bool masked) => masked
        ? opcode == 0x58 ? 4 : 0
        : 2;

    private static void CheckImpliedIrq(byte opcode, bool masked, int firstAdmission) =>
        Assert.Equal(ExpectedIrqAdmission(opcode, masked), firstAdmission);

    /// <summary>
    /// 2026-12-18, TEST-MOS6502-OP-SEI-IMP-001 ac-irq-allowance-boundary.
    /// Reject loss of the SEI IRQ allowance within the same boundary and
    /// reject an allowance that survives NMI taking that boundary.
    /// </summary>
    [Fact]
    public void Implied_sei_comparator_rejects_stale_or_missing_irq_allowance()
    {
        CheckSeiAllowance(true, false);
        Assert.Throws<TrueException>(() => CheckSeiAllowance(false, false));
        Assert.Throws<FalseException>(() => CheckSeiAllowance(true, true));
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-SEI-IMP-001 ac-irq-allowance-boundary.
    /// Verify rollback preserves the live SEI allowance and that NMI consumes
    /// the instruction boundary before the handler's first fetch.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Implied_sei_allowance_survives_rollback_but_not_nmi(bool drive)
    {
        var bus = new BasicBus();
        bus.RegisterDevice(new RamDevice(0, 0x07FF, new byte[2048]));
        bus.Write(Start, 0x78);
        bus.Write(Start + 1, 0xEA);
        var irq = new InterruptLine(InterruptType.Irq);
        var cpu = new Mos6502(bus, useDriveInstructionCoreTiming: drive, useSharedInstructionCoreTiming: true)
        {
            PC = Start, S = 0xFF, P = 0x20
        };
        var clock = new SystemClock(ImpliedFixtureFrequency(drive), cpu, irq);
        clock.Register(cpu);
        clock.Step(2);

        var restore = cpu.CaptureExecutionRollback();
        cpu.Irq();
        Assert.NotEqual(0, cpu.DebugInterruptSequenceRemaining);
        restore();
        cpu.Irq();
        var admittedAfterRollback = cpu.DebugInterruptSequenceRemaining != 0;
        restore();
        cpu.Nmi();
        cpu.Irq();

        CheckSeiAllowance(admittedAfterRollback, cpu.DebugInterruptSequenceRemaining != 0);
    }

    private static void CheckSeiAllowance(bool admittedAfterRollback, bool admittedAfterNmi)
    {
        Assert.True(admittedAfterRollback);
        Assert.False(admittedAfterNmi);
    }

    private sealed class ImpliedIrqSource : IInterruptSource
    {
        public DeviceId Id => new(0x00FE);
        public DeviceId SourceId => Id;
        public string Name => "Implied opcode IRQ fixture";
        public IReadOnlyList<IInterruptLine> ConnectedLines => [];
        public void Reset() { }
    }
}
