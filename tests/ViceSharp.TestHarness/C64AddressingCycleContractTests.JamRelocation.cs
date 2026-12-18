using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute. Observe the live bus and saved decode separately after monitor import.</summary>
    private sealed record RelocatedJamGate(long Clock, Mos6502.BusCycleTransfer? Bus,
        (ushort Address, uint Bytes)? Packet, byte? Saved, Registers Cpu);

    private static readonly Registers JamTrapImport = new(0x8101, 0x84, 0xAB, 0x03, 0x79, 0xA4);
    private const ushort RelocatedTrapPc = 0xE340;
    private const ushort RelocatedJsrTarget = 0xA14C;

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat and sibling opcodes. Refetch both widths at the monitor PC, with optional holds.</summary>
    /// <value>The original ordered source-derived theory inputs.</value>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    public static TheoryData<byte, byte, bool, int, string> RelocatedJamCases
    {
        get
        {
            var cases = new TheoryData<byte, byte, bool, int, string>();
            foreach (var row in JamHostActions)
            {
                var (opcode, action) = row.Data;
                if (!global::System.String.Equals(action, "monitor", global::System.StringComparison.Ordinal))
                    continue;
                foreach (byte live in new byte[] { 0xA9, 0xAD })
                foreach (bool packed in new[] { false, true })
                foreach (int hold in new[] { 0, 9, live == 0xA9 ? 10 : 11 })
                    cases.Add(opcode, live, packed, hold, "denied");
            }

            foreach (var outcome in new[] { "unmatched", "handled", "jsr" })
            foreach (var packed in new[] { false, true })
            foreach (var hold in new[] { 0, 9, 11 })
                cases.Add(0x02, 0xAD, packed, hold, outcome);
            return cases;
        }
    }

    /// <summary>
    /// Use case: Jam Relocation source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute. Verify relocation, live width, the saved JAM byte and trap dispatch with an independent script.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="live">The live opcode substituted at the relocated address.</param>
    /// <param name="packed">Whether packed instruction reads are enabled.</param>
    /// <param name="hold">The original hold condition or clock selected by the case.</param>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(RelocatedJamCases))]
    public void JamRelocation_source_assertions_reject_wrong_mocks(byte opcode, byte live, bool packed,
        int hold, string outcome)
    {
        var expected = RelocatedJamOracle(opcode, live, packed, hold, outcome);
        var (_, ram) = PrepareRelocatedJamBus(opcode, live, outcome);
        var cpu = JamStart;
        byte? saved = null;
        List<ushort> checks = [];
        List<ushort> handlers = [];
        List<RelocatedJamGate> mock = [];
        byte Sample(ushort address, Mos6502.BusCycleAccess access = Read)
        {
            return ReadRelocatedJamMockSample(ram, address, access, Emit);
        }
        void Emit(Mos6502.BusCycleTransfer? bus = null, (ushort, uint)? packet = null) =>
            mock.Add(new(7 + mock.Count, bus, packet, saved, cpu));
        byte FetchOpcode(bool includeBodyFetch)
        {
            return ReadRelocatedJamMockFetch(ram, cpu, hold, packed, mock, includeBodyFetch, Sample, Emit);
        }
        saved = FetchOpcode(includeBodyFetch: false);
        if (saved == 2)
            checks.Add(cpu.Pc);
        cpu = RelocatedJamState(outcome);
        FetchOpcode(includeBodyFetch: true);
        if (saved == 2)
        {
            checks.Add(cpu.Pc);
            if (!global::System.String.Equals(outcome, "denied", global::System.StringComparison.Ordinal))
                handlers.Add(cpu.Pc);
        }
        if (outcome is "denied" or "unmatched")
            Emit();
        else
        {
            cpu = JamTrapImport;
            if (global::System.String.Equals(outcome, "jsr", global::System.StringComparison.Ordinal))
            {
                const uint replacement = 0xFA4C20;
                Sample((ushort)(0x100 + cpu.S), DummyRead);
                cpu = cpu with { Pc = (ushort)(cpu.Pc + 2) };
                Push((byte)(cpu.Pc / 256));
                Push((byte)(cpu.Pc % 256));
                var high = Sample(cpu.Pc);
                cpu = cpu with { Pc = (ushort)(high * 256 + ((replacement / 256) % 256)) };
            }
            if (packed)
                Emit(packet: (cpu.Pc, ReadSuccessorPacket(ram, cpu.Pc)));
            else
                Sample(cpu.Pc);
        }
        AssertRelocatedJamMockControls(expected, mock, opcode, outcome, checks, handlers, hold, Reject);
        void Push(byte value)
        {
            PushRelocatedJamMockByte(ram, ref cpu, value, Emit);
        }
        void Reject(int index, RelocatedJamGate wrong)
        {
            var rows = mock.ToArray();
            rows[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, rows));
        }
    }

    /// <summary>
    /// Use case: Jam Relocation clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute. Bind relocation and imported traps to the staged bus without a second host prompt.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="live">The live opcode substituted at the relocated address.</param>
    /// <param name="packed">Whether packed instruction reads are enabled.</param>
    /// <param name="hold">The original hold condition or clock selected by the case.</param>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(RelocatedJamCases))]
    public void JamRelocation_clocked_sequences_match_source(byte opcode, byte live, bool packed,
        int hold, string outcome)
    {
        var expected = RelocatedJamOracle(opcode, live, packed, hold, outcome);
        var (bus, ram) = PrepareRelocatedJamBus(opcode, live, outcome);
        var monitor = RelocatedJamState(outcome);
        (ushort, uint)? packet = null;
        if (packed)
            bus.ConnectPackedInstructionReader(ram,
                address => address == JamPc || address == monitor.Pc || address == JamTrapImport.Pc || address == RelocatedJsrTarget,
                address =>
                {
                    Assert.Null(packet);
                    var bytes = ReadSuccessorPacket(ram, address);
                    packet = (address, bytes);
                    return bytes;
                });

        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        List<ushort> checks = [];
        List<ushort> handlers = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add));
        SetJamRegisters(cpu, JamStart);
        var prompts = 0;
        var engine = new Mos6502.CycleExecution(cpu, typed.Add)
        {
            SelectJamHostAction = current =>
            {
                prompts++;
                SetJamRegisters(current, monitor);
                return Mos6502.CycleExecution.JamHostAction.Monitor;
            },
            IsRomTrapAllowed = address =>
            {
                checks.Add(address);
                return address == RelocatedTrapPc && !global::System.String.Equals(outcome, "denied", global::System.StringComparison.Ordinal);
            },
            HandleRomTrap = current =>
            {
                handlers.Add(current.PC);
                if (global::System.String.Equals(outcome, "unmatched", global::System.StringComparison.Ordinal))
                    return uint.MaxValue;
                SetJamRegisters(current, JamTrapImport);
                return global::System.String.Equals(outcome, "jsr", global::System.StringComparison.Ordinal) ? 0xFA4C20u : 0;
            }
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (hold != 0)
            clock.Register(new HeldOpcodeStealer(clock, hold, mandatory: true));
        clock.RegisterStagedCpu(engine);
        var actual = CaptureRelocatedJamClockedRows(expected, ref packet, physical, typed, clock, engine, cpu);
        Assert.Equal(expected, actual);
        Assert.Equal(1, prompts);
        AssertRelocatedTrapCalls(opcode, outcome, checks, handlers);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-handled. The initial ROM gate and relocated gate both precede the handler decision.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <param name="checks">The original ordered trap-admission observations.</param>
    /// <param name="handlers">The original ordered trap-handler observations.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static void AssertRelocatedTrapCalls(byte opcode, string outcome, IEnumerable<ushort> checks, IEnumerable<ushort> handlers)
    {
        Assert.Equal(opcode == 2 ? new ushort[] { JamPc, RelocatedJamState(outcome).Pc } : [], checks);
        Assert.Equal(global::System.String.Equals(outcome, "denied", global::System.StringComparison.Ordinal) ? [] : new ushort[] { RelocatedTrapPc }, handlers);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute. Supply the exact pinned gate rows and distinct packed bytes.</summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="live">The live opcode substituted at the relocated address.</param>
    /// <param name="packed">Whether packed instruction reads are enabled.</param>
    /// <param name="hold">The original hold condition or clock selected by the case.</param>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static RelocatedJamGate[] RelocatedJamOracle(byte opcode, byte live, bool packed, int hold, string outcome)
    {
        List<RelocatedJamGate> rows = [];
        var monitor = RelocatedJamState(outcome);
        var clock = 7;
        AddFetch(JamStart, null, opcode, 0x71, 0x85, width: 2);
        AddFetch(monitor, opcode, live, 0x55, 0x93, live == 0xA9 ? 2 : 3);
        if (outcome is "denied" or "unmatched")
            rows.Add(new(clock, null, null, opcode, monitor));
        else if (global::System.String.Equals(outcome, "handled", global::System.StringComparison.Ordinal))
            AddFetch(JamTrapImport, opcode, 0xEA, 0xB7, 0xA1, width: 1);
        else
        {
            rows.Add(new(clock++, new(DummyRead, 0x0179, 0x5A), null, opcode, JamTrapImport));
            var highPush = JamTrapImport with { Pc = 0x8103, S = 0x78 };
            var lowPush = highPush with { S = 0x77 };
            rows.Add(new(clock++, new(Write, 0x0179, 0x81), null, opcode, highPush));
            rows.Add(new(clock++, new(Write, 0x0178, 0x03), null, opcode, lowPush));
            rows.Add(new(clock++, new(Read, 0x8103, 0xA1), null, opcode, lowPush));
            AddFetch(lowPush with { Pc = RelocatedJsrTarget }, opcode, 0xEA, 0xB7, 0xC8, width: 1);
        }
        return [.. rows];

        void AddFetch(Registers cpu, byte? saved, byte op, byte lo, byte hi, int width)
        {
            byte[] bytes = [op, lo, hi];
            for (var index = 0; index < width; index++)
            {
                if (clock == hold)
                    rows.Add(new(clock++, null, null, saved, cpu));
                var address = (ushort)(cpu.Pc + index);
                var packet = packed && index == 0 ? ((ushort, uint)?)(address, (uint)(op | lo << 8 | hi << 16)) : null;
                rows.Add(new(clock++, packed ? null : new(Read, address, bytes[index]), packet, saved, cpu));
            }
        }
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-admission. Select a different address in RAM or the source trap window.</summary>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <returns>The original register fixture for the selected scenario.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static Registers RelocatedJamState(string outcome) =>
        global::System.String.Equals(outcome, "denied", global::System.StringComparison.Ordinal) ? JamMonitorState : JamMonitorState with { Pc = RelocatedTrapPc };

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat/ac-trap-substitute. Seed independent live source, imported JSR high, and successor bytes.</summary>
    private static (BasicBus Bus, SimpleRam Ram) PrepareRelocatedJamBus(byte opcode, byte live, string outcome)
    {
        var (bus, ram) = PrepareJamBus(opcode);
        ram.LoadRom(RelocatedJamState(outcome).Pc, [live, 0x55, 0x93]);
        ram.LoadRom(JamTrapImport.Pc, [0xEA, 0xB7, 0xA1]);
        ram.LoadRom(RelocatedJsrTarget, [0xEA, 0xB7, 0xC8]);
        ram.Write(0x0179, 0x5A);
        return (bus, ram);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action/ac-trap-handled. Import the complete host register state.</summary>
    private static void SetJamRegisters(Mos6502 cpu, Registers registers)
    {
        cpu.PC = registers.Pc;
        cpu.A = registers.A;
        cpu.X = registers.X;
        cpu.Y = registers.Y;
        cpu.S = registers.S;
        cpu.P = registers.P;
    }

    /// <summary>Applies the original relocated-JAM assertions and corruption controls using the existing captured rejection callback.</summary>
    /// <param name="opcode">The opcode byte.</param>
    /// <param name="checks">The original admission-check observations.</param>
    /// <param name="mock">The original scripted rows.</param>
    /// <param name="outcome">The trap outcome.</param>
    /// <param name="expected">The unchanged source-derived rows.</param>
    /// <param name="Reject">The original local negative-control assertion callback.</param>
    /// <param name="hold">The held clock.</param>
    /// <param name="handlers">The original trap-handler observations.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AssertRelocatedJamMockControls(RelocatedJamGate[] expected, List<RelocatedJamGate> mock, byte opcode, string outcome, List<ushort> checks, List<ushort> handlers, int hold, Action<int, RelocatedJamGate> Reject)
    {
        Assert.Equal(expected, mock);
        AssertRelocatedTrapCalls(opcode, outcome, checks, handlers);
        var next = hold == 9 ? 3 : 2;
        Reject(next, mock[next] with { Cpu = JamStart });
        Reject(next, mock[next] with { Saved = null });
        Reject(mock.Count - 1, mock[^1] with { Clock = mock[^1].Clock + 1 });
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock.Take(mock.Count - 1)));
        Assert.ThrowsAny<XunitException>(() => AssertRelocatedTrapCalls(opcode, outcome, checks.Append((ushort)0), handlers));
    }

    /// <summary>Runs the original relocated opcode fetch through its unchanged local sample and emit callbacks.</summary>
    /// <param name="cpu">The register value at this fetch.</param>
    /// <param name="includeBodyFetch">Whether the live opcode width includes its body fetch.</param>
    /// <param name="Emit">The original captured observation callback.</param>
    /// <param name="Sample">The original captured read callback.</param>
    /// <param name="mock">The original observation list.</param>
    /// <param name="ram">The seeded RAM.</param>
    /// <param name="hold">The held clock.</param>
    /// <param name="packed">Whether packed reads are enabled.</param>
    /// <returns>The original first opcode byte.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static byte ReadRelocatedJamMockFetch(SimpleRam ram, Registers cpu, int hold, bool packed, List<RelocatedJamGate> mock, bool includeBodyFetch, Func<ushort, Mos6502.BusCycleAccess, byte> Sample, Action<Mos6502.BusCycleTransfer?, (ushort, uint)?> Emit)
    {
        var first = ram.Peek(cpu.Pc);
        var width = includeBodyFetch && first == 0xAD ? 3 : 2;
        var packet = ReadSuccessorPacket(ram, cpu.Pc);
        for (var index = 0; index < width; index++)
        {
            if (7 + mock.Count == hold)
                Emit(null, null);
            var address = (ushort)(cpu.Pc + index);
            if (packed)
                Emit(null, index == 0 ? (address, packet) : null);
            else
                Sample(address, Read);
        }
        return first;
    }

    /// <summary>Reads the same fixture byte and forwards its observation to the original captured emitter.</summary>
    /// <param name="ram">The fixture RAM.</param>
    /// <param name="Emit">The original observation callback.</param>
    /// <param name="address">The sampled address.</param>
    /// <param name="access">The original bus-access kind.</param>
    /// <returns>The same sampled byte.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static byte ReadRelocatedJamMockSample(SimpleRam ram, ushort address, Mos6502.BusCycleAccess access, Action<Mos6502.BusCycleTransfer?, (ushort, uint)?> Emit)
    {
        var value = ram.Peek(address);
        Emit(new(access, address, value), null);
        return value;
    }

    /// <summary>Runs the unchanged scripted stack write using the original captured register cell.</summary>
    /// <param name="ram">The fixture RAM.</param>
    /// <param name="value">The stack byte.</param>
    /// <param name="cpu">The original captured register cell, updated before its emitted observation.</param>
    /// <param name="Emit">The original observation callback.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void PushRelocatedJamMockByte(SimpleRam ram, ref Registers cpu, byte value, Action<Mos6502.BusCycleTransfer?, (ushort, uint)?> Emit)
    {
        var address = (ushort)(0x100 + cpu.S);
        cpu = cpu with { S = (byte)((cpu.S + 255) % 256) };
        ram.Write(address, value);
        Emit(new(Write, address, value), null);
    }

    /// <summary>Captures the unchanged relocated-JAM clocks while retaining the original packet cell and callbacks.</summary>
    /// <param name="engine">The original staged CPU engine.</param>
    /// <param name="physical">The original physical-transfer list.</param>
    /// <param name="typed">The original typed-transfer list.</param>
    /// <param name="expected">The source-derived number of rows.</param>
    /// <param name="clock">The staged machine clock.</param>
    /// <param name="cpu">The original CPU instance.</param>
    /// <param name="packet">The original captured packet cell.</param>
    /// <returns>The same ordered clocked observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static List<RelocatedJamGate> CaptureRelocatedJamClockedRows(RelocatedJamGate[] expected, ref (ushort, uint)? packet, List<C64CpuBusTransfer> physical, List<Mos6502.BusCycleTransfer> typed, SystemClock clock, Mos6502.CycleExecution engine, Mos6502 cpu)
    {
        List<RelocatedJamGate> actual = [];
        foreach (var _ in expected)
        {
            packet = null;
            physical.Clear();
            typed.Clear();
            clock.Step();
            Mos6502.BusCycleTransfer? transfer = null;
            if (typed.Count != 0)
            {
                transfer = Assert.Single(typed);
                var item = transfer.Value;
                Assert.Equal(new C64CpuBusTransfer(item.Access == Write, item.Address, item.Data), Assert.Single(physical));
            }
            else
                Assert.Empty(physical);
            actual.Add(new(clock.TotalCycles, transfer, packet, engine.CaptureReplayState().JammedOpcode,
                new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
        }
        return actual;
    }

}
