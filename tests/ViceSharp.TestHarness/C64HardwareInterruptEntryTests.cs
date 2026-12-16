using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05 and TEST-CPU-001 ac-11/ac-12.
/// Check interrupt admission and the full physical frame from pinned x64sc
/// 6510dtvcore.c DO_INTERRUPT and DO_IRQBRK.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-INTERRUPT-001/ac-01, FR-MOS6510-INTERRUPT-001/ac-04, FR-MOS6510-OP-BNE-REL-001/ac-delay, FR-MOS6510-OP-CLI-IMP-001/ac-interrupt-admission, FR-MOS6510-OP-JAM-IMP02-001/ac-reset-and-interrupts, FR-MOS6510-OP-JAM-IMP12-001/ac-reset-and-interrupts, FR-MOS6510-OP-PLP-IMP-001/ac-irq-mask-transition, FR-MOS6510-OP-RTI-IMP-001/ac-restore-status, FR-MOS6510-OP-RTS-IMP-001/ac-hold, FR-MOS6510-OP-SEI-IMP-001/ac-interrupt-admission, TEST-CPU-001/ac-11, TR-CYCLE-001/ac-02, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64HardwareInterruptEntryTests
{
    private enum Entry { None, Irq, Nmi, HijackedIrq }
    private sealed record Fixture(Entry Result = Entry.Irq, byte Opcode = 0xEA, byte Status = 0x39,
        int ExtraNops = 0, int[]? Holds = null, long? IrqStart = 6, long? IrqStop = null,
        long? NmiStart = null, long? NmiStop = null, byte Stack = 0xF8, byte StackStatus = 0x39,
        ushort Pc = 0x8000, byte Operand = 0xEA, ushort? BranchTarget = null, ushort? OldPage = null);
    private sealed record Gate(long Clock, Mos6502.BusCycleTransfer? Transfer, ushort Pc, byte P, byte S);
    private const ushort StackReturn = 0x9018;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05.
    /// FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition/ac-hold,
    /// FR-MOS6510-OP-RTI-IMP-001 ac-restore-status/ac-hold,
    /// FR-MOS6510-OP-RTS-IMP-001 ac-hold, FR-MOS6510-OP-BNE-REL-001 ac-delay,
    /// and FR-MOS6510-OP-JAM-IMP12-001 ac-reset-and-interrupts.
    /// 2026-11-26, FR-MOS6510-OP-CLI-IMP-001 and FR-MOS6510-OP-SEI-IMP-001
    /// ac-interrupt-admission. Verify pending IRQ after a held CLI successor and NMI priority.
    /// Pin source stamps around the admission and vector cutoffs.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-reset-and-interrupts
    /// and the eleven sibling requirements. Exercise each saved JAM byte.
    /// </summary>
    public static TheoryData<string> HardwareEntryPaths => new()
    {
        "early-irq", "late-irq", "masked-irq", "retained-irq", "young-pulse",
        "expired-irq", "nmi", "nmi-pulse", "nmi-priority", "irq-hijack",
        "nmi-too-late", "nmi-after-selection", "held-dummy-one", "held-dummy-two",
        "hold-writes", "held-vector", "held-handler", "held-successor-late-edge",
        "cli-delay", "cli-held", "cli-already-clear", "sei-late-admission",
        "cli-held-successor", "cli-nmi-priority", "sei-nmi-priority",
        "sei-already-set", "wrap-stack", "sei-held-irq-credit", "sei-held-nmi-credit",
        "plp-enables", "plp-disables", "plp-unchanged-clear", "plp-unchanged-mask",
        "plp-held-status", "plp-held-successor", "rti-unmasks", "rti-masks",
        "rti-held-status", "rti-held-low", "rti-held-high", "rti-held-return",
        "rts-held-first-pull", "rts-held-second-pull", "branch-same-irq-late",
        "branch-same-nmi-late", "branch-same-eligible", "branch-cross-threshold",
        "branch-not-taken", "jam-irq-nmi",
        "jam-irq-nmi-02", "jam-irq-nmi-22", "jam-irq-nmi-32", "jam-irq-nmi-42",
        "jam-irq-nmi-52", "jam-irq-nmi-62", "jam-irq-nmi-72", "jam-irq-nmi-92",
        "jam-irq-nmi-b2", "jam-irq-nmi-d2", "jam-irq-nmi-f2"
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05.
    /// Use case: Test the interrupt admission and frame assertions against an independent script.
    /// Acceptance: Reject wrong admission, read kind, status, vector and write clocks.
    /// </summary>
    [Theory]
    [MemberData(nameof(HardwareEntryPaths))]
    public void Hardware_entry_assertions_reject_wrong_mocks(string path)
    {
        var fixture = Pinned(path);
        var expected = Expected(fixture);
        var model = new Model(fixture, TestBus(fixture));
        var actual = model.Run(expected.Length);
        Assert.Equal(expected, actual);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, actual[..^1]));
        for (var i = 0; i < actual.Length; i++)
        {
            var wrong = actual.ToArray();
            var row = actual[i];
            wrong[i] = row with { Pc = (ushort)(row.Pc ^ 1) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { P = (byte)(row.P ^ 0x14) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { S = (byte)(row.S ^ 1) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { Clock = row.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with
            {
                Transfer = row.Transfer is { } transfer
                    ? transfer with { Address = (ushort)(transfer.Address ^ 2), Data = (byte)(transfer.Data ^ 1) }
                    : new(Read, row.Pc, 0xEA)
            };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (row.Transfer is { Access: DummyRead } dummy)
            {
                wrong[i] = row with { Transfer = dummy with { Access = Read } };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
        }
        if (IsJamFixtureOpcode(fixture.Opcode))
        {
            var latch = model.PendingState;
            AssertJammedLines(latch);
            Assert.ThrowsAny<XunitException>(() => AssertJammedLines(latch with { IrqAsserted = false }));
            Assert.ThrowsAny<XunitException>(() => AssertJammedLines(latch with { NmiAsserted = false }));
            Assert.ThrowsAny<XunitException>(() => AssertJammedLines(latch with { IrqPending = true }));
            Assert.ThrowsAny<XunitException>(() => AssertJammedLines(latch with { NmiPending = 8 }));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05.
    /// Use case: Bind the same fixtures to the CPU, combined lines, physical bus and system clock.
    /// Acceptance: Match every CPU gate through the first handler opcode read.
    /// </summary>
    [Theory]
    [MemberData(nameof(HardwareEntryPaths))]
    public void Hardware_entry_matches_clocked_cpu(string path)
    {
        var fixture = Pinned(path);
        var expected = Expected(fixture);
        var bus = TestBus(fixture);
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = fixture.Pc, P = fixture.Status, S = fixture.Stack, A = 0x57, X = 0xCC, Y = 0x03
        };
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var clock = new SystemClock(985248, cpu, irq, nmi);
        clock.AdoptElapsedCycles(6);
        clock.Register(new ScheduledSources(clock, fixture, irq, nmi));
        clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, typed.Add));

        List<Gate> actual = [];
        for (var row = 0; row < expected.Length; row++)
        {
            clock.Step();
            Mos6502.BusCycleTransfer? transfer = null;
            if (typed.Count > 0)
            {
                transfer = Assert.Single(typed);
                Assert.Equal(new C64CpuBusTransfer(transfer.Value.Access == Write, transfer.Value.Address, transfer.Value.Data),
                    Assert.Single(physical));
            }
            else
            {
                Assert.Empty(physical);
            }
            actual.Add(new(clock.TotalCycles, transfer, cpu.PC, cpu.P, cpu.S));
            Assert.Equal((0x57, 0xCC, 0x03), ((int)cpu.A, (int)cpu.X, (int)cpu.Y));
            typed.Clear();
            physical.Clear();
        }
        Assert.Equal(expected, actual);
        foreach (var gate in expected)
        {
            if (gate.Transfer is { Access: Write } write)
                Assert.Equal(write.Data, bus.Peek(write.Address));
        }
        if (IsJamFixtureOpcode(fixture.Opcode))
        {
            var latched = clock.CaptureStagedInterruptClocks();
            AssertJammedLines(new(irq.IsAsserted, nmi.IsAsserted, latched.IrqPending, latched.PendingNmiClock));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP12-001 ac-reset-and-interrupts.
    /// JAM clears pending requests without changing their physical sources.
    /// </summary>
    private sealed record LineState(bool IrqAsserted, bool NmiAsserted, bool IrqPending, long? NmiPending);

    private static void AssertJammedLines(LineState state) => Assert.Equal(new(true, true, false, null), state);

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-reset-and-interrupts. Recognize every source JAM dispatch in the test model.</summary>
    private static bool IsJamFixtureOpcode(byte opcode) =>
        opcode is 0x02 or 0x12 or 0x22 or 0x32 or 0x42 or 0x52 or 0x62 or 0x72 or 0x92 or 0xB2 or 0xD2 or 0xF2;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-06 and TR-CYCLE-001 ac-02.
    /// Supply native source stamps and held reads to the actual clock.
    /// </summary>
    private sealed class ScheduledSources(SystemClock clock, Fixture fixture, IInterruptLine irq, IInterruptLine nmi)
        : IClockedDevice, IInterruptSource, ICpuCycleStealer
    {
        public DeviceId Id => new(0xA107);
        public DeviceId SourceId => Id;
        public string Name => "IRQ and NMI source-clock schedule";
        public ClockPhase Phase => ClockPhase.Phi1;
        public uint ClockDivisor => 1;
        public IReadOnlyList<IInterruptLine> ConnectedLines { get; } = [irq, nmi];
        public bool IsCpuCycleStolen => fixture.Holds?.Contains((int)clock.TotalCycles) == true;
        public bool IsCpuCycleStealMandatory => false;
        public void Tick()
        {
            var stamp = clock.TotalCycles - 1;
            if (fixture.IrqStart == stamp)
                irq.Assert(this, stamp);
            if (fixture.IrqStop == stamp)
                irq.Release(this, stamp);
            if (fixture.NmiStart == stamp)
                nmi.Assert(this, stamp);
            if (fixture.NmiStop == stamp)
                nmi.Release(this, stamp);
        }
        public void Reset()
        {
            irq.Release(this);
            nmi.Release(this);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05.
    /// Choose the expected winner and successor independently of the model.
    /// A stamp is delivered on the following closing gate.
    /// </summary>
    private static Fixture Pinned(string path) => path switch
    {
        "early-irq" => new(),
        "late-irq" => new(ExtraNops: 1, IrqStart: 7),
        "masked-irq" => new(Entry.None, Status: 0x3D),
        "retained-irq" => new(IrqStop: 7),
        "young-pulse" => new(Entry.None, IrqStart: 7, IrqStop: 7),
        "expired-irq" => new(Entry.None, Holds: [8, 9, 10], IrqStop: 7),
        "nmi" => new(Entry.Nmi, Status: 0x3D, IrqStart: null, NmiStart: 6),
        "nmi-pulse" => new(Entry.Nmi, NmiStart: 6, NmiStop: 6, IrqStart: null),
        "nmi-priority" => new(Entry.Nmi, NmiStart: 6),
        "irq-hijack" => new(Entry.HijackedIrq, NmiStart: 11),
        "nmi-too-late" => new(NmiStart: 12),
        "nmi-after-selection" => new(Holds: [14, 15, 16], NmiStart: 14),
        "held-dummy-one" => new(Holds: [9, 10, 11]),
        "held-dummy-two" => new(Holds: [10]),
        "hold-writes" => new(Holds: [11, 12, 13]),
        "held-vector" => new(Holds: [14, 15]),
        "held-handler" => new(Holds: [16]),
        "held-successor-late-edge" => new(ExtraNops: 1, Holds: [9, 10, 11], IrqStart: 9),
        "cli-delay" => new(Opcode: 0x58, Status: 0x3D, ExtraNops: 1),
        "cli-held" => new(Opcode: 0x58, Status: 0x3D, Holds: [8]),
        "cli-already-clear" => new(Opcode: 0x58),
        "cli-held-successor" => new(Opcode: 0x58, Status: 0x3D, ExtraNops: 1, Holds: [9, 10]),
        "cli-nmi-priority" => new(Entry.Nmi, Opcode: 0x58, NmiStart: 6),
        "sei-nmi-priority" => new(Entry.Nmi, Opcode: 0x78, NmiStart: 6),
        "sei-late-admission" => new(Opcode: 0x78),
        "sei-already-set" => new(Entry.None, Opcode: 0x78, Status: 0x3D),
        "wrap-stack" => new(Stack: 0),
        "sei-held-irq-credit" => new(Entry.None, Opcode: 0x78, Holds: [8, 9, 10], IrqStart: 7),
        "sei-held-nmi-credit" => new(Entry.Nmi, Opcode: 0x78, Holds: [8, 9, 10], IrqStart: null, NmiStart: 7),
        "plp-enables" => new(Opcode: 0x28, Status: 0x3D, ExtraNops: 1),
        "plp-disables" => new(Opcode: 0x28, StackStatus: 0x3D),
        "plp-unchanged-clear" => new(Opcode: 0x28),
        "plp-unchanged-mask" => new(Entry.None, Opcode: 0x28, Status: 0x3D, StackStatus: 0x3D),
        "plp-held-status" => new(Opcode: 0x28, Status: 0x3D, ExtraNops: 1, Holds: [10, 11], Stack: 0xFF),
        "plp-held-successor" => new(Opcode: 0x28, StackStatus: 0x3D, Holds: [11, 12]),
        "rti-unmasks" => new(Opcode: 0x40, Status: 0x3D),
        "rti-masks" => new(Entry.None, Opcode: 0x40, StackStatus: 0x3D),
        "rti-held-status" => new(Opcode: 0x40, Status: 0x3D, Holds: [10, 11]),
        "rti-held-low" => new(Opcode: 0x40, Status: 0x3D, Holds: [11, 12], Stack: 0xFE),
        "rti-held-high" => new(Opcode: 0x40, Status: 0x3D, Holds: [12, 13], Stack: 0xFD),
        "rti-held-return" => new(Opcode: 0x40, Status: 0x3D, Holds: [13, 14]),
        "rts-held-first-pull" => new(Opcode: 0x60, Holds: [10, 11], Stack: 0xFF),
        "rts-held-second-pull" => new(Opcode: 0x60, Holds: [11, 12], Stack: 0xFE),
        "branch-same-irq-late" => new(Opcode: 0xD0, Operand: 0x05, BranchTarget: 0x8007, IrqStart: 7, ExtraNops: 1),
        "branch-same-nmi-late" => new(Entry.Nmi, Opcode: 0xD0, Status: 0x3D, Operand: 0x05, BranchTarget: 0x8007,
            IrqStart: null, NmiStart: 7, ExtraNops: 1),
        "branch-same-eligible" => new(Opcode: 0xD0, Operand: 0x05, BranchTarget: 0x8007),
        "branch-cross-threshold" => new(Opcode: 0xD0, Pc: 0x80FC, Operand: 0x04, BranchTarget: 0x8102, OldPage: 0x8002, IrqStart: 8),
        "branch-not-taken" => new(Opcode: 0xD0, Status: 0x3B, Operand: 0x05),
        "jam-irq-nmi" => new(Entry.None, Opcode: 0x12, IrqStart: 6, NmiStart: 8),
        _ when path.StartsWith("jam-irq-nmi-", StringComparison.Ordinal) =>
            new(Entry.None, Opcode: Convert.ToByte(path[^2..], 16), IrqStart: 6, NmiStart: 8),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-04/ac-05.
    /// Fixed bus sequence for the declared winner, including register states at each gate.
    /// </summary>
    /// <param name="fixture">The independent interrupt fixture with its opcode, register, hold and winning-source inputs.</param>
    /// <returns>The independently scripted interrupt gate observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-INTERRUPT-001 ac-04: Keep the independent interrupt-gate oracle as one ordered program with shared clock, PC, status, stack and observation cells. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "FR-MOS6510-INTERRUPT-001 ac-04: Keep the independent interrupt-gate oracle as one ordered program with shared clock, PC, status, stack and observation cells.")]
    private static Gate[] Expected(Fixture fixture)
    {
        long clock = 7;
        var pc = fixture.Pc;
        var p = fixture.Status;
        var s = fixture.Stack;
        List<Gate> gates = [];
        void ReadRow(Mos6502.BusCycleAccess access, ushort address, byte data)
        {
            while (fixture.Holds?.Contains((int)clock) == true)
                gates.Add(new(clock++, null, pc, p, s));
            gates.Add(new(clock++, new(access, address, data), pc, p, s));
        }
        void WriteRow(byte value)
        {
            var address = (ushort)(0x100 + s);
            s = unchecked((byte)(s - 1));
            gates.Add(new(clock++, new(Write, address, value), pc, p, s));
        }

        void PullRow(byte data)
        {
            s = unchecked((byte)(s + 1));
            ReadRow(Read, (ushort)(0x100 + s), data);
        }

        var following = (ushort)(pc + 1);
        if (IsJamFixtureOpcode(fixture.Opcode))
        {
            for (var iteration = 0; iteration < 3; iteration++)
            {
                ReadRow(Read, pc, fixture.Opcode);
                ReadRow(Read, following, fixture.Operand);
                gates.Add(new(clock++, null, pc, p, s));
            }
            return [.. gates];
        }
        ReadRow(Read, pc, fixture.Opcode);
        ReadRow(Read, following, fixture.Operand);
        if (fixture.Opcode is 0x28 or 0x40 or 0x60)
        {
            ReadRow(DummyRead, (ushort)(0x100 + s), 0x51);
            if (fixture.Opcode != 0x60)
            {
                PullRow(fixture.StackStatus);
                p = (byte)(fixture.StackStatus | 0x20);
            }
            if (fixture.Opcode is 0x40 or 0x60)
            {
                PullRow(0x18);
                PullRow(0x90);
                if (fixture.Opcode == 0x60)
                    ReadRow(Read, StackReturn, 0xEA);
            }
        }
        pc = fixture.Opcode switch { 0x40 => StackReturn, 0x60 => StackReturn + 1, 0xD0 => (ushort)(following + 1), _ => following };
        if (fixture.BranchTarget is ushort target)
        {
            ReadRow(DummyRead, pc, 0xEA);
            if (fixture.OldPage is ushort oldPage)
                ReadRow(DummyRead, oldPage, 0xEA);
            pc = target;
        }
        if (fixture.Opcode == 0x58)
            p = 0x39;
        if (fixture.Opcode == 0x78)
            p = 0x3D;
        if (fixture.ExtraNops != 0)
        {
            ReadRow(Read, pc, 0xEA);
            ReadRow(Read, (ushort)(pc + 1), 0xEA);
            pc++;
        }
        if (fixture.Result == Entry.None)
        {
            ReadRow(Read, pc, pc == following ? fixture.Operand : (byte)0xEA);
            return [.. gates];
        }

        var dummyData = pc == following ? fixture.Operand : (byte)0xEA;
        ReadRow(DummyRead, pc, dummyData);
        ReadRow(DummyRead, pc, dummyData);
        p &= 0xEF;
        WriteRow((byte)(pc >> 8));
        WriteRow((byte)pc);
        WriteRow(p);
        if (fixture.Result != Entry.Nmi)
            p |= 4;
        var irqVector = fixture.Result == Entry.Irq;
        ReadRow(Read, irqVector ? (ushort)0xFFFE : (ushort)0xFFFA, irqVector ? (byte)0x34 : (byte)0x78);
        ReadRow(Read, irqVector ? (ushort)0xFFFF : (ushort)0xFFFB, irqVector ? (byte)0x90 : (byte)0xA0);
        p |= 4;
        pc = irqVector ? (ushort)0x9034 : (ushort)0xA078;
        ReadRow(Read, pc, 0xEA);
        return [.. gates];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Seed the program and distinct hardware vectors.
    /// </summary>
    private static BasicBus TestBus(Fixture fixture)
    {
        var ram = new SimpleRam();
        ram.Fill(0xEA);
        ram.Write(fixture.Pc, fixture.Opcode);
        ram.Write((ushort)(fixture.Pc + 1), fixture.Operand);
        if (fixture.Opcode is 0x28 or 0x40 or 0x60)
        {
            var stack = (int)fixture.Stack;
            ram.Write((ushort)(0x100 | stack), 0x51);
            if (fixture.Opcode != 0x60)
                ram.Write((ushort)(0x100 | (++stack & 0xFF)), fixture.StackStatus);
            if (fixture.Opcode is 0x40 or 0x60)
            {
                ram.Write((ushort)(0x100 | (++stack & 0xFF)), 0x18);
                ram.Write((ushort)(0x100 | (++stack & 0xFF)), 0x90);
            }
        }
        ram.Write(0xFFFE, 0x34);
        ram.Write(0xFFFF, 0x90);
        ram.Write(0xFFFA, 0x78);
        ram.Write(0xFFFB, 0xA0);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return bus;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-02/ac-04/ac-05.
    /// Walk VICE's operations sequentially with an independent state and clock.
    /// </summary>
    private sealed class Model(Fixture input, IBus bus)
    {
        private readonly List<Gate> _gates = [];
        private long _clock = 6;
        private ushort _pc = input.Pc;
        private byte _p = input.Status;
        private byte _s = input.Stack;
        private byte _lastOpcode;
        private bool _enables;
        private bool _disables;
        private bool _delays;
        private bool _jammed;
        private long? _irqClock;
        private long? _irqExpiry;
        private long? _nmiClock;
        private bool _irqLevel;
        private bool _nmiLevel;
        private bool _irqPending;
        private int _irqDelay;
        private int _nmiDelay;

        public LineState PendingState => new(_irqLevel, _nmiLevel, _irqPending, _nmiClock);

    /// <summary>Preserves the original Run test or fixture sequence.</summary>
    /// <param name="extent">The original extent test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-INTERRUPT-001/ac-01, FR-MOS6510-INTERRUPT-001/ac-04, FR-MOS6510-OP-BNE-REL-001/ac-delay, FR-MOS6510-OP-CLI-IMP-001/ac-interrupt-admission, FR-MOS6510-OP-JAM-IMP02-001/ac-reset-and-interrupts, FR-MOS6510-OP-JAM-IMP12-001/ac-reset-and-interrupts, FR-MOS6510-OP-PLP-IMP-001/ac-irq-mask-transition, FR-MOS6510-OP-RTI-IMP-001/ac-restore-status, FR-MOS6510-OP-RTS-IMP-001/ac-hold, FR-MOS6510-OP-SEI-IMP-001/ac-interrupt-admission, TEST-CPU-001/ac-11, TR-CYCLE-001/ac-02, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
        public Gate[] Run(int extent)
        {
            while (_gates.Count < extent)
            {
                ObserveSources();
                if (_jammed)
                {
                    _irqPending = false;
                    _nmiClock = null;
                }
                if (!_irqLevel && _irqExpiry <= _clock)
                    _irqPending = false;
                var threshold = _delays ? 3 : 2;
                var nmi = !_jammed && _lastOpcode != 0 && _nmiClock.HasValue && _nmiDelay >= threshold;
                var irq = !_jammed && (_irqLevel || _irqPending) && _irqDelay >= threshold &&
                    ((_p & 4) == 0 || _disables) && !_enables;
                if (!_irqLevel || (!nmi && irq))
                    _irqPending = false;
                if (nmi || irq)
                {
                    ServiceInterrupt(nmi);
                    break;
                }

                _lastOpcode = ReadBus(_pc, Read).Data;
                _enables = false;
                _disables = false;
                _delays = false;
                if (_gates.Count >= extent)
                    break;
                var operand = ReadBus((ushort)(_pc + 1), Read);
                if (_jammed || IsJamFixtureOpcode(_lastOpcode))
                {
                    _jammed = true;
                    CloseAccess(null);
                    continue;
                }
        CompleteFixtureOpcode(operand);
            }
            return [.. _gates];
        }

    /// <summary>Performs the unchanged contiguous CompleteFixtureOpcode sequence for Run.</summary>
    /// <param name="operand">The original operand fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001/ac-01. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private void CompleteFixtureOpcode((byte Data, bool WasHeld) operand)
    {
                if (_lastOpcode == 0x58)
                {
                    _enables = (_p & 4) != 0 && !operand.WasHeld;
                    _p &= 0xFB;
                }
                else if (_lastOpcode == 0x78)
                {
                    _disables = (_p & 4) == 0;
                    _p |= 4;
                }
                else if (_lastOpcode is 0x28 or 0x40 or 0x60)
                {
                    ReadBus((ushort)(256 + _s), DummyRead);
                    if (_lastOpcode != 0x60)
                    {
                        var restored = (byte)(Pop() | 0x20);
                        if (_lastOpcode == 0x28)
                        {
                            _enables = (_p & 4) != 0 && (restored & 4) == 0;
                            _disables = (_p & 4) == 0 && (restored & 4) != 0;
                        }
                        _p = restored;
                    }
                    if (_lastOpcode is 0x40 or 0x60)
                    {
                        var lo = Pop();
                        var hi = Pop();
                        var target = (ushort)(lo + 256 * hi);
                        if (_lastOpcode == 0x60)
                        {
                            ReadBus(target, Read);
                            target++;
                        }
                        _pc = target;
                        return;
                    }
                }
                else if (_lastOpcode == 0xD0)
                {
                    _pc += 2;
                    if ((_p & 2) == 0)
                    {
                        var destination = unchecked((ushort)(_pc + (sbyte)operand.Data));
                        ReadBus(_pc, DummyRead);
                        _delays = (_pc & 0xFF00) == (destination & 0xFF00);
                        if (!_delays)
                            ReadBus((ushort)((_pc & 0xFF00) | (destination & 0xFF)), DummyRead);
                        _pc = destination;
                    }
                    return;
                }
                _pc++;
    }

        private void ServiceInterrupt(bool nmi)
        {
            if (nmi)
                _nmiClock = null;
            ReadBus(_pc, DummyRead);
            ReadBus(_pc, DummyRead);
            _p &= 0xEF;
            Push((byte)(_pc / 256));
            Push((byte)(_pc % 256));
            Push((byte)(_p | 0x20));
            ushort vector = nmi ? (ushort)65530 : (ushort)65534;
            if (!nmi)
            {
                ObserveSources();
                if (_nmiClock is long edge && edge + 2 <= _clock)
                {
                    vector = 65530;
                    _nmiClock = null;
                }
                _p |= 4;
            }
            var low = ReadBus(vector, Read).Data;
            var high = ReadBus((ushort)(vector + 1), Read).Data;
            _p |= 4;
            _pc = (ushort)(low + 256 * high);
            ReadBus(_pc, Read);
        }

        private (byte Data, bool WasHeld) ReadBus(ushort address, Mos6502.BusCycleAccess access)
        {
            var held = false;
            while (input.Holds?.Contains((int)(_clock + 1)) == true)
            {
                ObserveSources();
                _gates.Add(new(++_clock, null, _pc, _p, _s));
                held = true;
            }
            ObserveSources();
            if (held && _irqDelay == 0 && _irqClock < _clock && _lastOpcode != 0x78)
                _irqDelay = 1;
            if (held && _nmiDelay == 0 && _nmiClock < _clock)
                _nmiDelay = 1;
            var value = bus.Read(address);
            CloseAccess(new(access, address, value));
            return (value, held);
        }

        private void Push(byte value)
        {
            var address = (ushort)(256 + _s);
            _s = unchecked((byte)(_s - 1));
            bus.Write(address, value);
            CloseAccess(new(Write, address, value));
        }

        private byte Pop()
        {
            _s = unchecked((byte)(_s + 1));
            return ReadBus((ushort)(256 + _s), Read).Data;
        }

        private void ObserveSources()
        {
            if (_clock == input.IrqStart && _irqClock != _clock)
            {
                _irqClock = _clock;
                _irqPending = _irqLevel = true;
                _irqDelay = 0;
            }
            if (_clock == input.IrqStop)
            {
                _irqLevel = false;
                _irqExpiry = _clock + 3;
            }
            if (_clock == input.NmiStart && !_nmiLevel)
            {
                _nmiLevel = true;
                if (!_nmiClock.HasValue)
                {
                    _nmiClock = _clock;
                    _nmiDelay = 0;
                }
            }
            if (_clock == input.NmiStop)
                _nmiLevel = false;
        }

        private void CloseAccess(Mos6502.BusCycleTransfer? transfer)
        {
            ObserveSources();
            if (_irqClock <= _clock)
                _irqDelay++;
            if (_nmiClock <= _clock)
                _nmiDelay++;
            _gates.Add(new(++_clock, transfer, _pc, _p, _s));
        }
    }
}
