using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001, FR-MOS6510-OP-CLI-IMP-001,
/// FR-MOS6510-OP-SEI-IMP-001 and TR-CYCLE-001 ac-02/ac-04.
/// Check the interrupt opcodes at the bus and clock boundary.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-OP-BRK-IMP-001; FR-MOS6510-OP-CLI-IMP-001; FR-MOS6510-OP-SEI-IMP-001; TR-CYCLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed partial class C64InterruptOpcodeContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-frame/ac-vector/ac-hold.
    /// Use a native source-clock stamp for NMI, measured one clock before
    /// its corresponding closing gate. Supply the selected vector independently.
    /// </summary>
    private sealed record BrkCase(ushort Pc = 0x8000, byte S = 0xF8, byte P = 0xE9,
        int HoldAt = 0, int HoldCount = 1, bool Mandatory = false, long? NmiClock = null, bool Hijacked = false);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-fetch/ac-frame/ac-vector,
    /// TEST-MOS6510-OP-BRK-IMP-001 ac-mock-controls/ac-bound-source-cases.
    /// Include both input I states, two kinds of holds and the exact NMI threshold.
    /// </summary>
    public static TheoryData<string> BrkPaths => new()
    {
        "normal", "i-set", "wrap", "hold-opcode", "hold-signature",
        "hold-pch", "hold-pcl", "hold-status", "mandatory-pch", "mandatory-pcl", "mandatory-status",
        "hold-vector-low", "hold-vector-high", "hold-handler",
        "mandatory-opcode", "conditional-signature", "mandatory-vector-low",
        "conditional-vector-high", "mandatory-handler",
        "nmi-early", "nmi-threshold", "nmi-one-late", "nmi-on-vector", "nmi-after-select",
        "nmi-with-fetch-hold", "nmi-with-vector-hold", "nmi-wrap"
    };

    /// <summary>2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-fetch/ac-successor. Project mapped or valid packed instruction fetches without changing vector reads.</summary>
    public static TheoryData<string, bool> BrkFetchPaths
    {
        get
        {
            var cases = new TheoryData<string, bool>();
            foreach (var row in BrkPaths)
            {
                var path = row.Data;
                cases.Add(path, false);
                if (!string.Equals(path, "wrap", global::System.StringComparison.Ordinal))
                    cases.Add(path, true);
            }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-hold/ac-vector.
    /// Observe the stack pointer, live status and NMI latch after each gate.
    /// </summary>
    private sealed record BrkGate(long Clock, Mos6502.BusCycleTransfer? Transfer, ushort Pc,
        byte S, byte P, bool NmiAcknowledged, long? PendingNmi = null,
        (ushort Address, uint Bytes)? Packet = null);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-MOS6510-OP-BRK-IMP-001 ac-mock-controls.
    /// Use case: Test every BRK assertion against the source-derived bus double.
    /// Acceptance: Reject a bad frame, vector, clock, interrupt status or NMI acknowledge.
    /// </summary>
    [Theory]
    [MemberData(nameof(BrkFetchPaths))]
    public void Brk_source_assertions_reject_wrong_mocks(string path, bool packed)
    {
        var input = BrkInput(path);
        var mapped = BrkOracle(input);
        var expected = ObserveBrkPending(mapped, input, packed);
        var (bus, _) = PrepareBrkBus(mapped, input);
        var mock = ModelBrk(input, bus, packed);
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        for (var i = 0; i < mock.Length; i++)
        {
            var row = mock[i];
            var wrong = mock.ToArray();
            wrong[i] = row with { Clock = row.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { Pc = (ushort)(row.Pc ^ 0x100), S = (byte)(row.S ^ 1) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { P = (byte)(row.P ^ 0x14) };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { NmiAcknowledged = !row.NmiAcknowledged };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            wrong[i] = row with { PendingNmi = row.PendingNmi.HasValue ? null : 7 };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            if (row.Packet.HasValue)
            {
                wrong[i] = row with { Packet = null };
                Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
            }
            wrong[i] = row with
            {
                Transfer = row.Transfer is { } transfer
                    ? transfer with { Address = (ushort)(transfer.Address ^ 4), Data = (byte)(transfer.Data ^ 0x10) }
                    : new(Read, row.Pc, 0)
            };
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 and TEST-MOS6510-OP-BRK-IMP-001
    /// ac-bound-source-cases.
    /// Use case: Exercise the pinned BRK stack and vector fixtures on the real CPU.
    /// Acceptance: Match the physical and typed bus, frame, NMI cutoff and live state.
    /// </summary>
    [Theory]
    [MemberData(nameof(BrkFetchPaths))]
    public void Brk_source_gates_match_clocked_cpu(string path, bool packed)
    {
        var input = BrkInput(path);
        var mapped = BrkOracle(input);
        var expected = ObserveBrkPending(mapped, input, packed);
        var (bus, ram) = PrepareBrkBus(mapped, input);
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = input.Pc, S = input.S, P = input.P, A = 0x46, X = 0x27, Y = 0x84
        };
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var clock = new SystemClock(985248, cpu, irq, nmi);
        clock.AdoptElapsedCycles(6);
        (ushort Address, uint Bytes)? packet = null;
        if (packed)
        {
            bus.ConnectPackedInstructionReader(ram,
                address => (address == input.Pc && input.Pc != ushort.MaxValue) || address == mapped[^1].Pc,
                address =>
                {
                    Assert.Null(packet);
                    var data = ReadInterruptPacket(ram.Peek, address);
                    packet = (address, data);
                    return data;
                });
        }
        var nmiAcks = 0;
        clock.Register(new InterruptReadHold(clock,
            gate => gate >= input.HoldAt && gate < input.HoldAt + input.HoldCount, input.Mandatory));
        if (input.NmiClock is long nmiClock)
            clock.Register(new NmiEdgeAtClock(clock, nmi, nmiClock));
        var staged = new Mos6502.CycleExecution(cpu, typed.Add);
        clock.RegisterStagedCpu(staged);
        var acknowledge = staged.AcknowledgeNmi!;
        staged.AcknowledgeNmi = () =>
        {
            nmiAcks++;
            acknowledge();
        };

        List<BrkGate> actual = [];
        for (var i = 0; i < expected.Length; i++)
        {
            packet = null;
            clock.Step();
            actual.Add(new(clock.TotalCycles, ConfirmInterruptBus(typed, physical), cpu.PC, cpu.S, cpu.P,
                nmiAcks != 0, clock.CaptureStagedInterruptClocks().PendingNmiClock, packet));
            Assert.Equal((0x46, 0x27, 0x84), ((int)cpu.A, (int)cpu.X, (int)cpu.Y));
        }
        Assert.Equal(expected, actual);
        Assert.Equal(input.Hijacked ? 1 : 0, nmiAcks);
        foreach (var row in expected)
        {
            if (row.Transfer is { Access: Write } write)
                Assert.Equal(write.Data, bus.Peek(write.Address));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-02/ac-04.
    /// Deliver the exact NMI edge from the BRK fixture to the combined line.
    /// </summary>
    private sealed class NmiEdgeAtClock(SystemClock clock, IInterruptLine line, long stamp)
        : IClockedDevice, IInterruptSource
    {
        public DeviceId Id => new(0xA106);
        public DeviceId SourceId => Id;
        public string Name => "Source-timed NMI";
        public ClockPhase Phase => ClockPhase.Phi1;
        public uint ClockDivisor => 1;
        public IReadOnlyList<IInterruptLine> ConnectedLines { get; } = [line];
        public void Tick()
        {
            if (clock.TotalCycles == stamp + 1)
                line.Assert(this, stamp);
        }
        public void Reset() => line.Release(this);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Check that the typed access
    /// came from exactly one physical transfer, or confirm a held bus.
    /// </summary>
    private static Mos6502.BusCycleTransfer? ConfirmInterruptBus(List<Mos6502.BusCycleTransfer> typed,
        List<C64CpuBusTransfer> physical)
    {
        if (typed.Count == 0)
        {
            Assert.Empty(physical);
            return null;
        }
        var data = Assert.Single(typed);
        Assert.Equal(new C64CpuBusTransfer(data.Access == Write, data.Address, data.Data), Assert.Single(physical));
        typed.Clear();
        physical.Clear();
        return data;
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02. Inject fixed external holds
    /// at PHI1 before the clock arbitrates the CPU read or write.
    /// </summary>
    private sealed class InterruptReadHold(SystemClock clock, Func<long, bool> holds, bool mandatory)
        : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0xA105);
        public string Name => "Pinned interrupt opcode read hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => !mandatory && holds(clock.TotalCycles);
        public bool IsCpuCycleStealMandatory => mandatory && holds(clock.TotalCycles);
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-vector/ac-hold.
    /// These inputs pin exactly which edges win at the vector-selection boundary.
    /// </summary>
    private static BrkCase BrkInput(string path) => path switch
    {
        "normal" => new(),
        "i-set" => new(P: 0x7D),
        "wrap" => new(Pc: 0xFFFF, S: 0),
        "hold-opcode" => new(HoldAt: 7),
        "hold-signature" => new(HoldAt: 8, Mandatory: true),
        "hold-pch" => new(HoldAt: 9),
        "hold-pcl" => new(HoldAt: 10),
        "hold-status" => new(HoldAt: 11),
        "mandatory-pch" => new(HoldAt: 9, Mandatory: true),
        "mandatory-pcl" => new(HoldAt: 10, Mandatory: true),
        "mandatory-status" => new(HoldAt: 11, Mandatory: true),
        "hold-vector-low" => new(HoldAt: 12, HoldCount: 3),
        "hold-vector-high" => new(HoldAt: 13, Mandatory: true),
        "hold-handler" => new(HoldAt: 14),
        "mandatory-opcode" => new(HoldAt: 7, Mandatory: true),
        "conditional-signature" => new(HoldAt: 8),
        "mandatory-vector-low" => new(HoldAt: 12, HoldCount: 3, Mandatory: true),
        "conditional-vector-high" => new(HoldAt: 13),
        "mandatory-handler" => new(HoldAt: 14, Mandatory: true),
        "nmi-early" => new(NmiClock: 6, Hijacked: true),
        "nmi-threshold" => new(NmiClock: 9, Hijacked: true),
        "nmi-one-late" => new(NmiClock: 10),
        "nmi-on-vector" => new(NmiClock: 11),
        "nmi-after-select" => new(HoldAt: 12, HoldCount: 3, NmiClock: 12),
        "nmi-with-fetch-hold" => new(HoldAt: 8, NmiClock: 10, Hijacked: true),
        "nmi-with-vector-hold" => new(HoldAt: 12, HoldCount: 3, NmiClock: 9, Hijacked: true),
        "nmi-wrap" => new(Pc: 0xFFFF, S: 0, NmiClock: 9, Hijacked: true),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-fetch/ac-frame/ac-vector/ac-successor.
    /// Project the fixed BRK bus order from 6510dtvcore.c BRK and DO_IRQBRK.
    /// </summary>
    private static BrkGate[] BrkOracle(BrkCase input)
    {
        var wrapped = input.Pc == 0xFFFF;
        ushort returnPc = wrapped ? (ushort)0x0001 : (ushort)0x8002;
        var pushedP = (byte)(input.P | 0x30);
        var interruptP = (byte)(pushedP | 0x04);
        ushort vector = input.Hijacked ? (ushort)0xFFFA : (ushort)0xFFFE;
        byte lo = input.Hijacked ? (byte)0x78 : (byte)0x34;
        byte hi = input.Hijacked ? (byte)0xA0 : wrapped ? (byte)0x00 : (byte)0x90;
        ushort handler = input.Hijacked ? (ushort)0xA078 : wrapped ? (ushort)0x0034 : (ushort)0x9034;
        var rows = new List<BrkGate>
        {
            new(7, new(Read, input.Pc, 0x00), input.Pc, input.S, input.P, false),
            new(8, new(Read, wrapped ? (ushort)0 : (ushort)0x8001, 0x7E), input.Pc, input.S, input.P, false),
            new(9, new(Write, (ushort)(0x100 + input.S), (byte)(returnPc >> 8)), returnPc, unchecked((byte)(input.S - 1)), pushedP, false),
            new(10, new(Write, (ushort)(0x100 + unchecked((byte)(input.S - 1))), (byte)returnPc), returnPc, unchecked((byte)(input.S - 2)), pushedP, false),
            new(11, new(Write, (ushort)(0x100 + unchecked((byte)(input.S - 2))), pushedP), returnPc, unchecked((byte)(input.S - 3)), pushedP, false),
            new(12, new(Read, vector, lo), returnPc, unchecked((byte)(input.S - 3)), interruptP, input.Hijacked),
            new(13, new(Read, (ushort)(vector + 1), hi), returnPc, unchecked((byte)(input.S - 3)), interruptP, input.Hijacked),
            new(14, new(Read, handler, 0xEA), handler, unchecked((byte)(input.S - 3)), interruptP, input.Hijacked)
        };
        if (input.HoldAt is 0 or 9 or 10 or 11)
            return [.. rows];
        var index = input.HoldAt - 7;
        var held = rows[index];
        return
        [
            .. rows.Take(index),
            .. Enumerable.Range(0, input.HoldCount).Select(i => held with { Clock = held.Clock + i, Transfer = null }),
            .. rows.Skip(index).Select(row => row with { Clock = row.Clock + input.HoldCount })
        ];
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-interrupt-admission/ac-successor. Keep a late NMI pending through the first handler opcode.</summary>
    private static BrkGate[] ObserveBrkPending(BrkGate[] mapped, BrkCase input, bool packed)
    {
        var rows = mapped.Select(row => row with
        {
            PendingNmi = row.Clock > input.NmiClock && !row.NmiAcknowledged ? input.NmiClock : null
        }).ToArray();
        if (!packed)
            return rows;
        if (input.Pc != ushort.MaxValue)
        {
            var opcode = Array.FindIndex(rows, row => row.Transfer.HasValue);
            var signature = Array.FindIndex(rows, opcode + 1, row => row.Transfer.HasValue);
            rows[opcode] = rows[opcode] with { Transfer = null, Packet = (input.Pc, 0xC47E00u) };
            rows[signature] = rows[signature] with { Transfer = null };
        }
        rows[^1] = rows[^1] with { Transfer = null, Packet = (rows[^1].Pc, 0xB65DEAu) };
        return rows;
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Model source order with
    /// independently calculated frame, vector age and bus data.
    /// </summary>
    /// <param name="input">The independent BRK fixture, including registers, NMI timing and held clocks.</param>
    /// <param name="bus">The scripted read/write bus.</param>
    /// <param name="packed">Whether instruction fetch uses packed reads.</param>
    /// <returns>The independently scripted ordered BRK gate observations.</returns>
    /// <remarks>2026-12-12: TR-CYCLE-001 (ac-02, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04: Keep the independent BRK oracle and its shared PC, stack, status, acknowledgement, pending-NMI and observation cells together. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "TR-CYCLE-001 ac-04: Keep the independent BRK oracle and its shared PC, stack, status, acknowledgement, pending-NMI and observation cells together.")]
    private static BrkGate[] ModelBrk(BrkCase input, IBus bus, bool packed)
    {
        var pc = input.Pc;
        var s = input.S;
        var p = input.P;
        var acknowledged = false;
        List<BrkGate> rows = [];
        long? pending = null;
        void Emit(Mos6502.BusCycleTransfer? transfer, (ushort, uint)? packet = null)
        {
            var gate = 7 + rows.Count;
            if (input.NmiClock is long stamp && gate - 1 == stamp)
                pending = stamp;
            if (acknowledged)
                pending = null;
            rows.Add(new(gate, transfer, pc, s, p, acknowledged, pending, packet));
        }

        byte Sample(ushort address, bool capture = false, bool packetClosure = false)
        {
            while (7 + rows.Count >= input.HoldAt && 7 + rows.Count < input.HoldAt + input.HoldCount)
                Emit(null);
            if (capture)
            {
                var packet = ReadInterruptPacket(bus.Peek, address);
                Emit(null, (address, packet));
                return (byte)packet;
            }
            if (packetClosure)
            {
                Emit(null);
                return 0;
            }
            var data = bus.Read(address);
            Emit(new(Read, address, data));
            return data;
        }

        void Push(byte value)
        {
            var address = (ushort)(256 + s);
            s = unchecked((byte)(s - 1));
            bus.Write(address, value);
            Emit(new(Write, address, value));
        }

        var directStart = packed && pc != ushort.MaxValue;
        Sample(pc, capture: directStart);
        Sample(unchecked((ushort)(pc + 1)), packetClosure: directStart);
        pc = unchecked((ushort)(pc + 2));
        p |= 0x30;
        Push((byte)(pc / 256));
        Push((byte)(pc % 256));
        Push(p);
        acknowledged = input.NmiClock is long nmi && nmi + 2 <= 6 + rows.Count;
        p |= 4;
        ushort vector = acknowledged ? (ushort)65530 : (ushort)65534;
        var lo = Sample(vector);
        var hi = Sample((ushort)(vector + 1));
        pc = (ushort)(lo + 256 * hi);
        Sample(pc, capture: packed);
        return [.. rows];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Seed known read data on a
    /// mapped RAM bus and keep frame writes available for verification.
    /// </summary>
    private static (BasicBus Bus, SimpleRam Ram) PrepareInterruptRam(IEnumerable<Mos6502.BusCycleTransfer?> transfers)
    {
        var ram = new SimpleRam();
        foreach (var transfer in transfers)
        {
            if (transfer is { Access: Read } read)
                ram.Write(read.Address, read.Data);
        }
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return (bus, ram);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-BRK-IMP-001 ac-fetch/ac-successor. Initialize distinct packed instruction bytes on either side of the frame.</summary>
    private static (BasicBus Bus, SimpleRam Ram) PrepareBrkBus(BrkGate[] mapped, BrkCase input)
    {
        var (bus, ram) = PrepareInterruptRam(mapped.Select(row => row.Transfer));
        ram.Write(unchecked((ushort)(input.Pc + 2)), 0xC4);
        ram.Write(unchecked((ushort)(mapped[^1].Pc + 1)), 0x5D);
        ram.Write(unchecked((ushort)(mapped[^1].Pc + 2)), 0xB6);
        return (bus, ram);
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Read all three observable packet lanes.</summary>
    private static uint ReadInterruptPacket(Func<ushort, byte> peek, ushort address) =>
        (uint)(peek(address) | peek(unchecked((ushort)(address + 1))) << 8 |
            peek(unchecked((ushort)(address + 2))) << 16);
}
